using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GiftFloatingManager : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private AudioEngine audioEngine;

    [Header("References")]
    [SerializeField] private GameObject floatingGiftPrefab;
    [SerializeField] private RectTransform spawnArea;

    [Header("Gift Icons")]
    [SerializeField] private Sprite lightIcon;
    [SerializeField] private Sprite attackIcon;
    [SerializeField] private Sprite heavyIcon;
    [SerializeField] private Sprite fatalityIcon;
    [SerializeField] private Sprite ultimateIcon;

    [Header("Visual Queue")]
    [SerializeField] private int maxActiveGifts = 20;

    [SerializeField] private int maxActiveGiftsPerTeam = 10;

    [SerializeField] private float spawnInterval = 0.3f;

    [SerializeField] private float horizontalPadding = 30f;


    // =========================================================
    // QUEUES
    // =========================================================

    private readonly Queue<GiftVisualData> blueQueue =
        new Queue<GiftVisualData>();

    private readonly Queue<GiftVisualData> redQueue =
        new Queue<GiftVisualData>();


    // =========================================================
    // POOL
    // =========================================================

    private readonly List<FloatingGift> giftPool =
        new List<FloatingGift>();


    // =========================================================
    // PROCESSING
    // =========================================================

    private bool processingBlueQueue;
    private bool processingRedQueue;

    // =========================================================
    // ACTIVE COUNTERS
    // =========================================================

    private int activeBlueGifts;
    private int activeRedGifts;


    // =========================================================
    // DATA
    // =========================================================

    private class GiftVisualData
    {
        public FighterSide team;
        public GiftAction action;
        public string username;

        public GiftVisualData(
            FighterSide team,
            GiftAction action,
            string username)
        {
            this.team = team;
            this.action = action;
            this.username = username;
        }
    }


    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        for (int i = 0; i < maxActiveGifts; i++)
        {
            GameObject instance =
                Instantiate(
                    floatingGiftPrefab,
                    spawnArea
                );

            instance.SetActive(false);

            FloatingGift floatingGift =
                instance.GetComponent<FloatingGift>();

            if (floatingGift != null)
            {
                giftPool.Add(floatingGift);
            }
            else
            {
                Debug.LogError(
                    "GiftFloatingManager → " +
                    "Floating Gift prefab is missing " +
                    "FloatingGift component."
                );

                Destroy(instance);
            }
        }
    }


    // =========================================================
    // GET FREE OBJECT
    // =========================================================

    private FloatingGift GetFreeGift()
    {
        for (int i = 0; i < giftPool.Count; i++)
        {
            if (!giftPool[i].gameObject.activeSelf)
            {
                return giftPool[i];
            }
        }

        return null;
    }


    // =========================================================
    // SHOW GIFT
    // =========================================================

    public void ShowGift(
        FighterSide team,
        GiftAction action,
        string username)
    {
        GiftVisualData data =
            new GiftVisualData(
                team,
                action,
                username
            );


        // =====================================================
        // PUT INTO TEAM QUEUE
        // =====================================================

        if (team == FighterSide.Left)
        {
            blueQueue.Enqueue(data);
            ProcessBlueQueue();
        }
        else
        {
            redQueue.Enqueue(data);
            ProcessRedQueue();
        }
    }
    private void ProcessBlueQueue()
    {
        if (processingBlueQueue)
            return;

        if (blueQueue.Count == 0)
            return;

        StartCoroutine(
            ProcessBlueQueueRoutine()
        );
    }

    private IEnumerator ProcessBlueQueueRoutine()
    {
        processingBlueQueue = true;

        while (
            blueQueue.Count > 0 &&
            activeBlueGifts < maxActiveGiftsPerTeam &&
            GetFreeGift() != null)
        {
            GiftVisualData gift =
                DequeueBestPriority(blueQueue);

            FloatingGift freeGift =
                GetFreeGift();

            if (freeGift == null)
                break;

            activeBlueGifts++;

            CreateFloatingGift(
                gift,
                freeGift
            );

            yield return new WaitForSeconds(
                spawnInterval
            );
        }

        processingBlueQueue = false;
    }

    private void ProcessRedQueue()
    {
        if (processingRedQueue)
            return;

        if (redQueue.Count == 0)
            return;

        StartCoroutine(
            ProcessRedQueueRoutine()
        );
    }

    private IEnumerator ProcessRedQueueRoutine()
    {
        processingRedQueue = true;

        while (
            redQueue.Count > 0 &&
            activeRedGifts < maxActiveGiftsPerTeam &&
            GetFreeGift() != null)
        {
            GiftVisualData gift =
                DequeueBestPriority(redQueue);

            FloatingGift freeGift =
                GetFreeGift();

            if (freeGift == null)
                break;

            activeRedGifts++;

            CreateFloatingGift(
                gift,
                freeGift
            );

            yield return new WaitForSeconds(
                spawnInterval
            );
        }

        processingRedQueue = false;
    }

    private GiftVisualData DequeueBestPriority(
    Queue<GiftVisualData> queue)
    {
        GiftVisualData best = null;
        int bestPriority = -1;

        foreach (GiftVisualData gift in queue)
        {
            int priority =
                GetVisualPriority(gift.action);

            if (priority > bestPriority)
            {
                best = gift;
                bestPriority = priority;
            }
        }

        if (best == null)
            return null;

        RemoveFromQueue(
            queue,
            best
        );

        return best;
    }
    private void RemoveFromQueue(
    Queue<GiftVisualData> queue,
    GiftVisualData selected)
    {
        Queue<GiftVisualData> remaining =
            new Queue<GiftVisualData>();

        bool removed = false;

        foreach (GiftVisualData gift in queue)
        {
            if (!removed && gift == selected)
            {
                removed = true;
                continue;
            }

            remaining.Enqueue(gift);
        }

        queue.Clear();

        foreach (GiftVisualData gift in remaining)
            queue.Enqueue(gift);
    }
    // =========================================================
    // CREATE VISUAL
    // =========================================================

    private void CreateFloatingGift(
        GiftVisualData gift,
        FloatingGift floatingGift)
    {
        if (floatingGiftPrefab == null)
        {
            Debug.LogError(
                "GiftFloatingManager → " +
                "Floating Gift Prefab is missing."
            );

            DecreaseActiveCount(gift.team);

            return;
        }

        if (spawnArea == null)
        {
            Debug.LogError(
                "GiftFloatingManager → " +
                "Spawn Area is missing."
            );

            DecreaseActiveCount(gift.team);

            return;
        }


        Sprite icon =
            GetIcon(gift.action);

        if (icon == null)
        {
            Debug.LogWarning(
                $"GiftFloatingManager → " +
                $"No icon configured for {gift.action}"
            );

            DecreaseActiveCount(gift.team);

            return;
        }


        GameObject instance =
            floatingGift.gameObject;

        instance.SetActive(true);

        if (audioEngine != null)
        {
            audioEngine.PlayGiftPop(gift.team);
        }

        RectTransform rect =
            instance.GetComponent<RectTransform>();

        if (rect == null)
        {
            Debug.LogError(
                "GiftFloatingManager → " +
                "FloatingGift has no RectTransform."
            );

            instance.SetActive(false);

            DecreaseActiveCount(gift.team);

            return;
        }


        // =====================================================
        // TEAM POSITION
        // =====================================================

        float centerX =
            spawnArea.rect.center.x;

        float randomX;


        if (gift.team == FighterSide.Left)
        {
            // TEAM L → LEFT

            randomX =
                UnityEngine.Random.Range(
                    spawnArea.rect.xMin +
                    horizontalPadding,

                    centerX -
                    horizontalPadding
                );
        }
        else
        {
            // TEAM B → RIGHT

            randomX =
                UnityEngine.Random.Range(
                    centerX +
                    horizontalPadding,

                    spawnArea.rect.xMax -
                    horizontalPadding
                );
        }


        float startY =
            spawnArea.rect.yMin -
            UnityEngine.Random.Range(
                20f,
                120f
            );


        Vector2 startPosition =
            new Vector2(
                randomX,
                startY
            );


        rect.anchoredPosition =
            startPosition;


        // =====================================================
        // INITIALIZE
        // =====================================================

        floatingGift.Initialize(
            icon,
            gift.username,
            startPosition,
            gift.team != FighterSide.Left,
            this,
            gift.action,
            gift.team
        );
    }


    // =========================================================
    // GET ICON
    // =========================================================

    private Sprite GetIcon(
        GiftAction action)
    {
        switch (action)
        {
            case GiftAction.StrongAttack:
                return attackIcon;

            case GiftAction.Fatality:
                return fatalityIcon;

            case GiftAction.Ultimate:
                return ultimateIcon;

            default:
                return null;
        }
    }


    // =========================================================
    // GIFT FINISHED
    // =========================================================

    public void OnFloatingGiftFinished(
        FighterSide team)
    {
        // =====================================================
        // PROCESS BOTH TEAMS
        // =====================================================

        DecreaseActiveCount(team);

        if (team == FighterSide.Left)
            ProcessBlueQueue();
        else
            ProcessRedQueue();
    }


    // =========================================================
    // DECREASE ACTIVE
    // =========================================================

    private void DecreaseActiveCount(
        FighterSide team)
    {
        if (team == FighterSide.Left)
        {
            activeBlueGifts--;

            if (activeBlueGifts < 0)
                activeBlueGifts = 0;
        }
        else
        {
            activeRedGifts--;

            if (activeRedGifts < 0)
                activeRedGifts = 0;
        }
    }

    private int GetVisualPriority(GiftAction action)
    {
        switch (action)
        {
            case GiftAction.Ultimate:
                return 5;

            case GiftAction.Fatality:
                return 4;

            case GiftAction.StrongAttack:
                return 3;

            default:
                return 0;
        }
    }
    public void ResetBattle()
    {
        // Para processamento visual em andamento
        StopAllCoroutines();

        // Limpa filas visuais
        blueQueue.Clear();
        redQueue.Clear();

        // Reseta estado de processamento
        processingBlueQueue = false;
        processingRedQueue = false;

        // Reseta contadores
        activeBlueGifts = 0;
        activeRedGifts = 0;

        // Desativa todos os objetos do pool
        foreach (FloatingGift gift in giftPool)
        {
            if (gift != null)
            {
                gift.gameObject.SetActive(false);
            }
        }

        Debug.Log(
            "GIFT FLOATING → BATTLE RESET"
        );
    }
}