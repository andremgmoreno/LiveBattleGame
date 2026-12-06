using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class RankingEngine : MonoBehaviour
{
    [System.Serializable]
    private class RankingEntry
    {
        public string username;
        public int points;

        public RankingEntry(string username)
        {
            this.username = username;
            points = 0;
        }
    }

    [Header("Ranking Audio")]
    [SerializeField] private AudioSource rankingAudioSource;

    [SerializeField] private AudioClip rankingSound;

    [SerializeField]
    private List<AudioClip> rankingVoices =
        new List<AudioClip>();

    // =========================================================
    // RANKING UI
    // =========================================================
    [Header("Idle")]
    [SerializeField] private IdleInteractionEngine idleInteractionEngine;

    [Header("Ranking UI")]
    [SerializeField] private GameObject rankingPanel;

    [SerializeField] private TMP_Text firstName;
    [SerializeField] private TMP_Text firstPoints;

    [SerializeField] private TMP_Text secondName;
    [SerializeField] private TMP_Text secondPoints;

    [SerializeField] private TMP_Text thirdName;
    [SerializeField] private TMP_Text thirdPoints;

    [SerializeField] private TMP_Text fourthName;
    [SerializeField] private TMP_Text fourthPoints;

    [SerializeField] private TMP_Text fifthName;
    [SerializeField] private TMP_Text fifthPoints;
    [SerializeField] private TMP_Text teamWinner;

    [Header("Battle Header")]
    [SerializeField] private GameObject battleHeader;


    // =========================================================
    // RANKING ANIMATION
    // =========================================================

    [Header("Ranking Animation")]

    [SerializeField]
    private float entryStartScale = 0.75f;

    [SerializeField]
    private float entryOvershootScale = 1.05f;

    [SerializeField]
    private float entryDuration = 0.35f;

    [SerializeField]
    [Range(0.8f, 1f)]
    private float pulseMinScale = 0.96f;

    [SerializeField]
    private float pulseSpeed = 2f;


    // =========================================================
    // SETTINGS
    // =========================================================

    [Header("Settings")]
    [SerializeField] private int maxPlayers = 5;


    // =========================================================
    // DATA
    // =========================================================

    private Dictionary<string, RankingEntry> players =
        new Dictionary<string, RankingEntry>();


    // =========================================================
    // COROUTINES
    // =========================================================

    private Coroutine rankingAnimationCoroutine;


    // =========================================================
    // SCALE
    // =========================================================

    private Vector3 originalPanelScale;


    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        if (rankingPanel != null)
        {
            originalPanelScale =
                rankingPanel.transform.localScale;
        }

        HideRanking();
        ResetBattle();
    }

    public void SetWinner(string winnerName)
    {
        if (teamWinner == null)
            return;

        if (string.IsNullOrWhiteSpace(winnerName))
        {
            teamWinner.text = "EMPATOU";
            return;
        }

        teamWinner.text = "TIME " + winnerName;

        Debug.Log(
            $"RANKING → WINNER → {winnerName}"
        );
    }

    // =========================================================
    // ADD POINTS
    // =========================================================

    public void AddPoints(string username, int points)
    {
        if (string.IsNullOrWhiteSpace(username))
            return;

        if (points <= 0)
            return;

        if (!players.TryGetValue(
                username,
                out RankingEntry entry))
        {
            entry = new RankingEntry(username);
            players.Add(username, entry);
        }

        entry.points += points;

        Debug.Log(
            $"RANKING → @{username} +{points} = {entry.points}"
        );
    }


    // =========================================================
    // SHOW
    // =========================================================

    public void ShowRanking()
    {
        UpdateRankingUI();

        // =====================================================
        // AVISA O IDLE
        // =====================================================

        if (idleInteractionEngine != null)
            idleInteractionEngine.NotifyActivity();

        // =====================================================
        // ESCONDE O CABEÇALHO DA BATALHA
        // =====================================================

        if (battleHeader != null)
            battleHeader.SetActive(false);

        // =====================================================
        // MOSTRA O RANKING
        // =====================================================

        if (rankingPanel != null)
        {
            rankingPanel.SetActive(true);

            rankingPanel.transform.localScale =
                originalPanelScale;
        }

        // =====================================================
        // AUDIO DO RANKING
        // =====================================================

        if (rankingAudioSource != null)
        {
            // Som principal começa imediatamente
            if (rankingSound != null)
            {
                rankingAudioSource.PlayOneShot(
                    rankingSound
                );
            }

            // Voz começa 2 segundos depois
            StartCoroutine(
                PlayRankingVoiceDelayed()
            );

            Debug.Log(
                "RANKING → AUDIO STARTED"
            );
        }

        // =====================================================
        // PARA ANIMAÇÃO ANTERIOR
        // =====================================================

        if (rankingAnimationCoroutine != null)
        {
            StopCoroutine(
                rankingAnimationCoroutine
            );
        }

        // =====================================================
        // INICIA ENTRADA + PULSE
        // =====================================================

        rankingAnimationCoroutine =
            StartCoroutine(
                RankingAnimation()
            );

        Debug.Log("RANKING → SHOW");
    }

    // =========================================================
    // HIDE
    // =========================================================

    public void HideRanking()
    {
        if (rankingAnimationCoroutine != null)
        {
            StopCoroutine(
                rankingAnimationCoroutine
            );

            rankingAnimationCoroutine = null;
        }

        // =====================================================
        // VOLTA AO TAMANHO ORIGINAL
        // =====================================================

        if (rankingPanel != null)
        {
            rankingPanel.transform.localScale =
                originalPanelScale;

            rankingPanel.SetActive(false);
        }

        // =====================================================
        // MOSTRA NOVAMENTE O CABEÇALHO
        // =====================================================

        if (battleHeader != null)
            battleHeader.SetActive(true);

        // =====================================================
        // LIBERA O IDLE
        // =====================================================

        if (idleInteractionEngine != null)
            idleInteractionEngine.NotifyActivity();

        Debug.Log("RANKING → HIDE");
    }

    private IEnumerator PlayRankingVoiceDelayed()
    {
        yield return new WaitForSeconds(2f);

        if (rankingAudioSource == null)
            yield break;

        if (rankingVoices == null ||
            rankingVoices.Count == 0)
            yield break;

        List<AudioClip> validVoices =
            rankingVoices
                .Where(x => x != null)
                .ToList();

        if (validVoices.Count == 0)
            yield break;

        AudioClip randomVoice =
            validVoices[
                UnityEngine.Random.Range(
                    0,
                    validVoices.Count
                )
            ];

        rankingAudioSource.PlayOneShot(
            randomVoice
        );

        Debug.Log(
            $"RANKING → VOICE → {randomVoice.name}"
        );
    }
    // =========================================================
    // RANKING ANIMATION
    // =========================================================

    private IEnumerator RankingAnimation()
    {
        if (rankingPanel == null)
            yield break;


        // =====================================================
        // ENTRY
        // =====================================================

        rankingPanel.transform.localScale =
            originalPanelScale * entryStartScale;


        float time = 0f;

        while (time < entryDuration)
        {
            time += Time.deltaTime;

            float t =
                Mathf.Clamp01(
                    time / entryDuration
                );


            // Ease Out
            float eased =
                1f - Mathf.Pow(
                    1f - t,
                    3f
                );


            float scale;


            // -------------------------------------------------
            // Primeira metade:
            // 0.75 → 1.05
            // -------------------------------------------------

            if (t < 0.65f)
            {
                float phase =
                    Mathf.InverseLerp(
                        0f,
                        0.65f,
                        t
                    );

                scale =
                    Mathf.Lerp(
                        entryStartScale,
                        entryOvershootScale,
                        phase
                    );
            }

            // -------------------------------------------------
            // Segunda metade:
            // 1.05 → 1.0
            // -------------------------------------------------

            else
            {
                float phase =
                    Mathf.InverseLerp(
                        0.65f,
                        1f,
                        t
                    );

                scale =
                    Mathf.Lerp(
                        entryOvershootScale,
                        1f,
                        phase
                    );
            }


            rankingPanel.transform.localScale =
                originalPanelScale * scale;


            yield return null;
        }


        // Garante tamanho original

        rankingPanel.transform.localScale =
            originalPanelScale;


        // =====================================================
        // PULSE
        // =====================================================

        while (rankingPanel.activeSelf)
        {
            // -------------------------------------------------
            // Diminui
            // -------------------------------------------------

            time = 0f;

            while (time < 1f / pulseSpeed)
            {
                if (!rankingPanel.activeSelf)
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


                rankingPanel.transform.localScale =
                    originalPanelScale * scale;


                yield return null;
            }


            // -------------------------------------------------
            // Volta
            // -------------------------------------------------

            time = 0f;

            while (time < 1f / pulseSpeed)
            {
                if (!rankingPanel.activeSelf)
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


                rankingPanel.transform.localScale =
                    originalPanelScale * scale;


                yield return null;
            }
        }


        // =====================================================
        // RESET SCALE
        // =====================================================

        rankingPanel.transform.localScale =
            originalPanelScale;

        rankingAnimationCoroutine = null;
    }


    // =========================================================
    // UPDATE UI
    // =========================================================

    private void UpdateRankingUI()
    {
        List<RankingEntry> sortedPlayers =
            players.Values
                .OrderByDescending(
                    x => x.points
                )
                .Take(maxPlayers)
                .ToList();


        // =====================================================
        // CLEAR ALL POSITIONS
        // =====================================================

        ClearPosition(
            firstName,
            firstPoints
        );

        ClearPosition(
            secondName,
            secondPoints
        );

        ClearPosition(
            thirdName,
            thirdPoints
        );

        ClearPosition(
            fourthName,
            fourthPoints
        );

        ClearPosition(
            fifthName,
            fifthPoints
        );


        // =====================================================
        // APPLY RANKING
        // =====================================================

        if (sortedPlayers.Count > 0)
        {
            SetPosition(
                firstName,
                firstPoints,
                sortedPlayers[0]
            );
        }

        if (sortedPlayers.Count > 1)
        {
            SetPosition(
                secondName,
                secondPoints,
                sortedPlayers[1]
            );
        }

        if (sortedPlayers.Count > 2)
        {
            SetPosition(
                thirdName,
                thirdPoints,
                sortedPlayers[2]
            );
        }

        if (sortedPlayers.Count > 3)
        {
            SetPosition(
                fourthName,
                fourthPoints,
                sortedPlayers[3]
            );
        }

        if (sortedPlayers.Count > 4)
        {
            SetPosition(
                fifthName,
                fifthPoints,
                sortedPlayers[4]
            );
        }
    }


    // =========================================================
    // SET POSITION
    // =========================================================

    private void SetPosition(
        TMP_Text nameText,
        TMP_Text pointsText,
        RankingEntry player)
    {
        if (nameText != null)
            nameText.text = player.username;

        if (pointsText != null)
            pointsText.text =
                player.points.ToString();
    }


    // =========================================================
    // CLEAR POSITION
    // =========================================================

    private void ClearPosition(
        TMP_Text nameText,
        TMP_Text pointsText)
    {
        if (nameText != null)
            nameText.text = "";

        if (pointsText != null)
            pointsText.text = "";
    }


    // =========================================================
    // RESET BATTLE
    // =========================================================

    public void ResetBattle()
    {
        players.Clear();

        HideRanking();

        ClearPosition(
            firstName,
            firstPoints
        );

        ClearPosition(
            secondName,
            secondPoints
        );

        ClearPosition(
            thirdName,
            thirdPoints
        );

        ClearPosition(
            fourthName,
            fourthPoints
        );

        ClearPosition(
            fifthName,
            fifthPoints
        );

        if (teamWinner != null)
            teamWinner.text = "";

        Debug.Log("RANKING → RESET");
    }

    public bool HasSupporters()
    {
        return players != null &&
               players.Count > 0;
    }
}