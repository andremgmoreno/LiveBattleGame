using System.Collections;
using UnityEngine;

public class FatalityController : MonoBehaviour
{
    [SerializeField] private CharacterEngine characterEngine;

    [Header("Movement")]
    [SerializeField] private float leftStartX = -750f;
    [SerializeField] private float rightStartX = 750f;

    [SerializeField] private float leftTargetY = 1100f;
    [SerializeField] private float rightTargetY = 1150f;

    [SerializeField] private float flyDuration = 0.6f;

    [Header("Divider")]
    [SerializeField] private RectTransform arenaDivider;

    [Header("Animator")]
    [SerializeField] private Animator animator;

    private RectTransform rectTransform;
    private Coroutine movementCoroutine;

    private bool fatalityPlaying;
    private bool explosionRequested;

    private FighterSide currentSide;

    public bool IsPlaying => fatalityPlaying;

    public bool HasReachedDivider { get; private set; }

    private static readonly int IsExplode =
        Animator.StringToHash("IsExplode");

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();

        if (animator == null)
            animator = GetComponent<Animator>();
    }

    private void Start()
    {
        Hide();
    }

    public void PlayFatality(FighterSide side)
    {
        if (fatalityPlaying)
            return;

        currentSide = side;

        gameObject.SetActive(true);

        fatalityPlaying = true;
        HasReachedDivider = false;
        explosionRequested = false;

        Hide();

        if (animator == null)
        {
            Debug.LogError(
                "FatalityController → Animator is NULL."
            );

            fatalityPlaying = false;
            return;
        }

        animator.SetBool(IsExplode, false);

        // FORÇA O CLIP A RECOMEÇAR DO FRAME 0
        animator.Play("Fatality", 0, 0f);
        animator.Update(0f);

        if (movementCoroutine != null)
            StopCoroutine(movementCoroutine);

        movementCoroutine =
            StartCoroutine(FlyToDivider());
    }

    public void ResetFatality()
    {
        StopAllCoroutines();

        HasReachedDivider = false;
        explosionRequested = false;
        fatalityPlaying = false;

        if (animator != null)
        {
            animator.SetBool(IsExplode, false);
            animator.Play("Fatality", 0, 0f);
            animator.Update(0f);
        }

        Hide();

        gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!fatalityPlaying)
            return;

        if (!HasReachedDivider)
            return;

        if (arenaDivider == null)
            return;

        Vector2 position =
            rectTransform.anchoredPosition;

        float dividerX =
            arenaDivider.anchoredPosition.x;

        float halfWidth =
            rectTransform.rect.width * 0.5f;

        if (currentSide == FighterSide.Left)
        {
            position.x =
                dividerX - halfWidth;
        }
        else
        {
            position.x =
                dividerX + halfWidth;
        }

        position.y =
            GetTargetY();

        rectTransform.anchoredPosition =
            position;
    }

    private IEnumerator FlyToDivider()
    {
        Debug.Log(
            $"FATALITY → START MOVEMENT | SIDE={currentSide}"
        );

        float startX =
            GetStartX();

        float targetY =
            GetTargetY();

        Vector2 position =
            rectTransform.anchoredPosition;

        position.x = startX;
        position.y = targetY;

        rectTransform.anchoredPosition =
            position;

        if (animator != null)
        {
            animator.Play(
                "Fatality",
                0,
                0f
            );
        }

        float elapsed = 0f;

        while (elapsed < flyDuration)
        {
            elapsed += Time.deltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed / flyDuration
                );

            t = Mathf.SmoothStep(
                0f,
                1f,
                t
            );

            float currentTargetX =
                GetDividerTargetX();

            position.x =
                Mathf.Lerp(
                    startX,
                    currentTargetX,
                    t
                );

            position.y =
                targetY;

            rectTransform.anchoredPosition =
                position;

            yield return null;
        }

        float finalTargetX =
            GetDividerTargetX();

        position.x =
            finalTargetX;

        position.y =
            targetY;

        rectTransform.anchoredPosition =
            position;

        HasReachedDivider = true;

        movementCoroutine = null;

        Debug.Log(
            $"FATALITY → ARRIVED AT DIVIDER | " +
            $"SIDE={currentSide} | X={finalTargetX}"
        );

        if (explosionRequested)
        {
            Debug.Log(
                "FATALITY → PENDING EXPLOSION → TRIGGERING"
            );

            TriggerExplosion();
        }
    }

    public void Explode()
    {
        if (!fatalityPlaying)
            return;

        explosionRequested = true;

        if (!HasReachedDivider)
        {
            Debug.Log(
                $"FATALITY → WAITING FOR DIVIDER | SIDE={currentSide}"
            );

            return;
        }

        TriggerExplosion();
    }

    private void TriggerExplosion()
    {
        if (!fatalityPlaying)
            return;

        if (animator == null)
            return;

        if (animator.GetBool(IsExplode))
            return;

        explosionRequested = false;

        Debug.Log(
            $"FATALITY → EXPLOSION START | SIDE={currentSide}"
        );

        animator.SetBool(
            IsExplode,
            true
        );

        StartCoroutine(
            HideAfterExplosion()
        );
    }

    private IEnumerator HideAfterExplosion()
    {
        if (animator == null)
            yield break;

        // Espera o Animator realmente sair da transição
        yield return null;

        float timeout = 3f;
        float elapsed = 0f;

        while (elapsed < timeout)
        {
            AnimatorStateInfo stateInfo =
                animator.GetCurrentAnimatorStateInfo(0);

            if (!animator.IsInTransition(0))
            {
                // Quando a animação chegou ao fim.
                if (stateInfo.normalizedTime >= 1f)
                {
                    break;
                }
            }

            elapsed += Time.deltaTime;

            yield return null;
        }

        Hide();

        HasReachedDivider = false;
        fatalityPlaying = false;

        gameObject.SetActive(false);

        Debug.Log(
            $"FATALITY → FINISHED | SIDE={currentSide}"
        );
    }
    private float GetStartX()
    {
        return currentSide == FighterSide.Left
            ? leftStartX
            : rightStartX;
    }

    private float GetTargetY()
    {
        return currentSide == FighterSide.Left
            ? leftTargetY
            : rightTargetY;
    }

    private float GetDividerTargetX()
    {
        if (arenaDivider == null)
        {
            return 0f;
        }

        float dividerX =
            arenaDivider.anchoredPosition.x;

        float halfWidth =
            rectTransform.rect.width * 0.5f;

        if (currentSide == FighterSide.Left)
        {
            return dividerX - halfWidth;
        }

        return dividerX + halfWidth;
    }

    public void Hide()
    {
        if (rectTransform == null)
        {
            rectTransform =
                GetComponent<RectTransform>();
        }

        Vector2 position =
            rectTransform.anchoredPosition;

        position.x =
            GetStartX();

        position.y =
            GetTargetY();

        rectTransform.anchoredPosition =
            position;

        if (animator != null)
        {
            animator.SetBool(
                IsExplode,
                false
            );
        }
    }
}