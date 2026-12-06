using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FollowInteractionEngine : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private AudioEngine audioEngine;

    [Header("Idle")]
    [SerializeField] private IdleInteractionEngine idleInteractionEngine;

    [Header("Animation Timing")]
    private float splashFrameDuration = 0.06f;
    private float titleDisplayDuration = 2f;
    private float usernameDisplayDuration = 2.5f;
    private float pulseDuration = 1.5f;
    private float pulseScale = 1.35f;
    private float titleBlinkDuration = 0.8f;
    private float usernameTransitionDuration = 0.25f;

    [Header("Splash Frames")]
    [SerializeField] private Sprite[] heartSplashFrames;
    [SerializeField] private Sprite[] followerSplashFrames;

    [Header("Heart Me Layers")]
    [SerializeField] private GameObject heartMe;
    [SerializeField] private GameObject coracao;

    [Header("New Follower Layers")]
    [SerializeField] private GameObject maisUm;
    [SerializeField] private GameObject user;

    [Header("Usernames")]
    [SerializeField] private TMPro.TMP_Text usernameFollowText;
    [SerializeField] private TMPro.TMP_Text usernameHeartMeText;

    [Header("References")]
    [SerializeField] private UnityEngine.UI.Image splashImage;


    public enum InteractionType
    {
        HeartMe,
        NewFollower
    }

    private void Start()
    {
        if (splashImage != null)
            splashImage.enabled = false;

        heartMe.SetActive(false);
        coracao.SetActive(false);
        maisUm.SetActive(false);
        user.SetActive(false);

        usernameFollowText.gameObject.SetActive(false);
        usernameHeartMeText.gameObject.SetActive(false);
    }
    private IEnumerator BlinkTitle(GameObject target)
    {
        if (target == null)
            yield break;

        CanvasGroup canvasGroup =
            target.GetComponent<CanvasGroup>();

        if (canvasGroup == null)
            canvasGroup = target.AddComponent<CanvasGroup>();

        float blinkDuration = titleBlinkDuration / 6f;

        for (int i = 0; i < 3; i++)
        {
            canvasGroup.alpha = 1f;

            yield return new WaitForSeconds(
                blinkDuration
            );

            canvasGroup.alpha = 0f;

            yield return new WaitForSeconds(
                blinkDuration
            );
        }

        canvasGroup.alpha = 1f;
    }
    private class Interaction
    {
        public InteractionType type;
        public List<string> usernames = new List<string>();

        public Interaction(
            InteractionType type,
            string username)
        {
            this.type = type;
            usernames.Add(username);
        }
    }

    private readonly Queue<Interaction> queue =
        new Queue<Interaction>();

    private bool processing;


    // =========================================================
    // ADD TO QUEUE
    // =========================================================

    public void AddHeartMe(string username)
    {
        AddInteraction(
            InteractionType.HeartMe,
            username
        );
    }

    private IEnumerator ShowUsernamesSequentially(
    List<string> usernames,
    TMPro.TMP_Text targetText)
    {
        if (targetText == null)
            yield break;

        targetText.gameObject.SetActive(true);

        foreach (string username in usernames)
        {
            targetText.text = username;

            yield return new WaitForSeconds(
                usernameDisplayDuration
            );

            targetText.text = "";

            yield return new WaitForSeconds(
                usernameTransitionDuration
            );
        }

        targetText.gameObject.SetActive(false);
    }

    public void AddNewFollower(string username)
    {
        AddInteraction(
            InteractionType.NewFollower,
            username
        );
    }
    private IEnumerator Pulse(GameObject target)
    {
        if (target == null)
            yield break;

        RectTransform t = target.GetComponent<RectTransform>();

        if (t == null)
            yield break;

        Vector3 originalScale = t.localScale;

        float beatDuration = pulseDuration / 3f;

        // 1ª batida
        yield return StartCoroutine(
            ScalePulse(t, originalScale, originalScale * pulseScale, beatDuration)
        );

        // 2ª batida
        yield return StartCoroutine(
            ScalePulse(t, originalScale, originalScale * pulseScale, beatDuration)
        );

        // 3ª batida mais forte
        yield return StartCoroutine(
            ScalePulse(t, originalScale, originalScale * (pulseScale + 0.08f), beatDuration)
        );

        t.localScale = originalScale;
    }

    private IEnumerator ScalePulse(
        RectTransform t,
        Vector3 originalScale,
        Vector3 targetScale,
        float duration)
    {
        float halfDuration = duration / 2f;
        float time = 0f;

        while (time < halfDuration)
        {
            time += Time.deltaTime;

            float progress =
                Mathf.Clamp01(time / halfDuration);

            t.localScale = Vector3.Lerp(
                originalScale,
                targetScale,
                progress
            );

            yield return null;
        }

        time = 0f;

        while (time < halfDuration)
        {
            time += Time.deltaTime;

            float progress =
                Mathf.Clamp01(time / halfDuration);

            t.localScale = Vector3.Lerp(
                targetScale,
                originalScale,
                progress
            );

            yield return null;
        }
    }
    private void AddInteraction(
    InteractionType type,
    string username)
    {
        if (queue.Count > 0)
        {
            Interaction last = GetLastInteraction();

            if (last != null &&
                last.type == type &&
                last.usernames.Count < 10)
            {
                last.usernames.Add(username);

                Debug.Log(
                    $"FOLLOW ENGINE → GROUPED → " +
                    $"{type} → @{username} → " +
                    $"COUNT={last.usernames.Count}"
                );

                return;
            }
        }

        queue.Enqueue(
            new Interaction(
                type,
                username
            )
        );

        Debug.Log(
            $"FOLLOW ENGINE → QUEUED → " +
            $"{type} → @{username}"
        );

        TryProcessQueue();
    }

    private Interaction GetLastInteraction()
    {
        Interaction last = null;

        foreach (Interaction interaction in queue)
            last = interaction;

        return last;
    }
    // =========================================================
    // QUEUE PROCESSING
    // =========================================================

    private void TryProcessQueue()
    {
        if (processing)
            return;

        if (queue.Count == 0)
            return;

        StartCoroutine(ProcessQueue());
    }

    private IEnumerator ProcessQueue()
    {
        processing = true;

        while (queue.Count > 0)
        {
            Interaction interaction = queue.Dequeue();

            Debug.Log(
                $"FOLLOW ENGINE → PROCESSING → " +
                $"{interaction.type} → " +
                $"COUNT={interaction.usernames.Count}"
            );

            yield return StartCoroutine(
                ProcessInteraction(interaction)
            );
        }

        processing = false;
    }


    // =========================================================
    // PROCESS ONE INTERACTION
    // =========================================================
    private IEnumerator ProcessInteraction(
    Interaction interaction)
    {
        Sprite[] frames =
            interaction.type == InteractionType.HeartMe
                ? heartSplashFrames
                : followerSplashFrames;

        if (frames == null || frames.Length == 0)
        {
            Debug.LogWarning(
                $"FOLLOW ENGINE → No frames for {interaction.type}"
            );

            yield break;
        }

        if (splashImage == null)
        {
            Debug.LogError(
                "FOLLOW ENGINE → Splash Image is not assigned."
            );

            yield break;
        }

        // =========================================================
        // RESET
        // =========================================================

        heartMe.SetActive(false);
        coracao.SetActive(false);
        maisUm.SetActive(false);
        user.SetActive(false);
        usernameFollowText.gameObject.SetActive(false);
        usernameHeartMeText.gameObject.SetActive(false);

        splashImage.enabled = true;

        // =========================================================
        // SPLASH 1 → 7
        // =========================================================

        for (int i = 0; i < frames.Length; i++)
        {
            if (idleInteractionEngine != null)
                idleInteractionEngine.NotifyActivity();

            splashImage.sprite = frames[i];

            yield return new WaitForSeconds(
                splashFrameDuration
            );
        }

        if (idleInteractionEngine != null)
            idleInteractionEngine.NotifyActivity();

        if (interaction.type == InteractionType.HeartMe)
        {
            if (audioEngine != null)
            {
                audioEngine.PlayHeartMe();
            }
        }
        else
        {
            if (audioEngine != null)
            {
                audioEngine.PlayFollow();
            }
        }

        // =========================================================
        // SHOW TITLE
        // =========================================================

        if (interaction.type == InteractionType.HeartMe)
        {
            heartMe.SetActive(true);

            yield return StartCoroutine(
                BlinkTitle(heartMe)
            );
        }
        else
        {
            maisUm.SetActive(true);

            yield return StartCoroutine(
                BlinkTitle(maisUm)
            );
        }

        // =========================================================
        // TITLE PAUSE
        // =========================================================

        yield return new WaitForSeconds(
            titleDisplayDuration
        );

        // =========================================================
        // HIDE TITLE
        // =========================================================

        heartMe.SetActive(false);
        maisUm.SetActive(false);

        // =========================================================
        // SHOW USERNAMES
        // =========================================================

        TMPro.TMP_Text usernameTarget =
            interaction.type == InteractionType.HeartMe
                ? usernameHeartMeText
                : usernameFollowText;

        yield return StartCoroutine(
            ShowUsernamesSequentially(
                interaction.usernames,
                usernameTarget
            )
        );

        // =========================================================
        // PULSE
        // =========================================================

        if (interaction.type == InteractionType.HeartMe)
        {
            coracao.SetActive(true);

            yield return StartCoroutine(
                Pulse(coracao)
            );

            coracao.SetActive(false);
        }
        else
        {
            user.SetActive(true);

            yield return StartCoroutine(
                Pulse(user)
            );

            user.SetActive(false);
        }

        // =========================================================
        // SPLASH 7 → 1
        // =========================================================

        for (int i = frames.Length - 1; i >= 0; i--)
        {
            splashImage.sprite = frames[i];

            yield return new WaitForSeconds(
                splashFrameDuration
            );
        }

        // =========================================================
        // CLEANUP
        // =========================================================

        splashImage.enabled = false;

        heartMe.SetActive(false);
        coracao.SetActive(false);
        maisUm.SetActive(false);
        user.SetActive(false);

        usernameFollowText.text = "";
        usernameFollowText.gameObject.SetActive(false);
        usernameHeartMeText.text = "";
        usernameHeartMeText.gameObject.SetActive(false);
    }



    // =========================================================
    // DEBUG
    // =========================================================

    public int QueueCount => queue.Count;
}