using System.Collections.Generic;
using UnityEngine;

public class BattleSoundEngine : MonoBehaviour
{
    private AudioClip lastLeftDangerSound;
    private AudioClip lastLeftBattleSound;
    private AudioClip lastRightBattleSound;
    private AudioClip lastRightDangerSound;
    private AudioClip lastVictorySound;

    private enum BattleZone
    {
        None,
        LeftBattle,
        LeftDanger,
        RightBattle,
        RightDanger,
        Victory

    }

    private List<AudioClip> leftDangerPool = new List<AudioClip>();
    private List<AudioClip> leftBattlePool = new List<AudioClip>();
    private List<AudioClip> rightBattlePool = new List<AudioClip>();
    private List<AudioClip> rightDangerPool = new List<AudioClip>();
    private List<AudioClip> victoryPool = new List<AudioClip>();

    private BattleZone currentZone = BattleZone.None;
    private BattleZone previousZone = BattleZone.None;
    // =========================================================
    // AUDIO SOURCE
    // =========================================================

    [Header("Audio Source")]
    [SerializeField] private AudioSource audioSource;

    [SerializeField] private ArenaController arenaController;
    // =========================================================
    // SOUND LISTS
    // =========================================================

    [Header("Left Danger Zone")]
    [SerializeField]
    private List<AudioClip> leftDangerSounds =
        new List<AudioClip>();


    [Header("Left Battle Zone")]
    [SerializeField]
    private List<AudioClip> leftBattleSounds =
        new List<AudioClip>();


    [Header("Right Battle Zone")]
    [SerializeField]
    private List<AudioClip> rightBattleSounds =
        new List<AudioClip>();


    [Header("Right Danger Zone")]
    [SerializeField]
    private List<AudioClip> rightDangerSounds =
        new List<AudioClip>();


    [Header("Victory")]
    [SerializeField]
    private List<AudioClip> victorySounds =
        new List<AudioClip>();


    // =========================================================
    // SETTINGS
    // =========================================================

    [Header("Sound Settings")]
    [SerializeField]
    [Range(0f, 1f)]
    private float volume = 1f;


    // =========================================================
    // STATE
    // =========================================================

    private bool soundPlaying;

    private float lastPosition;
    private bool positionInitialized;
    private bool battleStarted = false;
    private bool victoryPlayed;
    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        if (audioSource != null)
        {
            audioSource.playOnAwake = false;
            audioSource.loop = false;
            audioSource.volume = volume;
        }

        ResetSoundPools();
    }

    private void ResetSoundPools()
    {
        leftDangerPool.Clear();
        leftBattlePool.Clear();
        rightBattlePool.Clear();
        rightDangerPool.Clear();
        victoryPool.Clear();

        RefillPool(
            leftDangerSounds,
            leftDangerPool
        );

        RefillPool(
            leftBattleSounds,
            leftBattlePool
        );

        RefillPool(
            rightBattleSounds,
            rightBattlePool
        );

        RefillPool(
            rightDangerSounds,
            rightDangerPool
        );

        RefillPool(
            victorySounds,
            victoryPool
        );
    }
    private void RefillPool(
    List<AudioClip> source,
    List<AudioClip> pool)
    {
        if (source == null)
            return;

        foreach (AudioClip clip in source)
        {
            if (clip != null)
                pool.Add(clip);
        }

        Shuffle(pool);
    }
    private void Shuffle(
    List<AudioClip> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int randomIndex =
                UnityEngine.Random.Range(0, i + 1);

            AudioClip temp =
                list[i];

            list[i] =
                list[randomIndex];

            list[randomIndex] =
                temp;
        }
    }
    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (!battleStarted)
            return;

        if (arenaController == null)
            return;

        float position =
            arenaController.BattlePosition;

        BattleZone newZone =
            GetZone(position);

        // Detecta mudança de zona
        if (newZone != currentZone)
        {
            previousZone = currentZone;
            currentZone = newZone;

            Debug.Log(
                $"BATTLE SOUND → ZONE: {currentZone}"
            );
        }

        // Primeira leitura
        if (!positionInitialized)
        {
            lastPosition = position;
            positionInitialized = true;
            return;
        }

        // Detecta movimento
        bool moved =
            !Mathf.Approximately(
                position,
                lastPosition
            );

        if (moved)
        {
            TryPlayZoneSound(currentZone);
        }

        lastPosition = position;
    }

    public void StartBattleSounds()
    {
        battleStarted = true;

        positionInitialized = false;
        currentZone = BattleZone.None;
        previousZone = BattleZone.None;

        victoryPlayed = false;

        Debug.Log("BATTLE SOUND → STARTED");
    }

    public void ResetBattleSounds()
    {
        battleStarted = false;

        positionInitialized = false;
        currentZone = BattleZone.None;
        previousZone = BattleZone.None;

        if (audioSource != null)
            audioSource.Stop();

        Debug.Log("BATTLE SOUND → RESET");
    }
    private void TryPlayZoneSound(BattleZone zone)
    {
        if (audioSource == null)
            return;

        // =====================================================
        // VICTORY
        // Para qualquer som que esteja tocando
        // e toca o som de vitória imediatamente.
        // =====================================================

        if (zone == BattleZone.Victory)
        {
            if (victoryPlayed)
                return;

            victoryPlayed = true;

            // Para o som atual da zona
            audioSource.Stop();

            AudioClip victoryClip =
                GetRandomSound(BattleZone.Victory);

            if (victoryClip == null)
                return;

            audioSource.PlayOneShot(
                victoryClip
            );

            Debug.Log(
                $"BATTLE SOUND → VICTORY → {victoryClip.name}"
            );

            return;
        }

        // =====================================================
        // OUTRAS ZONAS
        // Não permite sobreposição.
        // =====================================================

        if (audioSource.isPlaying)
            return;

        AudioClip clip =
            GetRandomSound(zone);

        if (clip == null)
            return;

        audioSource.PlayOneShot(
            clip
        );

        Debug.Log(
            $"BATTLE SOUND → {zone} → {clip.name}"
        );
    }

    private AudioClip GetRandomSound(BattleZone zone)
    {
        List<AudioClip> pool = GetPool(zone);

        if (pool == null || pool.Count == 0)
        {
            RefillPoolForZone(zone);
            pool = GetPool(zone);
        }

        if (pool == null || pool.Count == 0)
            return null;

        AudioClip lastPlayed = GetLastPlayedSound(zone);

        // -----------------------------------------------------
        // Se estamos começando um novo ciclo e há mais de 1 som,
        // não deixa repetir imediatamente o último.
        // -----------------------------------------------------

        if (pool.Count > 1 && pool.Contains(lastPlayed))
        {
            pool.Remove(lastPlayed);
        }

        AudioClip clip =
            pool[pool.Count - 1];

        pool.RemoveAt(
            pool.Count - 1
        );

        SetLastPlayedSound(
            zone,
            clip
        );

        return clip;
    }
    private AudioClip GetLastPlayedSound(BattleZone zone)
    {
        switch (zone)
        {
            case BattleZone.LeftDanger:
                return lastLeftDangerSound;

            case BattleZone.LeftBattle:
                return lastLeftBattleSound;

            case BattleZone.RightBattle:
                return lastRightBattleSound;

            case BattleZone.RightDanger:
                return lastRightDangerSound;

            case BattleZone.Victory:
                return lastVictorySound;
        }

        return null;
    }
    private void SetLastPlayedSound(
    BattleZone zone,
    AudioClip clip)
    {
        switch (zone)
        {
            case BattleZone.LeftDanger:
                lastLeftDangerSound = clip;
                break;

            case BattleZone.LeftBattle:
                lastLeftBattleSound = clip;
                break;

            case BattleZone.RightBattle:
                lastRightBattleSound = clip;
                break;

            case BattleZone.RightDanger:
                lastRightDangerSound = clip;
                break;

            case BattleZone.Victory:
                lastVictorySound = clip;
                break;
        }
    }
    private void RefillPoolForZone(
    BattleZone zone)
    {
        switch (zone)
        {
            case BattleZone.LeftBattle:
                RefillPool(
                    leftBattleSounds,
                    leftBattlePool
                );
                break;

            case BattleZone.LeftDanger:
                RefillPool(
                    leftDangerSounds,
                    leftDangerPool
                );
                break;

            case BattleZone.RightBattle:
                RefillPool(
                    rightBattleSounds,
                    rightBattlePool
                );
                break;

            case BattleZone.RightDanger:
                RefillPool(
                    rightDangerSounds,
                    rightDangerPool
                );
                break;

            case BattleZone.Victory:
                RefillPool(
                    victorySounds,
                    victoryPool
                );
                break;
        }
    }
    private List<AudioClip> GetPool(
    BattleZone zone)
    {
        switch (zone)
        {
            case BattleZone.LeftBattle:
                return leftBattlePool;

            case BattleZone.LeftDanger:
                return leftDangerPool;

            case BattleZone.RightBattle:
                return rightBattlePool;

            case BattleZone.RightDanger:
                return rightDangerPool;

            case BattleZone.Victory:
                return victoryPool;
        }

        return null;
    }
    private BattleZone GetZone(float position)
    {
        // =====================================================
        // VICTORY
        // =====================================================

        float victoryLimitRight = 3f - 0.20f;
        float victoryLimitLeft = -3f + 0.20f;

        if (position >= victoryLimitRight ||
            position <= victoryLimitLeft)
        {
            return BattleZone.Victory;
        }

        // =====================================================
        // LEFT SIDE
        // =====================================================

        if (position < 0f)
        {
            if (position <= -0.9f)
                return BattleZone.LeftDanger;

            return BattleZone.LeftBattle;
        }

        // =====================================================
        // RIGHT SIDE
        // =====================================================

        if (position > 0f)
        {
            if (position >= 0.9f)
                return BattleZone.RightDanger;

            return BattleZone.RightBattle;
        }

        // =====================================================
        // CENTER
        // =====================================================

        return BattleZone.LeftBattle;
    }
 
}