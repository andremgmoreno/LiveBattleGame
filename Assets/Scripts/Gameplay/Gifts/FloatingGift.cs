using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class FloatingGift : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text usernameText;

    [Header("Movement")]
    [SerializeField] private float moveDuration = 2.5f;
    [SerializeField] private float moveDistance = 500f;
    [SerializeField] private float horizontalMovement = 40f;
    [SerializeField] private float floatFrequency = 2f;

    [Header("Fade")]
    [SerializeField] private float fadeStart = 0.65f;


    private CanvasGroup canvasGroup;
    private RectTransform rectTransform;
    private GiftFloatingManager manager;
    private RectTransform iconRectTransform;
    private float currentMoveDuration;
    private float currentHorizontalMovement;
    private float currentFloatFrequency;
    private float targetScale;
    private float floatPhase;
    private bool iconIsFlipped;
    private FighterSide team;

    private void Awake()
    {
        iconRectTransform = icon.rectTransform;

        rectTransform = GetComponent<RectTransform>();

        canvasGroup = GetComponent<CanvasGroup>();

        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    public void Initialize(
    Sprite sprite,
    string username,
    Vector2 startPosition,
    bool flipIcon,
    GiftFloatingManager giftManager,
    GiftAction action,
    FighterSide giftTeam)
    {
        manager = giftManager;
        team = giftTeam;

        icon.sprite = sprite;
        usernameText.text = username;

        iconIsFlipped = flipIcon;

        iconRectTransform.localScale =
            new Vector3(
                iconIsFlipped ? -1f : 1f,
                1f,
                1f
            );

        rectTransform.anchoredPosition = startPosition;

        canvasGroup.alpha = 1f;

        // Velocidade baseada na força do presente
        currentMoveDuration =
            GetMoveDuration(action);

        targetScale = GetGiftScale(action);

        // Pequena variação para não ficarem todos iguais
        currentMoveDuration *=
            UnityEngine.Random.Range(0.95f, 1.05f);

        currentHorizontalMovement =
            horizontalMovement *
            UnityEngine.Random.Range(0.8f, 1.2f);

        currentFloatFrequency =
            floatFrequency *
            UnityEngine.Random.Range(0.85f, 1.15f);

        StartCoroutine(FloatAndFade());
    }
   
    private float GetGiftScale(GiftAction action)
    {
        switch (action)
        {
            case GiftAction.StrongAttack:
                return 1f;

            case GiftAction.Fatality:
                return 1.5f;

            case GiftAction.Ultimate:
                return 1.5f;

            default:
                return 1.0f;
        }
    }

    private float GetMoveDuration(GiftAction action)
    {
        switch (action)
        {
            case GiftAction.StrongAttack:
                return 5.7f;

            case GiftAction.Fatality:
                return 7f;

            case GiftAction.Ultimate:
                return 8.0f;

            default:
                return moveDuration;
        }
    }
    private IEnumerator FloatAndFade()
    {
        Vector2 startPosition = rectTransform.anchoredPosition;

        Vector2 targetPosition =
            startPosition + Vector2.up * moveDistance;

        float elapsed = 0f;

        while (elapsed < currentMoveDuration)
        {
            elapsed += Time.deltaTime;

            float t =
                Mathf.Clamp01(elapsed / currentMoveDuration);

            float scaleT =
                Mathf.Clamp01(t / 0.12f);

            float currentScale =
                Mathf.Lerp(
                    targetScale * 0.8f,
                    targetScale,
                    scaleT
                );

            float scaleX =
                iconIsFlipped
                    ? -currentScale
                    : currentScale;

            iconRectTransform.localScale =
                new Vector3(
                    scaleX,
                    currentScale,
                    1f
                );

            // Vertical movement
            float y =
                Mathf.Lerp(
                    startPosition.y,
                    targetPosition.y,
                    t
                );

            // Smooth horizontal floating movement
            float wave =
                Mathf.Sin(
                    t * Mathf.PI * 2f * currentFloatFrequency
                    + floatPhase
                ) * currentHorizontalMovement;

            float x =
                startPosition.x + wave;

            rectTransform.anchoredPosition =
                new Vector2(x, y);

            // Fade near the end
            if (t > fadeStart)
            {
                float fadeT =
                    Mathf.InverseLerp(
                        fadeStart,
                        1f,
                        t
                    );

                canvasGroup.alpha =
                    Mathf.Lerp(
                        1f,
                        0f,
                        fadeT
                    );
            }

            yield return null;
        }

        canvasGroup.alpha = 0f;

        gameObject.SetActive(false);

        if (manager != null)
        {
            manager.OnFloatingGiftFinished(team);
        }
    }

}