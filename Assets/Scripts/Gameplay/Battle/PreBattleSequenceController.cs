using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public class PreBattleSequenceController : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private CharacterEngine characterEngine;
    [SerializeField]
    private AudioEngine audioEngine;

    [Header("Versus Audio")]
    [SerializeField] private AudioSource versusAudioSource;

    [Header("Idle")]
    [SerializeField] private IdleInteractionEngine idleInteractionEngine;

    [Header("Battle UI Hidden During Intro")]
    [SerializeField] private GameObject leftNameLabel;
    [SerializeField] private GameObject rightNameLabel;
    [SerializeField] private GameObject leftCharacterIcon;
    [SerializeField] private GameObject rightCharacterIcon;
    [SerializeField] private GameObject leftTimeNameLabel;
    [SerializeField] private GameObject rightTimeNameLabel;

    [SerializeField]
    private VideoPlayer rouletteVideoPlayer;

    [SerializeField]
    private GameObject rouletteVideoImage;

    [SerializeField]
    private Image versusImage;

    [Header("Timing")]
    [SerializeField]
    private float versusTimeBeforeVideoEnd = 2f;

    [SerializeField]
    private float versusDisplayDuration = 6f;


    [Header("Versus Animation")]
    [SerializeField] private float versusEnterDuration = 0.35f;
    [SerializeField] private float versusOvershootScale = 1.15f;
    [SerializeField] private float versusPulseAmount = 0.04f;
    [SerializeField] private float versusPulseSpeed = 5f;

    private bool playing;
    private Coroutine versusAnimationCoroutine;

    public bool IsPlaying => playing;

    private void PlayVersusVoice()
    {
        StartCoroutine(
            PlayVersusVoiceDelayed()
        );
    }

    private IEnumerator PlayVersusVoiceDelayed()
    {
        yield return new WaitForSeconds(1f);

        if (versusAudioSource == null)
            yield break;

        AudioClip versusVoice =
            characterEngine.GetVersusVoice();

        if (versusVoice == null)
            yield break;

        versusAudioSource.PlayOneShot(
            versusVoice
        );

        Debug.Log(
            $"PRE-BATTLE → VERSUS VOICE → {versusVoice.name}"
        );
    }

    private IEnumerator AnimateVersusIn(
    RectTransform rectTransform,
    CanvasGroup canvasGroup)
    {
        if (rectTransform == null)
            yield break;

        float elapsed = 0f;

        Vector3 finalScale =
            Vector3.one;

        Vector3 startScale =
            Vector3.zero;

        Vector3 overshootScale =
            Vector3.one *
            versusOvershootScale;

        rectTransform.localScale =
            startScale;

        canvasGroup.alpha = 0f;

        // =====================================================
        // ENTRADA
        // =====================================================

        while (elapsed < versusEnterDuration)
        {
            elapsed += Time.deltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed /
                    versusEnterDuration
                );

            // Ease Out
            float eased =
                1f -
                Mathf.Pow(
                    1f - t,
                    3f
                );

            if (t < 0.75f)
            {
                float phase =
                    t / 0.75f;

                rectTransform.localScale =
                    Vector3.Lerp(
                        startScale,
                        overshootScale,
                        phase
                    );
            }
            else
            {
                float phase =
                    (t - 0.75f) /
                    0.25f;

                rectTransform.localScale =
                    Vector3.Lerp(
                        overshootScale,
                        finalScale,
                        phase
                    );
            }

            canvasGroup.alpha =
                eased;

            yield return null;
        }

        rectTransform.localScale =
            finalScale;

        canvasGroup.alpha = 1f;

        // =====================================================
        // PULSE
        // =====================================================

        float pulseTime = 0f;

        while (true)
        {
            pulseTime +=
                Time.deltaTime *
                versusPulseSpeed;

            float pulse =
                Mathf.Sin(pulseTime) *
                versusPulseAmount;

            rectTransform.localScale =
                Vector3.one *
                (1f + pulse);

            yield return null;
        }
    }

    private void HideBattleUI()
    {
        if (leftNameLabel != null)
            leftNameLabel.SetActive(false);

        if (rightNameLabel != null)
            rightNameLabel.SetActive(false);

        if (leftCharacterIcon != null)
            leftCharacterIcon.SetActive(false);

        if (rightCharacterIcon != null)
            rightCharacterIcon.SetActive(false);

        if (rightTimeNameLabel != null)
            rightTimeNameLabel.SetActive(false);

        if (leftTimeNameLabel != null)
            leftTimeNameLabel.SetActive(false);

        if (idleInteractionEngine != null)
            idleInteractionEngine.NotifyActivity();
    }

    private void ShowBattleUI()
    {
        if (idleInteractionEngine != null)
            idleInteractionEngine.NotifyActivity();

        if (leftNameLabel != null)
            leftNameLabel.SetActive(true);

        if (rightNameLabel != null)
            rightNameLabel.SetActive(true);

        if (leftCharacterIcon != null)
            leftCharacterIcon.SetActive(true);

        if (rightCharacterIcon != null)
            rightCharacterIcon.SetActive(true);


        if (rightTimeNameLabel != null)
            rightTimeNameLabel.SetActive(true);

        if (leftTimeNameLabel != null)
            leftTimeNameLabel.SetActive(true);
    }

    // =========================================================
    // PLAY
    // =========================================================

    public IEnumerator PlaySequence()
    {
        if (playing)
            yield break;

        playing = true;

        // =====================================================
        // HIDE BATTLE UI DURING INTRO
        // =====================================================

        HideBattleUI();

        Debug.Log(
            "===== PRE-BATTLE SEQUENCE START ====="
        );

        // =====================================================
        // RESET
        // =====================================================

        if (rouletteVideoImage != null)
            rouletteVideoImage.SetActive(false);

        if (versusImage != null)
        {
            versusImage.gameObject.SetActive(false);
            versusImage.sprite = null;
        }

        // =====================================================
        // VALIDATION
        // =====================================================

        if (rouletteVideoPlayer == null)
        {
            Debug.LogError(
                "PRE-BATTLE → VideoPlayer is NULL."
            );

            ShowBattleUI();

            playing = false;
            yield break;
        }

        if (rouletteVideoPlayer.clip == null)
        {
            Debug.LogError(
                "PRE-BATTLE → VideoClip is NULL."
            );

            ShowBattleUI();

            playing = false;
            yield break;
        }

        if (characterEngine == null)
        {
            Debug.LogError(
                "PRE-BATTLE → CharacterEngine is NULL."
            );

            ShowBattleUI();

            playing = false;
            yield break;
        }

        if (versusImage == null)
        {
            Debug.LogError(
                "PRE-BATTLE → Versus Image UI reference is NULL."
            );

            ShowBattleUI();

            playing = false;
            yield break;
        }

        // =====================================================
        // WAIT FOR CHARACTER ENGINE
        // =====================================================

        float characterInitTimeout = 5f;

        while (
            !characterEngine.IsInitialized &&
            characterInitTimeout > 0f
        )
        {
            characterInitTimeout -= Time.deltaTime;

            yield return null;
        }

        if (!characterEngine.IsInitialized)
        {
            Debug.LogError(
                "PRE-BATTLE → CharacterEngine did not initialize."
            );

            ShowBattleUI();

            playing = false;
            yield break;
        }

        // =====================================================
        // GET CURRENT PAIR IMAGE
        // =====================================================

        Sprite selectedVersusImage =
            characterEngine.GetVersusImage();

        if (selectedVersusImage == null)
        {
            Debug.LogError(
                "PRE-BATTLE → Current Character Pair " +
                "has no Versus Image configured."
            );

            // Sem VS, não temos o momento correto
            // para revelar os nomes e ícones.
            // Portanto a intro continua normalmente.
        }
        else
        {
            Debug.Log(
                $"PRE-BATTLE → VERSUS IMAGE = " +
                $"{selectedVersusImage.name}"
            );
        }

        // =====================================================
        // PREPARE VIDEO
        // =====================================================

        rouletteVideoPlayer.Stop();

        rouletteVideoPlayer.isLooping = false;
        rouletteVideoPlayer.playOnAwake = false;

        // Garante que o player esteja no início
        rouletteVideoPlayer.time = 0;

        // Prepara o vídeo
        rouletteVideoPlayer.Prepare();

        while (!rouletteVideoPlayer.isPrepared)
            yield return null;

        float videoLength =
            (float)rouletteVideoPlayer.length;

        Debug.Log(
            $"PRE-BATTLE → VIDEO LENGTH = " +
            $"{videoLength:F2}s"
        );

        // =====================================================
        // RESET VIDEO TO FIRST FRAME
        // =====================================================

        // Vai explicitamente para o primeiro frame
        rouletteVideoPlayer.time = 0;

        // Dá um frame para o VideoPlayer atualizar
        // a RenderTexture com o primeiro frame.
        yield return null;

        // Mais um frame para garantir que a textura
        // recebeu o frame correto.
        yield return null;

        // =====================================================
        // START VIDEO
        // =====================================================

        if (rouletteVideoImage != null)
            rouletteVideoImage.SetActive(true);

        if (audioEngine != null)
        {
            audioEngine.PlayStartBattleAudio();
        }

        rouletteVideoPlayer.Play();

        while (!rouletteVideoPlayer.isPlaying)
            yield return null;

        Debug.Log(
            "PRE-BATTLE → ROULETTE VIDEO PLAYING"
        );


        // =====================================================
        // WAIT UNTIL 2 SECONDS BEFORE END
        // =====================================================

        float versusStartTime =
            Mathf.Max(
                0f,
                videoLength -
                versusTimeBeforeVideoEnd
            );

        Debug.Log(
            $"PRE-BATTLE → VS WILL APPEAR AT " +
            $"{versusStartTime:F2}s"
        );

        while (
            rouletteVideoPlayer.time <
            versusStartTime
        )
        {
            yield return null;
        }

        // =====================================================
        // SHOW VS
        // =====================================================

        if (selectedVersusImage != null)
        {
            Debug.Log(
                "PRE-BATTLE → SHOWING VS NOW"
            );

            versusImage.sprite =
                selectedVersusImage;

            versusImage.gameObject.SetActive(true);

            PlayVersusVoice();

            // =================================================
            // SHOW NAMES + CHARACTER ICONS
            // AT THE SAME TIME AS VS
            // =================================================

            ShowBattleUI();

            // =================================================
            // PREPARE VS ANIMATION
            // =================================================

            CanvasGroup canvasGroup =
                versusImage.GetComponent<CanvasGroup>();

            if (canvasGroup == null)
            {
                canvasGroup =
                    versusImage.gameObject
                        .AddComponent<CanvasGroup>();
            }

            RectTransform versusRect =
                versusImage.rectTransform;

            // Começa pequeno
            versusRect.localScale =
                Vector3.zero;

            canvasGroup.alpha = 0f;

            // =================================================
            // STOP PREVIOUS VS ANIMATION
            // =================================================

            if (versusAnimationCoroutine != null)
            {
                StopCoroutine(
                    versusAnimationCoroutine
                );

                versusAnimationCoroutine = null;
            }

            // =================================================
            // START VS ANIMATION + PULSE
            // =================================================

            versusAnimationCoroutine =
                StartCoroutine(
                    AnimateVersusIn(
                        versusRect,
                        canvasGroup
                    )
                );

            Debug.Log(
                $"PRE-BATTLE → VS SHOWN = " +
                $"{selectedVersusImage.name}"
            );
        }
        else
        {
            Debug.LogWarning(
                "PRE-BATTLE → NO VS IMAGE."
            );
        }

        // =====================================================
        // VIDEO CONTINUES PLAYING
        // =====================================================

        while (rouletteVideoPlayer.isPlaying)
            yield return null;

        Debug.Log(
            "PRE-BATTLE → ROULETTE VIDEO FINISHED"
        );

        // =====================================================
        // IMPORTANT:
        // VIDEO DOES NOT DISAPPEAR YET.
        //
        // The Raw Image remains visible showing
        // the final frame.
        // =====================================================

        // =====================================================
        // WAIT FOR VS TO REACH 6 SECONDS TOTAL
        // =====================================================

        float remainingVersusTime =
            Mathf.Max(
                0f,
                versusDisplayDuration -
                versusTimeBeforeVideoEnd
            );

        if (remainingVersusTime > 0f)
        {
            Debug.Log(
                $"PRE-BATTLE → LAST VIDEO FRAME + VS " +
                $"FOR {remainingVersusTime:F2}s"
            );

            yield return new WaitForSeconds(
                remainingVersusTime
            );
        }

        // =====================================================
        // CLOSE VS ANIMATION
        // =====================================================

        if (versusAnimationCoroutine != null)
        {
            StopCoroutine(
                versusAnimationCoroutine
            );

            versusAnimationCoroutine = null;
        }

        // Reset scale so the next battle starts correctly
        if (versusImage != null)
        {
            versusImage.rectTransform.localScale =
                Vector3.one;
        }

        // =====================================================
        // CLOSE VIDEO + VS TOGETHER
        // =====================================================

        Debug.Log(
            "PRE-BATTLE → CLOSING VIDEO AND VS TOGETHER"
        );

        rouletteVideoPlayer.Stop();

        if (rouletteVideoImage != null)
            rouletteVideoImage.SetActive(false);

        if (versusImage != null)
        {
            versusImage.gameObject.SetActive(false);
        }

        // =====================================================
        // FINISHED
        // =====================================================

        playing = false;

        Debug.Log(
            "===== PRE-BATTLE SEQUENCE FINISHED ====="
        );
    }
}