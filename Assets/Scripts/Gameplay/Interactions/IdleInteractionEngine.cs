using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class IdleInteractionEngine : MonoBehaviour
{
    [System.Serializable]
    public class IdleMessage
    {
        public LivePlatform platform;
        public Sprite splash;
        public AudioClip audio;
    }
    private const float IDLE_COMMAND_Y_SHIFT = 37.7f;

    [Header("Idle Pulse")]
    [Range(0.8f, 1f)]
    private float pulseMinScale = 0.96f;

    private float pulseSpeed = 2f;

    private Vector3 originalPanelScale;

    private bool gameplayBusy;
    private float idleDelay = 10f;
    private float idleRepeatDelay = 2f;
    private float fadeInDuration = 0.25f;
    private float fadeOutDuration = 0.25f;
    private List<int> idleShuffleBag = new List<int>();
    private int idleShufflePosition = 0;
    private int lastIdleIndex = -1;

    [Header("Platform")]
    [SerializeField] private YouTubeLiveBridge youtubeLiveBridge;
    [SerializeField] private TwitchLiveBridge twitchLiveBridge;

    [Header("UI")]
    [SerializeField] private GameObject splashPanel;
    [SerializeField] private Image splashImage;
    [SerializeField] private CanvasGroup splashCanvas;
    [SerializeField] private GameObject leftCommandSplashLabel1;
    [SerializeField] private GameObject leftCommandSplashLabel2;
    [SerializeField] private GameObject leftCommandSplashLabel3;
    [SerializeField] private GameObject rightCommandSplashLabel1;
    [SerializeField] private GameObject rightCommandSplashLabel2;
    [SerializeField] private GameObject rightCommandSplashLabel3;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;

    [Header("Messages")]
    [SerializeField]
    private List<IdleMessage> messages =
        new List<IdleMessage>();

    private float lastActivityTime;
    private Coroutine idleCoroutine;
    private bool sequenceRunning;
    private LivePlatform lastShufflePlatform;

    private void Start()
    {
        if (splashPanel != null)
        {
            splashPanel.SetActive(false);

            originalPanelScale =
                splashPanel.transform.localScale;
        }

        if (splashImage != null)
            splashImage.enabled = false;

        if (splashCanvas != null)
            splashCanvas.alpha = 0f;

        // YouTube: sobe os comandos uma única vez
        if (GetCurrentPlatform() == LivePlatform.YouTube || GetCurrentPlatform() == LivePlatform.Twitch)
        {
            ShiftCommandLabelsUp();
        }

        RegisterActivity();
    }
    private void ShiftCommandLabelsUp()
    {
        ShiftLabelUp(leftCommandSplashLabel1);
        ShiftLabelUp(leftCommandSplashLabel2);
        ShiftLabelUp(rightCommandSplashLabel1);
        ShiftLabelUp(rightCommandSplashLabel2);
    }

    private void ShiftLabelUp(GameObject label)
    {
        if (label == null)
            return;

        RectTransform rect = label.GetComponent<RectTransform>();

        if (rect != null)
            rect.anchoredPosition += new Vector2(0f, 31.7f);
    }

    private IdleMessage GetNextRandomIdleMessage()
    {
        if (messages == null || messages.Count == 0)
            return null;

        LivePlatform currentPlatform = GetCurrentPlatform();

        // Se mudou de plataforma, força uma nova rodada
        if (currentPlatform != lastShufflePlatform)
        {
            idleShuffleBag.Clear();
            idleShufflePosition = 0;
            lastIdleIndex = -1;

            lastShufflePlatform = currentPlatform;

            Debug.Log(
                $"IDLE → PLATFORM CHANGED → {currentPlatform}"
            );
        }

        // Cria uma nova rodada quando acabou a anterior
        if (idleShuffleBag.Count == 0 ||
            idleShufflePosition >= idleShuffleBag.Count)
        {
            idleShuffleBag.Clear();

            // =====================================================
            // ADICIONA SOMENTE OS IDLES DA PLATAFORMA ATUAL
            // =====================================================

            for (int i = 0; i < messages.Count; i++)
            {
                if (messages[i] == null)
                    continue;

                if (messages[i].platform == currentPlatform ||
                     messages[i].platform == LivePlatform.All)
                {
                    idleShuffleBag.Add(i);
                }
            }

            // Nenhum Idle configurado para essa plataforma
            if (idleShuffleBag.Count == 0)
            {
                Debug.LogWarning(
                    $"IDLE → No idle messages configured for {currentPlatform}"
                );

                return null;
            }

            // =====================================================
            // FISHER-YATES SHUFFLE
            // =====================================================

            for (int i = idleShuffleBag.Count - 1; i > 0; i--)
            {
                int randomIndex =
                    UnityEngine.Random.Range(0, i + 1);

                int temp = idleShuffleBag[i];

                idleShuffleBag[i] =
                    idleShuffleBag[randomIndex];

                idleShuffleBag[randomIndex] =
                    temp;
            }

            // =====================================================
            // EVITA REPETIR O ÚLTIMO IDLE
            // =====================================================

            if (idleShuffleBag.Count > 1 &&
                idleShuffleBag[0] == lastIdleIndex)
            {
                int swapIndex =
                    UnityEngine.Random.Range(
                        1,
                        idleShuffleBag.Count
                    );

                int temp = idleShuffleBag[0];

                idleShuffleBag[0] =
                    idleShuffleBag[swapIndex];

                idleShuffleBag[swapIndex] =
                    temp;
            }

            idleShufflePosition = 0;

            Debug.Log(
                $"IDLE → NEW RANDOM SHUFFLE → " +
                $"{currentPlatform} → " +
                $"{idleShuffleBag.Count} items"
            );
        }

        // =====================================================
        // PEGA PRÓXIMO IDLE
        // =====================================================

        int selectedIndex =
            idleShuffleBag[idleShufflePosition];

        idleShufflePosition++;

        lastIdleIndex = selectedIndex;

        Debug.Log(
            $"IDLE → {currentPlatform} → " +
            $"MESSAGE {selectedIndex} → " +
            $"{idleShufflePosition}/{idleShuffleBag.Count}"
        );

        return messages[selectedIndex];
    }

    private LivePlatform GetCurrentPlatform()
    {
        if (youtubeLiveBridge != null &&
            youtubeLiveBridge.IsYouTubeEnabled)
        {
            return LivePlatform.YouTube;
        } 
        else if (twitchLiveBridge != null &&
            twitchLiveBridge.IsEnabled)
        {
            return LivePlatform.Twitch;
        }
        
            return LivePlatform.TikTok;
    }

    private IEnumerator PulseImage()
    {
        Debug.Log("IDLE → PULSE START");

        while (sequenceRunning)
        {
            // =====================================================
            // DIMINUI
            // =====================================================

            float time = 0f;

            while (time < 1f / pulseSpeed)
            {
                if (!sequenceRunning)
                    yield break;

                time += Time.deltaTime;

                float t =
                    Mathf.Clamp01(
                        time * pulseSpeed
                    );

                float scale =
                    Mathf.Lerp(
                        1f,
                        pulseMinScale,
                        t
                    );

                if (splashPanel != null)
                {
                    splashPanel.transform.localScale =
                        originalPanelScale * scale;
                }

                yield return null;
            }

            // =====================================================
            // VOLTA AO TAMANHO ORIGINAL
            // =====================================================

            time = 0f;

            while (time < 1f / pulseSpeed)
            {
                if (!sequenceRunning)
                    yield break;

                time += Time.deltaTime;

                float t =
                    Mathf.Clamp01(
                        time * pulseSpeed
                    );

                float scale =
                    Mathf.Lerp(
                        pulseMinScale,
                        1f,
                        t
                    );

                if (splashPanel != null)
                {
                    splashPanel.transform.localScale =
                        originalPanelScale * scale;
                }

                yield return null;
            }
        }

        // Garante que volta ao tamanho original
        if (splashPanel != null)
        {
            splashPanel.transform.localScale =
                originalPanelScale;
        }

        Debug.Log("IDLE → PULSE END");
    }
   
    // =========================================================
    // ACTIVITY
    // =========================================================

    public void NotifyActivity()
    {
        RegisterActivity();
    }

    private void RegisterActivity()
    {
        lastActivityTime = Time.time;

        if (sequenceRunning)
        {
            StopIdleSequence();
        }
    }

    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (gameplayBusy)
            return;

        if (sequenceRunning)
            return;

        if (Time.time - lastActivityTime >= idleDelay)
        {
            StartIdleSequence();
        }
    }

    // =========================================================
    // IDLE
    // =========================================================

    private void StartIdleSequence()
    {
        if (messages == null || messages.Count == 0)
            return;

        if (idleCoroutine != null)
            StopCoroutine(idleCoroutine);

        idleCoroutine =
            StartCoroutine(PlayIdleSequence());
    }

    private IEnumerator PlayIdleSequence()
    {
        sequenceRunning = true;

        if (messages == null || messages.Count == 0)
        {
            sequenceRunning = false;
            idleCoroutine = null;
            yield break;
        }

        IdleMessage message =
            GetNextRandomIdleMessage();

        if (message == null)
        {
            sequenceRunning = false;
            idleCoroutine = null;
            yield break;
        }

        // =====================================================
        // VERIFICA SE EXISTE SPLASH
        // =====================================================

        bool hasSplash =
            message.splash != null;

        // =====================================================
        // SHOW IDLE PANEL
        // =====================================================

        if (hasSplash)
        {
             bool showCommandLabels =
                hasSplash &&
                message.splash.name.StartsWith("splash");

            if (leftCommandSplashLabel1 != null)
                leftCommandSplashLabel1.SetActive(showCommandLabels & GetCurrentPlatform() == LivePlatform.TikTok);

            if (leftCommandSplashLabel2 != null)
                leftCommandSplashLabel2.SetActive(showCommandLabels);

            if (leftCommandSplashLabel3 != null)
                leftCommandSplashLabel3.SetActive(showCommandLabels & (GetCurrentPlatform() == LivePlatform.YouTube || GetCurrentPlatform() == LivePlatform.Twitch));

            if (rightCommandSplashLabel1 != null)
                rightCommandSplashLabel1.SetActive(showCommandLabels & GetCurrentPlatform() == LivePlatform.TikTok);

            if (rightCommandSplashLabel2 != null)
                rightCommandSplashLabel2.SetActive(showCommandLabels);

            if (rightCommandSplashLabel3 != null)
                rightCommandSplashLabel3.SetActive(showCommandLabels & (GetCurrentPlatform() == LivePlatform.YouTube || GetCurrentPlatform() == LivePlatform.Twitch));

            if (splashPanel != null)
                splashPanel.SetActive(true);

            if (splashImage != null)
            {
                splashImage.sprite = message.splash;
                splashImage.enabled = true;
            }

            if (splashCanvas != null)
            {
                splashCanvas.alpha = 0f;

                yield return StartCoroutine(
                    FadeCanvasGroup(
                        splashCanvas,
                        0f,
                        1f,
                        fadeInDuration
                    )
                );
            }

            // =================================================
            // START PULSE
            // =================================================

            StartCoroutine(PulseImage());
        }
        else
        {
            // =================================================
            // SEM SPLASH → NÃO MOSTRA O CANVAS
            // =================================================

            if (splashImage != null)
                splashImage.enabled = false;

            if (splashCanvas != null)
                splashCanvas.alpha = 0f;

            if (splashPanel != null)
                splashPanel.SetActive(false);
        }

        // =====================================================
        // AUDIO
        // =====================================================

        float duration = message.splash != null ? 15f : message.audio.length;


        if (message.audio != null)
        {
            if (audioSource != null)
            {
                audioSource.PlayOneShot(
                    message.audio
                );
            }
        }
        else if (hasSplash)
        {
            // Splash sem áudio
            duration = 15f;
        }

        // =====================================================
        // WAIT FOR IDLE MESSAGE
        // =====================================================

        float timer = 0f;

        while (timer < duration)
        {
            if (!sequenceRunning)
                yield break;

            timer += Time.deltaTime;

            yield return null;
        }

        // =====================================================
        // END IDLE MESSAGE
        // =====================================================

        if (hasSplash)
        {
            if (splashCanvas != null)
            {
                yield return StartCoroutine(
                    FadeCanvasGroup(
                        splashCanvas,
                        1f,
                        0f,
                        fadeOutDuration
                    )
                );
            }

            if (splashImage != null)
                splashImage.enabled = false;

            if (splashPanel != null)
                splashPanel.SetActive(false);
        }

        // =====================================================
        // STOP AUDIO
        // =====================================================

        if (audioSource != null)
            audioSource.Stop();

        sequenceRunning = false;
        idleCoroutine = null;

        // =====================================================
        // PAUSA ENTRE IDLES
        // =====================================================

        lastActivityTime =
            Time.time - idleDelay + idleRepeatDelay;
    }

    // =========================================================
    // STOP
    // =========================================================

    private void StopIdleSequence()
    {
        sequenceRunning = false;

        if (idleCoroutine != null)
        {
            StopCoroutine(idleCoroutine);
            idleCoroutine = null;
        }

        if (splashImage != null)
            splashImage.enabled = false;

        if (splashCanvas != null)
            splashCanvas.alpha = 0f;

        if (splashPanel != null)
            splashPanel.SetActive(false);

        if (audioSource != null)
            audioSource.Stop();
    }

    private IEnumerator FadeCanvasGroup(
    CanvasGroup canvasGroup,
    float from,
    float to,
    float duration)
    {
        if (canvasGroup == null)
            yield break;

        float time = 0f;

        canvasGroup.alpha = from;

        while (time < duration)
        {
            time += Time.deltaTime;

            float t =
                Mathf.Clamp01(
                    time / duration
                );

            canvasGroup.alpha =
                Mathf.Lerp(
                    from,
                    to,
                    t
                );

            yield return null;
        }

        canvasGroup.alpha = to;
    }

    public void SetGameplayBusy(bool busy)
    {
        gameplayBusy = busy;

        if (busy)
        {
            StopIdleSequence();
        }
        else
        {
            lastActivityTime = Time.time;
        }
    }
}