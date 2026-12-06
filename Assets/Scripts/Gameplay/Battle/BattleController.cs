using System.Collections;
using System.Collections.Generic;
using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using static BattleAction;

public class BattleController : MonoBehaviour
{
    [SerializeField] private YouTubeLiveBridge youtubeLiveBridge;
    [SerializeField] private TwitchLiveBridge twitchLiveBridge;

    [Header("Ranking")]
    [SerializeField] private RankingEngine rankingEngine;

    [Header("Battle Sound Engine")]
    [SerializeField] private BattleSoundEngine battleSoundEngine;

    [Header("Player Names")]
    [SerializeField] private TMP_Text leftPlayerNameText;
    [SerializeField] private TMP_Text rightPlayerNameText;

    [Header("Player Pre-Battle Times")]
    [SerializeField] private TMP_Text leftTimePreBattleText;
    [SerializeField] private TMP_Text rightTimePreBattleText;

    [Header("Battle Transition Cover")]
    [SerializeField]
    private GameObject battleTransitionCover;

    [Header("Pre-Battle")]
    [SerializeField]
    private PreBattleSequenceController preBattleSequenceController;

    private bool preBattleSequenceStarted;
    private bool preBattleSequenceCompleted;

    [Header("Battle Command Labels")]
    [SerializeField] private TMP_Text leftCommandLabel1;
    [SerializeField] private TMP_Text leftCommandLabel2;
    [SerializeField] private TMP_Text rightCommandLabel1;
    [SerializeField] private TMP_Text rightCommandLabel2;

    [SerializeField] private TMP_Text leftCommandLabel2YT;
    [SerializeField] private TMP_Text leftCommandLabel3YT;
    [SerializeField] private TMP_Text rightCommandLabel2YT;
    [SerializeField] private TMP_Text rightCommandLabel3YT;

    [SerializeField] private GameObject menuTeamLeft;
    [SerializeField] private GameObject menuTeamRight;
    [SerializeField] private GameObject menuTeamLeftYoutube;
    [SerializeField] private GameObject menuTeamRightYoutube;

    [Header("Idle Command Labels")]
    [SerializeField] private TMP_Text leftCommandSplashLabel1;
    [SerializeField] private TMP_Text leftCommandSplashLabel2;
    [SerializeField] private TMP_Text leftCommandSplashLabel3;
    [SerializeField] private TMP_Text rightCommandSplashLabel1;
    [SerializeField] private TMP_Text rightCommandSplashLabel2;
    [SerializeField] private TMP_Text rightCommandSplashLabel3;

    [Header("Gift Visuals")]
    [SerializeField] private GiftFloatingManager giftFloatingManager;

    [Header("Team Selection Visuals")]
    [SerializeField] private TeamSelectionFloatingEngine teamSelectionFloatingEngine;

    [Header("Fighters")]
    [SerializeField] private FighterController blueFighter;
    [SerializeField] private FighterController redFighter;

    [Header("Attack Timing")]
    [SerializeField] private float attackDuration = 0.2f;

    [Header("Arena")]
    [SerializeField] private ArenaController arenaController;
    [SerializeField] private AudioEngine audioEngine;
    [SerializeField] private ArenaEngine arenaEngine;
    [SerializeField] private CharacterEngine characterEngine;

    [Header("Battle")]
    [SerializeField] private float powerPerTap = 1f;
    [SerializeField] private GiftDatabase giftDatabase;

    [Header("Competition Timer")]
    [SerializeField] private float competitionDuration = 30f;
    [SerializeField] private TMP_Text competitionTimerText;

    [Header("Victory Videos")]
    [SerializeField] private VideoPlayer victoryVideoPlayer;
    [SerializeField] private VideoClip empateVideo;
    [SerializeField] private GameObject victoryVideoImage;
    [SerializeField] private TMP_Text competitionFinalMessageText;
    [SerializeField] private GameObject competitionFinalMessagePanel;
    [SerializeField] private float finalMessageFadeDuration = 0.6f;

    private readonly BattleCountdown competitionTimer =
        new BattleCountdown();

    [Header("Victory")]
    [SerializeField] private float victoryDuration = 2f;
    [SerializeField] private float fireworksDelay = 0.3f;
    [SerializeField] private GameObject victoryFireworks;

    [Header("Score")]
    [SerializeField] private TMP_Text leftScoreText;
    [SerializeField] private TMP_Text rightScoreText;

    [Header("Score Icons")]
    [SerializeField] private UnityEngine.UI.Image blueScoreIcon;
    [SerializeField] private UnityEngine.UI.Image redScoreIcon;

    [Header("Ultimate Video")]
    [SerializeField] private VideoPlayer ultimateVideoPlayer;
    [SerializeField] private RawImage ultimateVideoImage;
    [SerializeField] private TMP_Text ultimateThankYouText;

    [Header("Like Battle")]
    [SerializeField] private LikeBattleEngine likeBattleEngine;

    private bool processingBlueQueue;
    private bool processingRedQueue;

    [Header("Idle")]
    [SerializeField] private IdleInteractionEngine idleInteractionEngine;

    [Header("Movement Weight")]
    private float blueMovementPower = 0f;
    private float redMovementPower = 0f;

    private float bluePower;
    private float redPower;

    private int blueWins = 0;
    private int redWins = 0;

    private bool ultimateVideoPlaying = false;
    private bool ultimateTriggered = false;

    private BattleState battleState = BattleState.Waiting;
    public BattleState CurrentState => battleState;

    public float BluePower => bluePower;
    public float RedPower => redPower;

    private bool competitionFinishing = false;

    private Queue<BattleAction> blueQueue = new Queue<BattleAction>();
    private Queue<BattleAction> redQueue = new Queue<BattleAction>();
    private readonly Queue<BattleAction> ultimateQueue =
        new Queue<BattleAction>();

    private bool processingUltimate;
    private FighterSide lastActionSide = FighterSide.Left;
    private bool engineBusy = false;
    private bool roundResetting = false;
    private bool startingBattle;
    public bool BattleInputLocked { get; set; }

    public bool IsYoutubeTwitchEnabled { 
        get 
        {
            return youtubeLiveBridge.IsYouTubeEnabled || twitchLiveBridge.IsEnabled;
        } 
    }

    private void Start()
    {
        ConfigurePlatformMenu();

        // =====================================================
        // CHARACTER ENGINE IS ALREADY INITIALIZED HERE
        // =====================================================

        UpdatePlayerNames();
        UpdatePreBattleTime();
        UpdateCharacterCommands();
        UpdateScoreIcons();

        // =====================================================
        // FIRST THING OF THE GAME:
        // PRE-BATTLE SEQUENCE
        // =====================================================

        StartCoroutine(
            StartBattleFlow()
        );
    }
    private void ShowBattleTransitionCover()
    {
        if (battleTransitionCover != null)
            battleTransitionCover.SetActive(true);
    }

    private void HideBattleTransitionCover()
    {
        if (battleTransitionCover != null)
            battleTransitionCover.SetActive(false);
    }
    private void ConfigurePlatformMenu()
    {
        menuTeamLeft.SetActive(!IsYoutubeTwitchEnabled);
        menuTeamRight.SetActive(!IsYoutubeTwitchEnabled);

        menuTeamLeftYoutube.SetActive(IsYoutubeTwitchEnabled);
        menuTeamRightYoutube.SetActive(IsYoutubeTwitchEnabled);
    }


    private IEnumerator StartBattleFlow()
    {
        // =====================================================
        // FIRST BATTLE
        // BLACK COVER FROM THE VERY BEGINNING
        // =====================================================

        ShowBattleTransitionCover();

        // =====================================================
        // INPUT LOCKED DURING PRE-BATTLE
        // =====================================================

        BattleInputLocked = true;

        if (likeBattleEngine != null)
            likeBattleEngine.SetInputLocked(true);

        if (idleInteractionEngine != null)
            idleInteractionEngine.SetGameplayBusy(true);

        Debug.Log(
            "===== GAME START → PRE-BATTLE FIRST ====="
        );

        // =====================================================
        // PRE-BATTLE VIDEO
        // =====================================================

        if (preBattleSequenceController != null)
        {
            preBattleSequenceStarted = true;

            // Começa a voz 1 segundo depois do início
            // do vídeo de pre-battle
            if (audioEngine != null)
            {
                audioEngine.PlayStartBattleVoice();
            }

            yield return StartCoroutine(
                preBattleSequenceController.PlaySequence()
            );

            preBattleSequenceCompleted = true;
            preBattleSequenceStarted = false;
        }
        else
        {
            Debug.LogWarning(
                "PRE-BATTLE SEQUENCE CONTROLLER IS NULL."
            );
        }

        // =====================================================
        // PRE-BATTLE VIDEO FINISHED
        // REMOVE BLACK COVER
        // =====================================================

        HideBattleTransitionCover();

        // =====================================================
        // BATTLE START AUDIO
        // =====================================================

        startingBattle = true;

        if (audioEngine != null)
        {
            audioEngine.PlayBattleStart();
        }

        // =====================================================
        // UNLOCK INPUT
        // =====================================================

        BattleInputLocked = false;

        if (likeBattleEngine != null)
            likeBattleEngine.SetInputLocked(false);

        Debug.Log(
            "BATTLE INPUT → UNLOCKED → " +
            "PRE-BATTLE VIDEO FINISHED"
        );

        // =====================================================
        // START REAL BATTLE
        // =====================================================

        StartCompetition();

        startingBattle = false;

        // =====================================================
        // START QUEUE PROCESSOR
        // =====================================================

        StartCoroutine(
            ProcessBattleQueues()
        );

        if (idleInteractionEngine != null)
            idleInteractionEngine.SetGameplayBusy(false);

        Debug.Log(
            "===== FIRST BATTLE STARTED ====="
        );
    }
    private void Awake()
    {
        if (likeBattleEngine != null)
            likeBattleEngine.OnStrongAttack += HandleLikeStrongAttack;

        // =====================================================
        // INITIAL STATE
        // =====================================================

        battleState = BattleState.Waiting;

        competitionTimer.Reset(competitionDuration);

        UpdateScoreUI();
        UpdateCompetitionTimerUI();

        // =====================================================
        // VICTORY VIDEO RESET
        // =====================================================

        if (victoryVideoPlayer != null)
        {
            victoryVideoPlayer.Stop();
            victoryVideoPlayer.clip = null;
        }

        if (victoryVideoImage != null)
        {
            victoryVideoImage.SetActive(false);
        }

        // =====================================================
        // FINAL MESSAGE RESET
        // =====================================================

        if (competitionFinalMessagePanel != null)
        {
            competitionFinalMessagePanel.SetActive(false);
        }

        // =====================================================
        // IMPORTANT:
        // DO NOT START ProcessBattleQueues() HERE.
        //
        // The first thing must be the Pre-Battle sequence.
        // =====================================================
    }

    private void OnDestroy()
    {
        if (likeBattleEngine != null)
            likeBattleEngine.OnStrongAttack -= HandleLikeStrongAttack;
    }

    private void HandleLikeStrongAttack(
    LikeBattleEngine.Team team,
    int amount,
    string username)
    {
        string attackSource =
            $"{username} TAPS";

        for (int i = 0; i < amount; i++)
        {
            if (team == LikeBattleEngine.Team.TeamLeft)
            {
                QueueStrongAttack(
                    FighterSide.Left,
                    attackSource
                );
            }
            else if (team == LikeBattleEngine.Team.TeamRight)
            {
                QueueStrongAttack(
                    FighterSide.Right,
                    attackSource
                );
            }
        }
    }
    private BattleAction GetNextTeamAction(
     Queue<BattleAction> queue)
    {
        return BattleActionQueueSelector.TakeNext(
            queue,
            GetActionPriority
        );
    }

    private void UpdateCharacterCommands()
    {
        if (characterEngine == null)
            return;

        string leftCommand =
            characterEngine.GetCharacterCommand(FighterSide.Left);

        string rightCommand =
            characterEngine.GetCharacterCommand(FighterSide.Right);

        leftCommandLabel1.text = leftCommand;
        leftCommandLabel2.text = leftCommand;
        rightCommandLabel1.text = rightCommand;
        rightCommandLabel2.text = rightCommand;

        leftCommandLabel2YT.text = leftCommand;
        leftCommandLabel3YT.text = leftCommand;
        rightCommandLabel2YT.text = rightCommand;
        rightCommandLabel3YT.text = rightCommand;

        leftCommandSplashLabel1.text = leftCommand;
        leftCommandSplashLabel2.text = leftCommand;
        leftCommandSplashLabel3.text = leftCommand;

        rightCommandSplashLabel1.text = rightCommand;
        rightCommandSplashLabel2.text = rightCommand;
        rightCommandSplashLabel3.text = rightCommand;
    }
    private IEnumerator ShowUltimateThankYouSequence(string username)
    {
        if (ultimateThankYouText == null)
            yield break;

        // 1 segundo invisível
        yield return new WaitForSeconds(0.5f);

        ultimateThankYouText.text = $"@{username}";

        ultimateThankYouText.gameObject.SetActive(true);

        StartCoroutine(
            BlinkUltimateThankYou()
        );
    }
    private void HideUltimateThankYou()
    {
        if (ultimateThankYouText == null)
            return;

        ultimateThankYouText.gameObject.SetActive(false);
    }
    private int GetActionPriority(BattleAction action)
    {
        if (action == null)
            return -1;

        // STRONG ATTACK
        if (action.Type == BattleActionType.StrongAttack)
            return 1;

        // Gifts
        if (action.Type == BattleActionType.Gift)
        {
            if (giftDatabase == null)
                return 1;

            if (!giftDatabase.TryGetGift(
                action.GiftId,
                out GiftDefinition gift))
            {
                return 1;
            }

            switch (gift.action)
            {
                case GiftAction.Ultimate:
                    return 5;

                case GiftAction.Fatality:
                    return 4;

                case GiftAction.StrongAttack:
                    return 3;

                default:
                    return 1;
            }
        }

        return 1;
    }

    private IEnumerator ProcessStrongAttack(FighterSide side)
    {
        Debug.Log($"STRONG ATTACK START → {side}");

        if (battleState == BattleState.Waiting)
            StartCompetition();

        if (battleState != BattleState.Fighting)
        {
            Debug.Log(
                $"STRONG ATTACK CANCELLED → {side} | STATE={battleState}"
            );

            yield break;
        }

        if (characterEngine == null)
        {
            Debug.LogError("CharacterEngine is NULL.");
            yield break;
        }

        characterEngine.PlayStrongAttack(side);

        characterEngine.PlayActionAudio(
            side,
            CharacterActionType.StrongAttack
        );

        ProcessEvent(
            new BattleEvent(
                side,
                BattleEventType.Tap
            )
        );

        yield return new WaitForSeconds(attackDuration);

        if (roundResetting)
            yield break;

        arenaController.RefreshFighterStates();

        CheckVictory();
    }

    private IEnumerator ProcessBattleAction(BattleAction action)
    {
        if (BattleInputLocked || roundResetting)
            yield break;

        if (action == null)
            yield break;

        if (ultimateTriggered &&
            action.Type != BattleActionType.Gift)
        {
            yield break;
        }
        switch (action.Type)
        {
            case BattleActionType.StrongAttack:

                yield return StartCoroutine(
                    ProcessStrongAttack(action.Side)
                );

                break;


            case BattleActionType.Gift:

                if (giftDatabase == null)
                {
                    Debug.LogError(
                        "Gift Database is not assigned."
                    );

                    yield break;
                }

                if (!giftDatabase.TryGetGift(
                        action.GiftId,
                        out GiftDefinition gift))
                {
                    Debug.LogWarning(
                        $"Gift not found: {action.GiftId}"
                    );

                    yield break;
                }

                yield return StartCoroutine(
                    ProcessGift(gift)
                );

                break;
        }
    }
    private void ApplyGiftImpact(GiftDefinition gift)
    {
        if (gift == null)
            return;

        float movementPower =
            CalculateMovementPower(gift.points);

        switch (gift.team)
        {
            case FighterSide.Left:

                bluePower += gift.points;
                blueMovementPower += movementPower;

                blueFighter.AddPower(gift.points);

                break;

            case FighterSide.Right:

                redPower += gift.points;
                redMovementPower += movementPower;

                redFighter.AddPower(gift.points);

                break;
        }

        UpdateScoreUI();
        UpdateArena();
    }

    private IEnumerator ProcessBattleQueues()
    {
        while (true)
        {
            if (arenaController.BattleFinished)
            {
                yield return null;
                continue;
            }

            if (battleState == BattleState.Waiting)
            {
                StartCompetition();
            }

            if (battleState != BattleState.Fighting)
            {
                yield return null;
                continue;
            }

            // Start Blue processor
            if (!processingBlueQueue && blueQueue.Count > 0)
            {
                processingBlueQueue = true;

                StartCoroutine(
                    ProcessTeamQueue(FighterSide.Left)
                );
            }

            // Start Red processor
            if (!processingRedQueue && redQueue.Count > 0)
            {
                processingRedQueue = true;

                StartCoroutine(
                    ProcessTeamQueue(FighterSide.Right)
                );
            }

            yield return null;
        }
    }
    private IEnumerator ProcessTeamQueue(FighterSide side)
    {
        if (idleInteractionEngine != null)
            idleInteractionEngine.SetGameplayBusy(true);

        while (true)
        {
            if (processingUltimate)
            {
                yield return null;
                continue;
            }

            if (arenaController.BattleFinished ||
                roundResetting ||
                battleState != BattleState.Fighting)
            {
                break;
            }

            Queue<BattleAction> queue =
                side == FighterSide.Left
                    ? blueQueue
                    : redQueue;

            if (queue.Count == 0)
                break;

            BattleAction action =
                GetNextTeamAction(queue);

            if (action == null)
                break;

            Debug.Log(
                $"PROCESSING {side} → " +
                $"{action.Type} | " +
                $"REMAINING={queue.Count}"
            );

            yield return StartCoroutine(
                ProcessBattleAction(action)
            );

            lastActionSide = side;

            if (arenaController.BattleFinished)
            {
                CheckVictory();
                break;
            }
        }

        if (side == FighterSide.Left)
            processingBlueQueue = false;
        else
            processingRedQueue = false;

        if (!processingBlueQueue &&
            !processingRedQueue &&
            !processingUltimate &&
            !roundResetting)
        {
            if (idleInteractionEngine != null)
                idleInteractionEngine.SetGameplayBusy(false);
        }
    }

    private int actionSequence = 0;
    public void QueueStrongAttack(
    FighterSide side,
    string username)
    {
        if (BattleInputLocked)
            return;

        if (competitionFinishing)
            return;

        actionSequence++;

        BattleAction action = new BattleAction(
            side,
            BattleActionType.StrongAttack,
            null,
            username
        );

        // =====================================================
        // RANKING → STRONG ATTACK
        // =====================================================

        if (rankingEngine != null)
        {
            rankingEngine.AddPoints(
                username.Replace(" TAPS", "").Trim(),
                1
            );
        }

        // ============================================
        // L / B → GIFT VISUAL
        // ============================================

        if (giftFloatingManager != null)
        {
            giftFloatingManager.ShowGift(
                side,
                GiftAction.StrongAttack,
                username
            );
        }
        else
        {
            Debug.LogError(
                "LIGHT VISUAL → GiftFloatingManager IS NULL!"
            );
        }


        if (side == FighterSide.Left)
        {
            blueQueue.Enqueue(action);

            Debug.Log(
                $"QUEUE #{actionSequence} → BLUE STRONG ATTACK | " +
                $"BLUE QUEUE: {blueQueue.Count}"
            );
        }
        else
        {
            redQueue.Enqueue(action);

            Debug.Log(
                $"QUEUE #{actionSequence} → RED STRONG ATTACK | " +
                $"RED QUEUE: {redQueue.Count}"
            );
        }
    }

    public void ReceiveGiftEvent(GiftEvent giftEvent)
    {
        if (BattleInputLocked)
            return;

        if (competitionFinishing)
            return;

        if (giftEvent == null)
        {
            Debug.LogWarning("Received null GiftEvent.");
            return;
        }

        if (giftDatabase == null)
        {
            Debug.LogError("Gift Database is not assigned.");
            return;
        }

        if (!giftDatabase.TryGetGift(
            giftEvent.giftId,
            out GiftDefinition gift))
        {
            Debug.LogWarning(
                $"Gift not found: {giftEvent.giftId}"
            );

            return;
        }

        // =========================================================
        // RANKING → ADICIONA PONTOS DO SUPORTE
        // =========================================================

        if (rankingEngine != null)
        {
            rankingEngine.AddPoints(
                giftEvent.username,
                Mathf.RoundToInt(
                    gift.points * Mathf.Max(1, giftEvent.amount)
                )
            );
        }

        FighterSide side =
            giftEvent.team == FighterSide.Left.ToString()
                ? FighterSide.Left
                : FighterSide.Right;

        // =========================================================
        // ULTIMATE → FILA EXCLUSIVA
        // =========================================================

        if (gift.action == GiftAction.Ultimate)
        {
            ultimateQueue.Enqueue(
                new BattleAction(
                    side,
                    BattleActionType.Gift,
                    giftEvent.giftId,
                    giftEvent.username
                )
            );

            Debug.Log(
                $"ULTIMATE QUEUED → {side} | " +
                $"ULTIMATE QUEUE: {ultimateQueue.Count}"
            );

            if (!processingUltimate)
            {
                StartCoroutine(
                    ProcessUltimateQueue()
                );
            }

            return;
        }

        // =========================================================
        // TODOS OS OUTROS GIFTS → FILAS NORMAIS
        // =========================================================

        int actionCount = Mathf.Max(1, giftEvent.amount);

        for (int i = 0; i < actionCount; i++)
        {
            BattleAction action = new BattleAction(
                side,
                BattleActionType.Gift,
                giftEvent.giftId,
                giftEvent.username
            );

            if (side == FighterSide.Left)
            {
                blueQueue.Enqueue(action);
            }
            else
            {
                redQueue.Enqueue(action);
            }
        }

        Debug.Log(
            $"GIFT BATCH QUEUED → " +
            $"{giftEvent.giftId} | " +
            $"AMOUNT={actionCount} | " +
            $"TEAM={side} | " +
            $"QUEUE=" +
            $"{(side == FighterSide.Left ? blueQueue.Count : redQueue.Count)}"
        );
    }
    private IEnumerator WaitForArenaMovement()
    {
        Debug.Log(
    $"MOVEMENT WAIT START → {Time.time:F3}"
);

        while (!arenaController.IsMovementComplete &&
               !arenaController.BattleFinished)
        {
            yield return null;
        }

        Debug.Log(
    $"MOVEMENT WAIT END → {Time.time:F3}"
);

        if (arenaController.BattleFinished)
        {
            Debug.Log(
                "ARENA MOVEMENT FINISHED → BATTLE FINISHED"
            );
        }
        else
        {
            Debug.Log(
                "ARENA MOVEMENT FINISHED."
            );
        }
    }
    private IEnumerator ProcessGift(GiftDefinition gift)
    {
        if (BattleInputLocked || roundResetting)
            yield break;

        if (gift == null)
        {
            Debug.LogWarning("Gift is null.");
            yield break;
        }

        if (battleState != BattleState.Fighting)
        {
            Debug.Log(
                $"Gift ignored because battle state is {battleState}"
            );

            yield break;
        }

        Debug.Log(
            $"PROCESS GIFT: {gift.giftName} | " +
            $"TEAM: {gift.team} | " +
            $"ACTION: {gift.action} | " +
            $"POINTS: {gift.points}"
        );

        // =========================================================
        // 1. IMPACTO IMEDIATO
        // =========================================================

        ApplyGiftImpact(gift);

        // =========================================================
        // 2. FATALITY → DISPARO IMEDIATO
        // =========================================================

        if (gift.action == GiftAction.Fatality)
        {
            if (idleInteractionEngine != null)
                idleInteractionEngine.SetGameplayBusy(true);

            StartCoroutine(
                PlayGiftAnimation(
                    gift.team,
                    GiftAction.Fatality
                )
            );

            if (characterEngine != null)
            {
                characterEngine.PlayActionAudio(
                    gift.team,
                    CharacterActionType.FatalityMovement
                );
            }

            FatalityController fatalityController =
                characterEngine.GetFatalityController(gift.team);

            if (fatalityController != null)
            {
                fatalityController.PlayFatality(
                    gift.team
                );
            }

            if (characterEngine != null)
            {
                characterEngine.PlayActionAudio(
                    gift.team,
                    CharacterActionType.FatalityVoice
                );
            }

            yield return StartCoroutine(
                ProcessGiftEffect(gift)
            );

            yield break;
        }

        // =========================================================
        // 4. NORMAL GIFT
        // =========================================================

        yield return StartCoroutine(
            ProcessGiftEffect(gift)
        );
    }
    private IEnumerator ProcessUltimateQueue()
    {
        if (idleInteractionEngine != null)
            idleInteractionEngine.SetGameplayBusy(true);

        processingUltimate = true;

        while (ultimateQueue.Count > 0)
        {
            BattleAction action =
                ultimateQueue.Dequeue();

            FighterSide winner =
                action.Side;

            if (!giftDatabase.TryGetGift(
                action.GiftId,
                out GiftDefinition gift))
            {
                Debug.LogWarning(
                    $"ULTIMATE GIFT NOT FOUND → {action.GiftId}"
                );

                continue;
            }

            // Aplica pontos e movimentação imediatamente
            ApplyGiftImpact(gift);

            Debug.Log(
                $"ULTIMATE PROCESSING → {winner}"
            );

            ultimateTriggered = true;

            // APENAS VISUAL — NÃO BLOQUEIA O ULTIMATE
            StartCoroutine(
                PlayGiftAnimation(
                    winner,
                    GiftAction.Ultimate
                )
            );
            // Ultimate começa
            StartCoroutine(
                ShowUltimateThankYouSequence(action.Username)
            );

            ultimateVideoPlaying = true;

            yield return StartCoroutine(
                PlayUltimateVideo(winner)
            );

            ultimateVideoPlaying = false;

            HideUltimateThankYou();

            Debug.Log(
                $"ULTIMATE VIDEO FINISHED → {winner}"
            );


            yield return StartCoroutine(
                WaitForArenaMovement()
            );

            arenaController.RefreshFighterStates();


            Debug.Log(
                $"ULTIMATE → ARENA MOVEMENT FINISHED → VICTORY {winner}"
            );

            if (!roundResetting &&
                battleState != BattleState.Victory)
            {
                if (!IsYoutubeTwitchEnabled)
                {
                    EndBattle(winner);
                }
            }

            // Espera a RoundVictorySequence terminar
            yield return new WaitUntil(
                () => !roundResetting
            );

            ultimateTriggered = false;

            Debug.Log(
                $"ULTIMATE ROUND FINISHED → NEXT ULTIMATE"
            );
        }

        processingUltimate = false;

        if (!processingBlueQueue &&
            !processingRedQueue &&
            !roundResetting)
        {
            if (idleInteractionEngine != null)
                idleInteractionEngine.SetGameplayBusy(false);
        }
    }

    private IEnumerator BlinkUltimateThankYou()
    {
        if (ultimateThankYouText == null)
            yield break;

        Color color =
            ultimateThankYouText.color;

        float totalDuration = 4f;
        float elapsed = 0f;
        float blinkDuration = 0.25f;

        while (elapsed < totalDuration)
        {
            // Fade IN
            float time = 0f;

            while (time < blinkDuration &&
                   elapsed < totalDuration)
            {
                time += Time.deltaTime;
                elapsed += Time.deltaTime;

                float alpha =
                    Mathf.Lerp(
                        0.25f,
                        1f,
                        time / blinkDuration
                    );

                color.a = alpha;
                ultimateThankYouText.color = color;

                yield return null;
            }

            // Fade OUT
            time = 0f;

            while (time < blinkDuration &&
                   elapsed < totalDuration)
            {
                time += Time.deltaTime;
                elapsed += Time.deltaTime;

                float alpha =
                    Mathf.Lerp(
                        1f,
                        0.25f,
                        time / blinkDuration
                    );

                color.a = alpha;
                ultimateThankYouText.color = color;

                yield return null;
            }
        }

        // Finaliza invisível
        color.a = 0f;
        ultimateThankYouText.color = color;

        ultimateThankYouText.gameObject.SetActive(false);
    }

    private IEnumerator ProcessGiftEffect(
    GiftDefinition gift)
    {
        if (gift == null)
            yield break;

        // =========================================================
        // CHARACTER ANIMATION
        // =========================================================

        if (gift.action != GiftAction.Fatality)
        {
            Debug.Log(
    $"ANIMATION START → {gift.team} → {gift.action} → {Time.time:F3}"
);

            yield return StartCoroutine(
                PlayGiftAnimation(
                    gift.team,
                    gift.action
                )
            );

            Debug.Log(
    $"ANIMATION END → {gift.team} → {gift.action} → {Time.time:F3}"
);
        }

        // =========================================================
        // FATALITY → EXPLODE
        // =========================================================

        if (gift.action == GiftAction.Fatality)
        {
            FatalityController fatalityController =
                characterEngine.GetFatalityController(gift.team);

            if (fatalityController != null)
            {
                fatalityController.Explode();
            }

            if (characterEngine != null)
            {
                characterEngine.PlayActionAudio(
                    gift.team,
                    CharacterActionType.FatalityExplosion
                );
            }

            while (fatalityController != null &&
                   fatalityController.IsPlaying)
            {
                yield return null;
            }

            if (roundResetting)
                yield break;

            CheckVictory();

            yield break;
        }

        // =========================================================
        // NORMAL GIFT
        // =========================================================

        if (roundResetting)
            yield break;

        arenaController.RefreshFighterStates();

        CheckVictory();
    }
    public void StartCompetition()
    {
        if (competitionFinishing)
            return;

        if (battleState != BattleState.Waiting)
            return;

        // =====================================================
        // PRE-BATTLE INTRO
        // =====================================================

        if (preBattleSequenceController != null &&
            !preBattleSequenceCompleted)
        {
            if (!preBattleSequenceStarted)
            {
                preBattleSequenceStarted = true;

                StartCoroutine(
                    PlayPreBattleSequence()
                );
            }

            return;
        }

        // =====================================================
        // REAL BATTLE START
        // =====================================================

        UpdatePlayerNames();

        UpdatePreBattleTime();

        UpdateCharacterCommands();



        competitionTimer.Reset(competitionDuration);

        if (competitionFinalMessagePanel != null)
        {
            competitionFinalMessagePanel.SetActive(false);
        }

        // =====================================================
        // START BATTLE MUSIC
        // =====================================================

        if (audioEngine != null)
        {
            if (audioEngine != null &&
                characterEngine != null)
            {
                audioEngine.PlayBattleMusic(
                    characterEngine.GetBattleMusic()
                );
            }

            if (!startingBattle)
            {
                audioEngine.PlayBattleStart();
            }
        }

        competitionTimer.Start();

        battleState =
            BattleState.Fighting;

        if (battleSoundEngine != null)
        {
            battleSoundEngine.StartBattleSounds();
        }

        UpdateCompetitionTimerUI();

        Debug.Log(
            "COMPETITION STARTED!"
        );
    }
    private IEnumerator PlayPreBattleSequence()
    {
        Debug.Log(
            "===== STARTING PRE-BATTLE INTRO ====="
        );

        // =====================================================
        // PRE-BATTLE VIDEO
        // =====================================================

        // Começa a voz 1 segundo depois que o vídeo começar
        if (audioEngine != null)
        {
            audioEngine.PlayStartBattleVoice();
        }

        yield return StartCoroutine(
            preBattleSequenceController.PlaySequence()
        );

        Debug.Log(
            "===== PRE-BATTLE INTRO FINISHED ====="
        );

        preBattleSequenceCompleted = true;
        preBattleSequenceStarted = false;

        // =====================================================
        // START BATTLE AUDIO
        // =====================================================

        startingBattle = true;

        if (audioEngine != null)
        {
            audioEngine.PlayBattleStart();
        }

        // =====================================================
        // PRE-BATTLE VIDEO FINISHED
        // REMOVE BLACK COVER
        // =====================================================

        HideBattleTransitionCover();

        // =====================================================
        // UNLOCK INPUT
        // =====================================================

        BattleInputLocked = false;

        if (likeBattleEngine != null)
            likeBattleEngine.SetInputLocked(false);

        Debug.Log(
            "BATTLE INPUT → UNLOCKED → " +
            "PRE-BATTLE VIDEO FINISHED"
        );

        // =====================================================
        // START REAL BATTLE
        // =====================================================

        StartCompetition();

        startingBattle = false;
    }
    private float CalculateMovementPower(float points)
    {
        // YOUTUBE → movement smaller
        if (IsYoutubeTwitchEnabled)
        {
            if (points <= 1f)
                return 25f;

            if (points <= 50f)
                return 100f;

            return 250f;
        }

        // TIKTOK → current movement
        if (points <= 1f)
            return 25f;

        if (points <= 50f)
            return 250f;

        return 1200f;
    }

    private void Update()
    {
        UpdateCompetitionTimer();

        if (!engineBusy &&
            battleState == BattleState.Fighting &&
            arenaController.BattleFinished)
        {
            CheckVictory();
        }
    }

    private void UpdateCompetitionTimer()
    {
        if (!competitionTimer.IsRunning)
            return;

        if (competitionTimer.Advance(Time.deltaTime))
        {
            FinishBattleByTimer();

            return;
        }

        UpdateCompetitionTimerUI();
    }
    private void FinishBattleByTimer()
    {
        if (roundResetting)
            return;

        if (battleState != BattleState.Fighting)
            return;

        Debug.Log("===== BATTLE TIMER FINISHED =====");

        FighterSide winner;

        if (bluePower > redPower)
        {
            winner = FighterSide.Left;
        }
        else if (redPower > bluePower)
        {
            winner = FighterSide.Right;
        }
        else
        {
            winner = FighterSide.None;
        }

        Debug.Log(
            $"BATTLE TIMER WINNER → {winner} | " +
            $"LEFT={bluePower} | RIGHT={redPower}"
        );

        battleState = BattleState.Victory;

        EndBattle(winner);
    }
    private IEnumerator BlinkCompetitionFinishedText()
    {
        while (competitionFinishing)
        {
            competitionTimerText.alpha = 0f;

            yield return new WaitForSeconds(0.4f);

            competitionTimerText.alpha = 1f;

            yield return new WaitForSeconds(0.4f);
        }

        competitionTimerText.alpha = 1f;
    }
    private void UpdateCompetitionTimerUI()
    {
        if (competitionTimerText == null)
            return;

        int hours = Mathf.FloorToInt(
            competitionTimer.RemainingSeconds / 3600f
        );

        int minutes = Mathf.FloorToInt(
            (competitionTimer.RemainingSeconds % 3600f) / 60f
        );

        int seconds = Mathf.FloorToInt(
            competitionTimer.RemainingSeconds % 60f
        );

        competitionTimerText.text =
            $"{hours:00}:{minutes:00}:{seconds:00}";
    }

    private void FinishCompetition()
    {
        if (!competitionTimer.IsExpired)
            return;

        competitionTimer.Stop();
        competitionFinishing = true;

        StartCoroutine(
            FinishCompetitionAfterFlush()
        );
    }
    private IEnumerator FinishCompetitionAfterFlush()
    {
        Debug.Log("===== COMPETITION TIMER FINISHED → WAITING FOR FLUSH =====");

        yield return new WaitUntil(() =>
            blueQueue.Count == 0 &&
            redQueue.Count == 0 &&
            ultimateQueue.Count == 0 &&
            !processingBlueQueue &&
            !processingRedQueue &&
            !processingUltimate
        );

        Debug.Log("===== ALL BATTLE QUEUES FLUSHED =====");

        FighterSide winner;

        if (blueWins > redWins)
        {
            winner = FighterSide.Left;
        }
        else if (redWins > blueWins)
        {
            winner = FighterSide.Right;
        }
        else
        {
            winner = FighterSide.None;
        }

        Debug.Log($"FINAL WINNER AFTER FLUSH: {winner}");

        competitionFinishing = false;

        yield return StartCoroutine(
            CompetitionVictorySequence(winner)
        );
    }
    private IEnumerator CompetitionVictorySequence(FighterSide winner)
    {
        if (idleInteractionEngine != null)
            idleInteractionEngine.SetGameplayBusy(true);

        Debug.Log($"FINAL CHAMPION: {winner}");

        // =====================================================
        // VICTORY VIDEO
        // A MÚSICA CONTINUA DURANTE O VÍDEO
        // =====================================================

        yield return StartCoroutine(
            PlayVictoryVideo(winner)
        );

        // =====================================================
        // VICTORY VIDEO TERMINOU
        // AGORA PARA A MÚSICA DA BATALHA
        // =====================================================

        if (audioEngine != null)
        {
            audioEngine.StopBattleMusic();
        }

        Debug.Log(
            "BATTLE MUSIC STOPPED → VICTORY VIDEO FINISHED"
        );

        // =====================================================
        // FINAL MESSAGE
        // =====================================================

        ShowCompetitionFinalMessage(winner);

        battleState = BattleState.Victory;

        Debug.Log("COMPETITION FINISHED.");
    }

    private void ShowCompetitionFinalMessage(FighterSide winner)
    {
        if (competitionFinalMessageText == null)
        {
            Debug.LogWarning("COMPETITION FINAL MESSAGE TEXT = NULL");
            return;
        }

        string teamName;

        if (winner == FighterSide.Left)
        {
            teamName = "TEAM L";
        }
        else if (winner == FighterSide.Right)
        {
            teamName = "TEAM B";
        }
        else
        {
            teamName = "TEAM L e TEAM B";
        }

        competitionFinalMessageText.text =
            $"<b>Parabéns, {teamName}!</b>\n" +
            $"Obrigado pelo suporte.\n\n" +
            $"Voltamos em breve com uma nova live batalha.\n\n" +
            $"<b>Congratulations, {teamName}!</b>\n" +
            $"Thank you for your support.\n\n" +
            $"We'll be back soon with a new live battle.";

        if (competitionFinalMessagePanel != null)
        {
            competitionFinalMessagePanel.SetActive(true);

            CanvasGroup panelGroup =
                competitionFinalMessagePanel.GetComponent<CanvasGroup>();

            if (panelGroup == null)
            {
                panelGroup =
                    competitionFinalMessagePanel.AddComponent<CanvasGroup>();
            }

            panelGroup.alpha = 0f;

            StartCoroutine(FadeFinalMessage(panelGroup));
        }

        Debug.Log($"FINAL MESSAGE SHOWN FOR: {teamName}");
    }

    private IEnumerator FadeFinalMessage(CanvasGroup panelGroup)
    {
        float elapsed = 0f;

        while (elapsed < finalMessageFadeDuration)
        {
            elapsed += Time.deltaTime;

            panelGroup.alpha =
                Mathf.Clamp01(elapsed / finalMessageFadeDuration);

            yield return null;
        }

        panelGroup.alpha = 1f;

        Debug.Log("FINAL MESSAGE FADE IN FINISHED.");
    }

    private IEnumerator PlayVictoryVideo(FighterSide winner)
    {
        Debug.Log("===== PLAY VICTORY VIDEO START =====");
        Debug.Log($"WINNER: {winner}");

        if (victoryVideoPlayer == null)
        {
            Debug.LogError("VIDEO PLAYER = NULL");
            yield break;
        }

        if (victoryVideoImage == null)
        {
            Debug.LogError("VICTORY VIDEO IMAGE = NULL");
            yield break;
        }

        // =====================================================
        // SELECIONA O VIDEO
        // =====================================================

        VideoClip video = null;

        if (winner == FighterSide.None)
        {
            video = empateVideo;
        }
        else if (characterEngine != null)
        {
            video = characterEngine.GetVictoryVideo(winner);
        }

        if (video == null)
        {
            Debug.LogError($"VIDEO CLIP IS NULL FOR {winner}");
            yield break;
        }

        Debug.Log($"VIDEO CLIP SELECTED: {video.name}");
        Debug.Log($"VIDEO LENGTH: {video.length}");

        // =====================================================
        // CANVAS GROUP
        // =====================================================

        CanvasGroup canvasGroup =
            victoryVideoImage.GetComponent<CanvasGroup>();

        if (canvasGroup == null)
        {
            canvasGroup =
                victoryVideoImage.AddComponent<CanvasGroup>();
        }

        // Começa invisível
        canvasGroup.alpha = 0f;

        // =====================================================
        // PREPARA O VIDEO
        // =====================================================

        victoryVideoPlayer.Stop();
        victoryVideoPlayer.clip = null;

        victoryVideoPlayer.isLooping = false;
        victoryVideoPlayer.playOnAwake = false;

        victoryVideoPlayer.clip = video;

        victoryVideoPlayer.Prepare();

        while (!victoryVideoPlayer.isPrepared)
        {
            yield return null;
        }

        Debug.Log("VIDEO PREPARED!");

        // =====================================================
        // MOSTRA O VIDEO
        // =====================================================

        victoryVideoImage.SetActive(true);

        victoryVideoPlayer.Play();

        Debug.Log("VIDEO PLAY COMMAND SENT.");

        // Espera o VideoPlayer realmente começar
        while (!victoryVideoPlayer.isPlaying)
        {
            yield return null;
        }

        Debug.Log("VIDEO STARTED.");

        // =====================================================
        // FINAL VICTORY AUDIO
        // COMEÇA QUANDO O VIDEO COMEÇA
        // =====================================================

        if (winner != FighterSide.None &&
            characterEngine != null)
        {
            characterEngine.PlayActionAudio(
                winner,
                CharacterActionType.FinalVictory
            );

            Debug.Log(
                $"FINAL VICTORY AUDIO STARTED → {winner}"
            );
        }

        // =====================================================
        // FADE-IN DO VIDEO
        // =====================================================

        yield return StartCoroutine(
            FadeVideoIn(0.5f)
        );

        Debug.Log("VIDEO FADE IN FINISHED.");

        // =====================================================
        // DEIXA OS PRIMEIROS 2 SEGUNDOS PASSAREM
        // =====================================================

        yield return new WaitForSeconds(2f);

        // =====================================================
        // PROTEGE A ARENA
        // =====================================================

        if (battleTransitionCover != null)
        {
            battleTransitionCover.SetActive(true);

            Debug.Log(
                "BATTLE TRANSITION COVER → ON → " +
                "2 SECONDS AFTER VICTORY VIDEO START"
            );
        }

        // =====================================================
        // ESPERA O VIDEO TERMINAR
        // =====================================================

        while (victoryVideoPlayer.isPlaying)
        {
            yield return null;
        }

        // =====================================================
        // VIDEO TERMINOU
        // CONGELA NO ÚLTIMO FRAME
        // =====================================================

        Debug.Log("VIDEO PLAYBACK FINISHED.");

        // IMPORTANTE:
        // NÃO usamos Stop() aqui.
        // Pause mantém o último frame.
        victoryVideoPlayer.Pause();

        Debug.Log(
            "VICTORY VIDEO → LAST FRAME FROZEN"
        );

        // =====================================================
        // MOSTRA RANKING
        // =====================================================

        if (rankingEngine != null && rankingEngine.HasSupporters())
        {
            if (winner == FighterSide.Left ||
                winner == FighterSide.Right)
            {
                string winnerName =
                    characterEngine.GetCharacterName(winner);

                rankingEngine.SetWinner(winnerName);

                Debug.Log(
                    $"RANKING → CHARACTER WINNER → {winnerName}"
                );
            }
            else
            {
                // Empate
                rankingEngine.SetWinner("");
            }

            rankingEngine.ShowRanking();

            Debug.Log(
                "RANKING → SHOWN OVER FROZEN VICTORY VIDEO"
            );

            // =====================================================
            // RANKING FICA 10 SEGUNDOS
            // =====================================================

            yield return new WaitForSeconds(10f);

            // =====================================================
            // ESCONDE RANKING
            // =====================================================

            if (rankingEngine != null)
            {
                rankingEngine.HideRanking();

                Debug.Log(
                    "RANKING → HIDDEN"
                );
            }
        }
        // =====================================================
        // FINALIZA VIDEO
        // =====================================================

        victoryVideoPlayer.Stop();

        victoryVideoImage.SetActive(false);

        Debug.Log(
            "VICTORY VIDEO HIDDEN."
        );
    }

    private IEnumerator FadeVideoIn(float duration)
    {
        CanvasGroup canvasGroup = victoryVideoImage.GetComponent<CanvasGroup>();

        if (canvasGroup == null)
            yield break;

        canvasGroup.alpha = 0f;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Clamp01(elapsed / duration);
            yield return null;
        }

        canvasGroup.alpha = 1f;
    }

    public void ProcessEvent(BattleEvent battleEvent)
    {
        if (battleState == BattleState.Waiting)
        {
            StartCompetition();
        }

        if (battleState != BattleState.Fighting)
            return;

        if (arenaController.BattleFinished)
            return;

        float power = battleEvent.Value * powerPerTap;
        float movementPower = CalculateMovementPower(power);

        switch (battleEvent.Side)
        {
            case FighterSide.Left:
                bluePower += power;
                blueMovementPower += movementPower;
                blueFighter.AddPower(power);
                break;

            case FighterSide.Right:
                redPower += power;
                redMovementPower += movementPower;
                redFighter.AddPower(power);
                break;
        }


        UpdateScoreUI();
        UpdateArena();
    }

    private void UpdateArena()
    {
        arenaController.UpdateArena(
       blueMovementPower,
       redMovementPower);
    }

    private void CheckVictory()
    {
        if (roundResetting)
            return;

        if (!arenaController.BattleFinished)
            return;

        if (ultimateVideoPlaying)
            return;

        if (battleState == BattleState.Victory)
            return;

        battleState = BattleState.Victory;

        EndBattle(arenaController.ArenaWinner);
    }

    private void EndBattle(FighterSide winner)
    {
        FinishRound(winner);
    }

    private void UpdateScoreUI()
    {
        // SCORE DA BATALHA
        // Golpes + presentes

        if (leftScoreText != null)
            leftScoreText.text = Mathf.RoundToInt(bluePower).ToString();

        if (rightScoreText != null)
            rightScoreText.text = Mathf.RoundToInt(redPower).ToString();

        UpdateScoreIcons();
    }

    private void FinishRound(FighterSide winner)
    {
        Debug.Log($"ROUND WINNER: {winner}");

        if (winner == FighterSide.Left)
        {
            bluePower += 10000f;
            blueWins++;
        }
        else if (winner == FighterSide.Right)
        {
            redPower += 10000f;
            redWins++;
        }

        UpdateScoreUI();

        StartCoroutine(
            RoundVictorySequence(winner)
        );
    }

    private IEnumerator RoundVictorySequence(
     FighterSide winner)
    {
        if (idleInteractionEngine != null)
            idleInteractionEngine.SetGameplayBusy(true);

        Debug.Log(
            $"ROUND VICTORY → {winner}"
        );

        // =====================================================
        // LOCK EVERYTHING
        // =====================================================

        roundResetting = true;
        BattleInputLocked = true;

        if (likeBattleEngine != null)
            likeBattleEngine.SetInputLocked(true);

        if (audioEngine != null)
            audioEngine.StopSFX();

        ClearPendingBattleActions();

        if (giftFloatingManager != null)
            giftFloatingManager.ResetBattle();

        battleState = BattleState.Victory;

        // =====================================================
        // CHARACTER VICTORY / DEFEATED
        // =====================================================

        if (winner == FighterSide.None)
        {
            // EMPATE
            arenaController.SetVictory(
                FighterSide.Left
            );

            arenaController.SetVictory(
                FighterSide.Right
            );
        }
        else
        {
            // VENCEDOR
            arenaController.SetVictory(
                winner
            );

            // PERDEDOR
            FighterSide loser =
                winner == FighterSide.Left
                    ? FighterSide.Right
                    : FighterSide.Left;

            Animator loserAnimator =
                characterEngine.GetAnimator(
                    loser
                );

            if (loserAnimator != null)
            {
                loserAnimator.SetBool(
                    "isDefeated",
                    true
                );
            }
        }

        // =====================================================
        // DELAY BEFORE FIREWORKS
        // =====================================================

        yield return new WaitForSeconds(
            fireworksDelay
        );

        // =====================================================
        // FIREWORKS
        // =====================================================

        if (victoryFireworks != null)
            victoryFireworks.SetActive(true);

        // =====================================================
        // VICTORY AUDIO
        // =====================================================

        Coroutine victoryAudioCoroutine = null;

        if (characterEngine != null)
        {
            FighterSide audioSide =
                winner == FighterSide.None
                    ? FighterSide.Left
                    : winner;

            victoryAudioCoroutine =
                StartCoroutine(
                    characterEngine.PlayActionAudioAndWait(
                        audioSide,
                        CharacterActionType.Victory
                    )
                );
        }

        // =====================================================
        // WAIT FOR FIREWORKS
        // =====================================================

        float fireworksDuration =
            Mathf.Max(
                0f,
                victoryDuration -
                fireworksDelay
            );

        yield return new WaitForSeconds(
            fireworksDuration
        );

        // =====================================================
        // WAIT FOR VICTORY AUDIO
        // =====================================================

        if (victoryAudioCoroutine != null)
            yield return victoryAudioCoroutine;

        // =====================================================
        // VICTORY VIDEO
        //
        // PlayVictoryVideo() agora também controla:
        //
        // VIDEO
        // ↓
        // ÚLTIMO FRAME CONGELADO
        // ↓
        // RANKING 10s
        // ↓
        // RANKING HIDDEN
        // ↓
        // VIDEO HIDDEN
        // =====================================================

        Debug.Log(
            $"STARTING VICTORY VIDEO → {winner}"
        );

        yield return StartCoroutine(
            PlayVictoryVideo(winner)
        );

        Debug.Log(
            "VICTORY VIDEO + RANKING FINISHED."
        );

        // =====================================================
        // PROTEGE A TRANSIÇÃO
        // =====================================================

        ShowBattleTransitionCover();

        // =====================================================
        // RESET ROUND
        // COVER REMAINS ACTIVE
        // =====================================================

        ResetBattle();

        yield return null;

        roundResetting = false;

        // =====================================================
        // START NEXT BATTLE
        // COVER STAYS ACTIVE DURING PRE-BATTLE
        // =====================================================

        StartCompetition();

        if (idleInteractionEngine != null)
            idleInteractionEngine.SetGameplayBusy(false);

        Debug.Log(
            "NEXT BATTLE STARTED."
        );
    }

    private void UpdateScoreIcons()
    {
        if (characterEngine == null)
            return;

        // ==========================================
        // EMPATE → OS DOIS FELIZES
        // ==========================================

        if (Mathf.Approximately(bluePower, redPower))
        {
            if (blueScoreIcon != null)
            {
                Sprite icon =
                    characterEngine.GetWinningIcon(
                        FighterSide.Left
                    );

                if (icon != null)
                    blueScoreIcon.sprite = icon;
            }

            if (redScoreIcon != null)
            {
                Sprite icon =
                    characterEngine.GetWinningIcon(
                        FighterSide.Right
                    );

                if (icon != null)
                    redScoreIcon.sprite = icon;
            }

            return;
        }

        // ==========================================
        // ESQUERDA ESTÁ GANHANDO
        // ==========================================

        if (blueScoreIcon != null)
        {
            Sprite icon;

            if (bluePower > redPower)
            {
                icon =
                    characterEngine.GetWinningIcon(
                        FighterSide.Left
                    );
            }
            else
            {
                icon =
                    characterEngine.GetLosingIcon(
                        FighterSide.Left
                    );
            }

            if (icon != null)
                blueScoreIcon.sprite = icon;
        }

        // ==========================================
        // DIREITA ESTÁ GANHANDO
        // ==========================================

        if (redScoreIcon != null)
        {
            Sprite icon;

            if (redPower > bluePower)
            {
                icon =
                    characterEngine.GetWinningIcon(
                        FighterSide.Right
                    );
            }
            else
            {
                icon =
                    characterEngine.GetLosingIcon(
                        FighterSide.Right
                    );
            }

            if (icon != null)
                redScoreIcon.sprite = icon;
        }
    }

    private IEnumerator PlayGiftAnimation(
    FighterSide side,
    GiftAction action)
    {
        Animator animator = characterEngine.GetAnimator(side);

        if (animator == null)
        {
            Debug.LogError(
                $"Animator not assigned for team: {side}"
            );

            yield break;
        }

        switch (action)
        {
            case GiftAction.StrongAttack:

                characterEngine.PlayStrongAttack(side);

                characterEngine.PlayActionAudio(
                    side,
                    CharacterActionType.StrongAttack
                );

                yield return new WaitForSeconds(attackDuration);

                yield break;


            case GiftAction.Fatality:

                characterEngine.PlayStrongAttack(side);

                characterEngine.PlayActionAudio(
                    side,
                    CharacterActionType.StrongAttack
                );

                yield return new WaitForSeconds(attackDuration);

                yield break;

            case GiftAction.Ultimate:

                // Som do movimento do personagem
                if (characterEngine != null)
                {
                    characterEngine.PlayActionAudio(
                        side,
                        CharacterActionType.UltimateMovement
                    );
                }

                characterEngine.PlayStrongAttack(side);

                yield return new WaitForSeconds(attackDuration);

                yield break;


            default:
                yield break;
        }


    }
    private void UpdatePlayerNames()
    {
        if (characterEngine == null)
            return;

        string leftName =
            characterEngine.GetCharacterName(FighterSide.Left);

        string rightName =
            characterEngine.GetCharacterName(FighterSide.Right);

        if (leftPlayerNameText != null)
            leftPlayerNameText.text = leftName;

        if (rightPlayerNameText != null)
            rightPlayerNameText.text = rightName;
    }

    private void UpdatePreBattleTime()
    {
        if (characterEngine == null)
            return;

        string leftTime = "Time " +
            characterEngine.GetCharacterCommand(FighterSide.Left).ToUpper();

        string rightTime = "Time " +
            characterEngine.GetCharacterCommand(FighterSide.Right).ToUpper();

        if (leftTimePreBattleText != null)
            leftTimePreBattleText.text = leftTime;

        if (rightTimePreBattleText != null)
            rightTimePreBattleText.text = rightTime;
    }

    public void ResetBattle()
    {
        preBattleSequenceStarted = false;
        preBattleSequenceCompleted = false;
        ultimateVideoPlaying = false;
        ultimateTriggered = false;

        if (rankingEngine != null)
        {
            rankingEngine.ResetBattle();
        }

        if (battleSoundEngine != null)
        {
            battleSoundEngine.ResetBattleSounds();
        }

        Debug.Log(
            $"RESET BATTLE | " +
            $"CLEARING QUEUES → " +
            $"BLUE: {blueQueue.Count} | " +
            $"RED: {redQueue.Count} | " +
            $"ULTIMATE: {ultimateQueue.Count}"
        );

        // =====================================================
        // RESET LIKE BATTLE
        // =====================================================

        if (likeBattleEngine != null)
        {
            likeBattleEngine.ResetBattleState();
        }

        // =====================================================
        // RESET TEAM SELECTION VISUALS
        // =====================================================

        if (teamSelectionFloatingEngine != null)
        {
            teamSelectionFloatingEngine.ResetBattle();
        }

        // =====================================================
        // RESET GIFT VISUALS
        // =====================================================

        if (giftFloatingManager != null)
        {
            giftFloatingManager.ResetBattle();
        }

        // =====================================================
        // CLEAR BATTLE QUEUES
        // =====================================================

        blueQueue.Clear();
        redQueue.Clear();
        ultimateQueue.Clear();

        processingBlueQueue = false;
        processingRedQueue = false;
        processingUltimate = false;

        if (victoryFireworks != null)
            victoryFireworks.SetActive(false);

        if (victoryVideoPlayer != null)
            victoryVideoPlayer.Stop();

        if (victoryVideoImage != null)
            victoryVideoImage.SetActive(false);

        // Reset apenas do ROUND
        bluePower = 0;
        redPower = 0;

        blueMovementPower = 0f;
        redMovementPower = 0f;

        UpdateScoreUI();

        blueFighter.ResetFighter();
        redFighter.ResetFighter();
        arenaController.ResetArena();

        if (characterEngine != null)
        {
            characterEngine.NextCharacters();

            UpdatePlayerNames();

            UpdateCharacterCommands();

            UpdatePreBattleTime();

            // Atualiza os ícones para os novos personagens
            UpdateScoreIcons();
        }

        if (arenaEngine != null)
            arenaEngine.NextArena();

        FatalityController leftFatality =
            characterEngine.GetFatalityController(
                FighterSide.Left
            );

        FatalityController rightFatality =
            characterEngine.GetFatalityController(
                FighterSide.Right
            );

        if (leftFatality != null)
        {
            leftFatality.ResetFatality();
        }

        if (rightFatality != null)
        {
            rightFatality.ResetFatality();
        }

        // Prepara o próximo round
        // A competição continua ativa até o timer acabar.
        battleState = BattleState.Waiting;

        Debug.Log(
            $"ROUND RESET - QUEUES PRESERVED | " +
            $"BLUE: {blueQueue.Count} | " +
            $"RED: {redQueue.Count}"
        );
    }

    private IEnumerator PlayUltimateVideo(FighterSide side)
    {
        Debug.Log("===== PLAY ULTIMATE VIDEO START =====");
        Debug.Log($"ULTIMATE TEAM: {side}");

        if (ultimateVideoPlayer == null)
        {
            Debug.LogError("ULTIMATE VIDEO PLAYER = NULL");
            yield break;
        }

        if (ultimateVideoImage == null)
        {
            Debug.LogError("ULTIMATE VIDEO IMAGE = NULL");
            yield break;
        }

        if (characterEngine == null)
        {
            Debug.LogError("CHARACTER ENGINE = NULL");
            yield break;
        }

        VideoClip video =
            characterEngine.GetUltimateVideo(side);

        if (video == null)
        {
            Debug.LogError(
                $"ULTIMATE VIDEO CLIP IS NULL FOR {side} " +
                $"CHARACTER={characterEngine.GetCharacterName(side)}"
            );

            yield break;
        }

        Debug.Log(
            $"ULTIMATE VIDEO SELECTED: {video.name} | " +
            $"CHARACTER: {characterEngine.GetCharacterName(side)}"
        );

        CanvasGroup canvasGroup =
            ultimateVideoImage.GetComponent<CanvasGroup>();

        if (canvasGroup == null)
        {
            canvasGroup =
                ultimateVideoImage.gameObject.AddComponent<CanvasGroup>();
        }

        canvasGroup.alpha = 0f;

        ultimateVideoImage.gameObject.SetActive(true);

        ultimateVideoPlayer.Stop();
        ultimateVideoPlayer.clip = null;
        ultimateVideoPlayer.isLooping = false;
        ultimateVideoPlayer.playOnAwake = false;

        ultimateVideoPlayer.clip = video;

        ultimateVideoPlayer.Prepare();

        while (!ultimateVideoPlayer.isPrepared)
            yield return null;

        Debug.Log("ULTIMATE VIDEO PREPARED!");

        ultimateVideoPlayer.Play();

        while (!ultimateVideoPlayer.isPlaying)
            yield return null;

        if (characterEngine != null)
        {
            characterEngine.PlayActionAudio(
                side,
                CharacterActionType.UltimateVideo
            );
        }

        Debug.Log("ULTIMATE VIDEO IS PLAYING.");

        float firstFrameTimeout = 2f;
        float firstFrameElapsed = 0f;

        while (firstFrameElapsed < firstFrameTimeout)
        {
            if (ultimateVideoPlayer.frame > 0)
                break;

            firstFrameElapsed += Time.deltaTime;
            yield return null;
        }

        yield return StartCoroutine(
            FadeUltimateVideoIn(0.5f)
        );

        while (ultimateVideoPlayer.isPlaying)
            yield return null;

        Debug.Log("ULTIMATE VIDEO FINISHED.");

        canvasGroup.alpha = 1f;

        ultimateVideoPlayer.Pause();

        ultimateVideoImage.gameObject.SetActive(false);
    }
    private IEnumerator FadeUltimateVideoIn(float duration)
    {
        CanvasGroup canvasGroup =
            ultimateVideoImage.GetComponent<CanvasGroup>();

        if (canvasGroup == null)
            yield break;

        canvasGroup.alpha = 0f;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            canvasGroup.alpha =
                Mathf.Clamp01(elapsed / duration);

            yield return null;
        }

        canvasGroup.alpha = 1f;
    }
    private void ClearPendingBattleActions()
    {
        blueQueue.Clear();
        redQueue.Clear();
        ultimateQueue.Clear();

        Debug.Log(
            "VICTORY → PENDING BATTLE ACTIONS CLEARED"
        );
    }
}
