using UnityEngine;

public class ArenaController : MonoBehaviour
{
    [Header("Character Engine")]
    [SerializeField] private CharacterEngine characterEngine;

    [Header("Mask")]
    [SerializeField] private Transform blueMask;

    [Header("Fighters")]
    [SerializeField] private Transform blueFighter;
    [SerializeField] private Transform redFighter;

    [Header("Animators")]
    [SerializeField] private Animator blueAnimator;
    [SerializeField] private Animator redAnimator;
    [SerializeField] private Animator dividerAnimator;

    [Header("Divider")]
    [SerializeField] private RectTransform arenaDivider;

    [Header("Arena")]
    [SerializeField] private float leftLimit = -3f;
    [SerializeField] private float rightLimit = 3f;
    [SerializeField] private float dangerZone = 0.9f;
    [SerializeField] private float defeatedZone = 2f;

    [Header("Movement")]
    [SerializeField] private float movementPerPoint = 0.005f;
    [SerializeField] private float movementSpeed = 2.5f;
    [SerializeField] private float movementStopDelay = 0.08f;

    [Header("Victory")]
    [SerializeField] private float victoryFighterOffset = 0.3f;

    [Header("Health Bars")]
    [SerializeField] private HealthBarBehaviour blueHealthBar;
    [SerializeField] private HealthBarBehaviour redHealthBar;

    [Header("Idle Movement")]
    [SerializeField] private float idleMovementAmount = 0.14f;
    [SerializeField] private float idleMovementSpeed = 2.2f;

    [Header("Victory")]
    [SerializeField] private float victoryMargin = 0.20f;

    private float idleTime;

    private float battlePosition = 0f;
    private float targetBattlePosition = 0f;
    private float lastMovementTime;
    private bool battleFinished = false;
    public bool BattleFinished => battleFinished;

    public float BattlePosition => battlePosition;
    private FighterSide arenaWinner = FighterSide.None;

    public FighterSide ArenaWinner => arenaWinner;

    private void Start()
    {
        ResetArena();
    }

    public void UpdateArena(float bluePower, float redPower)
    {
        if (battleFinished)
            return;

        targetBattlePosition =
            (bluePower - redPower) * movementPerPoint;

        targetBattlePosition = Mathf.Clamp(
            targetBattlePosition,
            leftLimit,
            rightLimit
        );

        UpdateHealthBars();
        UpdateAnimations();
        CheckDefeat();
    }

    private void UpdateIdleMovement()
    {
        idleTime += Time.deltaTime * idleMovementSpeed;

        float offset = Mathf.Sin(idleTime) * idleMovementAmount;

        UpdateArenaVisual(offset);
    }
    private void UpdateHealthBars()
    {
        // Os dois começam com 100% no centro.
        float blueHealth = 1f;
        float redHealth = 1f;

        // BLUE está avançando
        if (battlePosition > 0f)
        {
            float progress = Mathf.InverseLerp(
                0f,
                rightLimit,
                battlePosition
            );

            // Red perde vida
            redHealth = 1f - progress;

            // Blue continua com 100%
            blueHealth = 1f;
        }

        // RED está avançando
        else if (battlePosition < 0f)
        {
            float progress = Mathf.InverseLerp(
                0f,
                Mathf.Abs(leftLimit),
                Mathf.Abs(battlePosition)
            );

            // Blue perde vida
            blueHealth = 1f - progress;

            // Red continua com 100%
            redHealth = 1f;
        }

        blueHealthBar.SetHealth(blueHealth);
        redHealthBar.SetHealth(redHealth);
    }
    private void ResolveFighterAnimators()
    {
        if (characterEngine == null)
            return;

        // =====================================================
        // LEFT
        // =====================================================

        GameObject leftCharacter =
            characterEngine.GetCurrentCharacter(FighterSide.Left);

        if (leftCharacter != null)
        {
            blueFighter = leftCharacter.transform;

            Animator animator =
                leftCharacter.GetComponentInChildren<Animator>();

            if (animator != null)
                blueAnimator = animator;
        }

        // =====================================================
        // RIGHT
        // =====================================================

        GameObject rightCharacter =
            characterEngine.GetCurrentCharacter(FighterSide.Right);

        if (rightCharacter != null)
        {
            redFighter = rightCharacter.transform;

            Animator animator =
                rightCharacter.GetComponentInChildren<Animator>();

            if (animator != null)
                redAnimator = animator;
        }
    }
    private void CheckDefeat()
    {
        float blueVictoryLimit = rightLimit - victoryMargin;
        float redVictoryLimit = leftLimit + victoryMargin;

        if (battlePosition >= blueVictoryLimit)
        {
            battleFinished = true;
            arenaWinner = FighterSide.Left;
            Debug.Log("BLUE WINS!");
        }
        else if (battlePosition <= redVictoryLimit)
        {
            battleFinished = true;
            arenaWinner = FighterSide.Right;
            Debug.Log("RED WINS!");
        }
    }

    private void UpdateArenaVisual(float visualOffset = 0f)
    {
        float boundary = battlePosition + visualOffset;

        // =====================================================
        // DIVISOR
        // =====================================================

        UpdateDividerPosition(boundary);

        // =====================================================
        // MÁSCARA
        // =====================================================

        if (blueMask != null)
        {
            blueMask.position = new Vector3(
                boundary - 5f,
                blueMask.position.y,
                blueMask.position.z
            );
        }

        // =====================================================
        // LEFT FIGHTER
        // =====================================================

        if (blueFighter != null)
        {
            Vector3 bluePosition = blueFighter.position;

            bluePosition.x =
                boundary - characterEngine.GetFighterOffset();

            blueFighter.position = bluePosition;
        }

        // =====================================================
        // RIGHT FIGHTER
        // =====================================================

        if (redFighter != null)
        {
            Vector3 redPosition = redFighter.position;

            redPosition.x =
                boundary + characterEngine.GetFighterOffset();

            redFighter.position = redPosition;
        }
    }

    private void Update()
    {
        if (battleFinished)
            return;

        battlePosition = Mathf.MoveTowards(
            battlePosition,
            targetBattlePosition,
            movementSpeed * Time.deltaTime
        );

        bool isMoving = !Mathf.Approximately(
            battlePosition,
            targetBattlePosition
        );

        if (isMoving)
        {
            lastMovementTime = Time.time;

            if (dividerAnimator != null)
                dividerAnimator.SetBool("IsMoving", true);
        }

        // =====================================================
        // PEGA OS PERSONAGENS ATUAIS PRIMEIRO
        // =====================================================

        ResolveFighterAnimators();

        // =====================================================
        // VISUAL
        // =====================================================

        UpdateHealthBars();
        UpdateArenaVisual();

        UpdateAnimations();
        CheckDefeat();

        // =====================================================
        // PARA O DIVISOR
        // =====================================================

        if (dividerAnimator != null &&
            dividerAnimator.GetBool("IsMoving"))
        {
            if (Time.time - lastMovementTime > movementStopDelay)
            {
                dividerAnimator.SetBool("IsMoving", false);
            }
        }

        // =====================================================
        // IDLE MOVEMENT
        // =====================================================

        UpdateIdleMovement();
    }

    private void UpdateAnimations()
    {
        if (battleFinished)
            return;

        // =====================================================
        // PEGA O PERSONAGEM ATIVO
        // =====================================================

        ResolveFighterAnimators();

        if (blueAnimator == null || redAnimator == null)
            return;

        // =====================================================
        // ESTADO INICIAL
        // =====================================================

        if (!blueAnimator.GetBool("IsPushing") &&
            !blueAnimator.GetBool("IsStrong") &&
            !blueAnimator.GetBool("IsDefeated"))
        {
            blueAnimator.SetBool("IsPushing", true);
            blueAnimator.SetBool("IsStrong", false);
            blueAnimator.SetBool("IsDefeated", false);
        }

        if (!redAnimator.GetBool("IsPushing") &&
            !redAnimator.GetBool("IsStrong") &&
            !redAnimator.GetBool("IsDefeated"))
        {
            redAnimator.SetBool("IsPushing", true);
            redAnimator.SetBool("IsStrong", false);
            redAnimator.SetBool("IsDefeated", false);
        }

        // =====================================================
        // BLUE ESTÁ GANHANDO
        // =====================================================

        if (battlePosition >= 0f)
        {
            // -------------------------------------------------
            // ZONA DE BATALHA
            // -------------------------------------------------

            if (battlePosition < dangerZone)
            {
                blueAnimator.SetBool("IsPushing", true);
                blueAnimator.SetBool("IsStrong", false);
                blueAnimator.SetBool("IsDefeated", false);

                redAnimator.SetBool("IsPushing", true);
                redAnimator.SetBool("IsStrong", false);
                redAnimator.SetBool("IsDefeated", false);
            }

            // -------------------------------------------------
            // ZONA DE PERIGO
            // -------------------------------------------------

            else if (battlePosition < defeatedZone)
            {
                blueAnimator.SetBool("IsPushing", false);
                blueAnimator.SetBool("IsStrong", true);
                blueAnimator.SetBool("IsDefeated", false);

                redAnimator.SetBool("IsPushing", false);
                redAnimator.SetBool("IsStrong", true);
                redAnimator.SetBool("IsDefeated", false);
            }

            // -------------------------------------------------
            // ZONA DEFEATED
            // -------------------------------------------------

            else
            {
                blueAnimator.SetBool("IsPushing", false);
                blueAnimator.SetBool("IsStrong", true);
                blueAnimator.SetBool("IsDefeated", false);

                redAnimator.SetBool("IsPushing", false);
                redAnimator.SetBool("IsStrong", false);
                redAnimator.SetBool("IsDefeated", true);
            }
        }

        // =====================================================
        // RED ESTÁ GANHANDO
        // =====================================================

        else
        {
            // -------------------------------------------------
            // ZONA DE BATALHA
            // -------------------------------------------------

            if (battlePosition > -dangerZone)
            {
                redAnimator.SetBool("IsPushing", true);
                redAnimator.SetBool("IsStrong", false);
                redAnimator.SetBool("IsDefeated", false);

                blueAnimator.SetBool("IsPushing", true);
                blueAnimator.SetBool("IsStrong", false);
                blueAnimator.SetBool("IsDefeated", false);
            }

            // -------------------------------------------------
            // ZONA DE PERIGO
            // -------------------------------------------------

            else if (battlePosition > -defeatedZone)
            {
                redAnimator.SetBool("IsPushing", false);
                redAnimator.SetBool("IsStrong", true);
                redAnimator.SetBool("IsDefeated", false);

                blueAnimator.SetBool("IsPushing", false);
                blueAnimator.SetBool("IsStrong", true);
                blueAnimator.SetBool("IsDefeated", false);
            }

            // -------------------------------------------------
            // ZONA DEFEATED
            // -------------------------------------------------

            else
            {
                redAnimator.SetBool("IsPushing", false);
                redAnimator.SetBool("IsStrong", true);
                redAnimator.SetBool("IsDefeated", false);

                blueAnimator.SetBool("IsPushing", false);
                blueAnimator.SetBool("IsStrong", false);
                blueAnimator.SetBool("IsDefeated", true);
            }
        }
    }

    public void RefreshFighterStates()
    {
        UpdateAnimations();
    }

    public void SetVictory(FighterSide winner)
    {
        ResolveFighterAnimators();

        if (blueAnimator == null || redAnimator == null)
            return;

        if (winner == FighterSide.Left)
        {
            blueAnimator.SetBool("IsVictory", true);
            redAnimator.SetBool("IsDefeated", true);

            if (blueFighter != null)
            {
                Vector3 position = blueFighter.position;

                position.x -= victoryFighterOffset;

                blueFighter.position = position;
            }
        }
        else
        {
            redAnimator.SetBool("IsVictory", true);
            blueAnimator.SetBool("IsDefeated", true);

            if (redFighter != null)
            {
                Vector3 position = redFighter.position;

                position.x += victoryFighterOffset;

                redFighter.position = position;
            }
        }
    }

    public void ResetArena()
    {
        battleFinished = false;
        arenaWinner = FighterSide.None;
        battlePosition = 0f;
        targetBattlePosition = 0f;
        lastMovementTime = 0f;
        idleTime = 0f;

        // Pega os personagens atualmente ativos
        ResolveFighterAnimators();

        UpdateHealthBars();

        Debug.Log("RESET ARENA -> Position: 0");

        UpdateArenaVisual();

        if (blueAnimator != null)
        {
            blueAnimator.SetBool("IsPushing", false);
            blueAnimator.SetBool("IsStrong", false);
            blueAnimator.SetBool("IsDefeated", false);
            blueAnimator.SetBool("IsVictory", false);
        }

        if (redAnimator != null)
        {
            redAnimator.SetBool("IsPushing", false);
            redAnimator.SetBool("IsStrong", false);
            redAnimator.SetBool("IsDefeated", false);
            redAnimator.SetBool("IsVictory", false);
        }
    }

    private void UpdateDividerPosition(float boundary)
    {
        if (arenaDivider == null)
            return;

        Camera cam = Camera.main;

        if (cam == null)
            return;

        // O ponto exato da divisão no mundo
        Vector3 worldPoint = new Vector3(
            boundary,
            blueFighter.position.y,
            blueFighter.position.z
        );

        // Converte World Space -> Screen Space
        Vector3 screenPoint = cam.WorldToScreenPoint(worldPoint);

        // Converte Screen Space -> Local Space do Panel
        RectTransform parentRect =
            arenaDivider.parent as RectTransform;

        if (parentRect == null)
            return;

        Vector2 localPoint;

        Canvas canvas = arenaDivider.GetComponentInParent<Canvas>();

        Camera canvasCamera = null;

        if (canvas != null &&
            canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            canvasCamera = canvas.worldCamera;
        }

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentRect,
            screenPoint,
            canvasCamera,
            out localPoint
        );

        // Mantém a posição vertical original
        Vector2 position = arenaDivider.anchoredPosition;

        position.x = localPoint.x;

        arenaDivider.anchoredPosition = position;
    }

    public bool IsMovementComplete
    {
        get
        {
            if (dividerAnimator == null)
                return true;

            return !dividerAnimator.GetBool("IsMoving");
        }
    }
}