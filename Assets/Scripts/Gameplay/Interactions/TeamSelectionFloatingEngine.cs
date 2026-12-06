using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TeamSelectionFloatingEngine : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private AudioEngine audioEngine;

    [Header("Character")]
    [SerializeField] private CharacterEngine characterEngine;

    [Header("Floating Item")]
    [SerializeField] private RectTransform floatingItemPrefab;
    [SerializeField] private RectTransform spawnArea;

    [SerializeField]
    private BattleController battleController;

    [Header("Animation")]
    [SerializeField] private float moveDuration = 1.2f;
    [SerializeField] private float travelDistance = 450f;
    [SerializeField] private float fadeStartDistance = 300f;

    [Header("Spawn")]
    [SerializeField] private float leftSpawnX = -260f;
    [SerializeField] private float rightSpawnX = 260f;

    [SerializeField] private float zigZagOffset = 45f;

    private readonly List<GameObject> activeSelectionItems =
    new List<GameObject>();

    // Guarda o último time que teve animação exibida para cada usuário.
    private readonly Dictionary<string, LikeBattleEngine.Team>
        lastAnimatedTeams =
            new Dictionary<string, LikeBattleEngine.Team>();

    private int leftSpawnIndex = 0;
    private int rightSpawnIndex = 0;
    // =========================================================
    // SHOW
    // =========================================================

    public void ShowTeamSelection(
        LikeBattleEngine.Team team,
        string username)
    {
        if (battleController != null &&
       battleController.BattleInputLocked)
        {
            Debug.Log(
                $"TEAM SELECTION IGNORED → " +
                $"BATTLE INPUT LOCKED → @{username} → {team}"
            );

            return;
        }

        // =====================================================
        // PREVENT DUPLICATE TEAM ANIMATIONS
        // =====================================================

        if (string.IsNullOrWhiteSpace(username))
            return;

        string userKey =
            username.Trim().ToLowerInvariant();

        if (lastAnimatedTeams.TryGetValue(
            userKey,
            out LikeBattleEngine.Team lastTeam))
        {
            // Mesmo usuário + mesmo time:
            // não mostra a animação novamente.
            if (lastTeam == team)
            {
                Debug.Log(
                    $"TEAM FLOATING → DUPLICATE IGNORED → " +
                    $"USER={username} → TEAM={team}"
                );

                return;
            }

            // Usuário mudou de time.
            // Remove o registro anterior.
            lastAnimatedTeams.Remove(userKey);
        }

        // Registra o novo time.
        lastAnimatedTeams[userKey] = team;

        // =====================================================
        // ORIGINAL CODE
        // =====================================================

        if (audioEngine != null)
        {
            audioEngine.PlayTeamSelection(team);
        }

        if (characterEngine != null)
        {
            FighterSide side =
                team == LikeBattleEngine.Team.TeamLeft
                    ? FighterSide.Left
                    : FighterSide.Right;

            characterEngine.PlayTeamSelectionVoice(side);
        }

        Sprite icon = null;

        if (characterEngine != null)
        {
            if (team == LikeBattleEngine.Team.TeamLeft)
            {
                icon =
                    characterEngine.GetWinningIcon(
                        FighterSide.Left
                    );
            }
            else if (team == LikeBattleEngine.Team.TeamRight)
            {
                icon =
                    characterEngine.GetWinningIcon(
                        FighterSide.Right
                    );
            }
        }

        if (icon == null)
        {
            Debug.LogWarning(
                $"TEAM FLOATING → No icon configured for {team}"
            );

            return;
        }

        if (floatingItemPrefab == null)
        {
            Debug.LogError(
                "TEAM FLOATING → Floating Item Prefab is not assigned."
            );

            return;
        }

        if (spawnArea == null)
        {
            Debug.LogError(
                "TEAM FLOATING → Spawn Area is not assigned."
            );

            return;
        }

        RectTransform item =
            Instantiate(
                floatingItemPrefab,
                spawnArea
            );

        activeSelectionItems.Add(item.gameObject);

        StartCoroutine(
            AnimateItem(
                item,
                icon,
                username,
                team
            )
        );
    }

    // =========================================================
    // ANIMATION
    // =========================================================

    private IEnumerator AnimateItem(
        RectTransform item,
        Sprite icon,
        string username,
        LikeBattleEngine.Team team)
    {
        if (item == null)
            yield break;

        Image iconImage =
            item.GetComponentInChildren<Image>();

        TMP_Text usernameText =
            item.GetComponentInChildren<TMP_Text>();

        CanvasGroup canvasGroup =
            item.GetComponent<CanvasGroup>();

        if (canvasGroup == null)
        {
            canvasGroup =
                item.gameObject.AddComponent<CanvasGroup>();
        }

        if (iconImage != null)
            iconImage.sprite = icon;

        if (usernameText != null)
            usernameText.text = username;

        RectTransform iconRect =
    iconImage != null
        ? iconImage.GetComponent<RectTransform>()
        : null;

        RectTransform usernameRect =
            usernameText != null
                ? usernameText.GetComponent<RectTransform>()
                : null;

        if (team == LikeBattleEngine.Team.TeamLeft)
        {
            // =====================================================
            // TEAM LEFT → ALINHADO À ESQUERDA
            // =====================================================

            item.pivot =
                new Vector2(0.5f, 0.5f);

            if (iconRect != null)
            {
                iconRect.anchorMin =
                    new Vector2(0f, 0.5f);

                iconRect.anchorMax =
                    new Vector2(0f, 0.5f);

                iconRect.pivot =
                    new Vector2(0f, 0.5f);

                iconRect.anchoredPosition =
                    new Vector2(0f, 0f);
            }

            if (usernameRect != null)
            {
                usernameRect.anchorMin =
                    new Vector2(0f, 0.5f);

                usernameRect.anchorMax =
                    new Vector2(0f, 0.5f);

                usernameRect.pivot =
                    new Vector2(0f, 0.5f);

                usernameRect.sizeDelta =
                    new Vector2(230f, 60f);

                usernameRect.anchoredPosition =
                    new Vector2(90f, 0f);

                usernameText.alignment =
                    TextAlignmentOptions.Left;
            }
        }
        else if (team == LikeBattleEngine.Team.TeamRight)
        {
            // =====================================================
            // TEAM RIGHT → ALINHADO À DIREITA
            // =====================================================

            item.pivot =
                new Vector2(0.5f, 0.5f);

            if (iconRect != null)
            {
                iconRect.anchorMin =
                    new Vector2(1f, 0.5f);

                iconRect.anchorMax =
                    new Vector2(1f, 0.5f);

                iconRect.pivot =
                    new Vector2(1f, 0.5f);

                iconRect.anchoredPosition =
                    new Vector2(0f, 0f);
            }

            if (usernameRect != null)
            {
                usernameRect.anchorMin =
                    new Vector2(1f, 0.5f);

                usernameRect.anchorMax =
                    new Vector2(1f, 0.5f);

                usernameRect.pivot =
                    new Vector2(1f, 0.5f);

                usernameRect.sizeDelta =
                    new Vector2(230f, 60f);

                usernameRect.anchoredPosition =
                    new Vector2(-90f, 0f);

                usernameText.alignment =
                    TextAlignmentOptions.Right;
            }
        }

        // =====================================================
        // POSITION
        // =====================================================

        float x;

        if (team == LikeBattleEngine.Team.TeamLeft)
        {
            float offset =
                leftSpawnIndex % 2 == 0
                    ? -zigZagOffset
                    : zigZagOffset;

            x =
                leftSpawnX + offset;

            leftSpawnIndex++;
        }
        else
        {
            float offset =
                rightSpawnIndex % 2 == 0
                    ? -zigZagOffset
                    : zigZagOffset;

            x =
                rightSpawnX + offset;

            rightSpawnIndex++;
        }

        float startY =
            spawnArea.rect.yMin;

        float endY =
            startY + travelDistance;

        item.anchoredPosition =
            new Vector2(
                x,
                startY
            );

        canvasGroup.alpha = 1f;

        // =====================================================
        // MOVE + FADE
        // =====================================================

        float time = 0f;

        Vector2 start =
            item.anchoredPosition;

        Vector2 end =
            new Vector2(
                x,
                endY
            );

        while (time < moveDuration)
        {
            if (item == null)
                yield break;

            time += Time.deltaTime;

            float t =
                Mathf.Clamp01(
                    time / moveDuration
                );

            item.anchoredPosition =
                Vector2.Lerp(
                    start,
                    end,
                    t
                );

            // =================================================
            // FADE ZONE
            // =================================================

            float currentDistance =
                Mathf.Lerp(
                    0f,
                    travelDistance,
                    t
                );

            if (currentDistance >= fadeStartDistance)
            {
                float fadeProgress =
                    Mathf.InverseLerp(
                        fadeStartDistance,
                        travelDistance,
                        currentDistance
                    );

                canvasGroup.alpha =
                    1f - fadeProgress;
            }

            yield return null;
        }

        if (item != null)
        {
            activeSelectionItems.Remove(item.gameObject);
            Destroy(item.gameObject);
        }
    }
    public void ResetBattle()
    {
        StopAllCoroutines();

        lastAnimatedTeams.Clear();

        leftSpawnIndex = 0;
        rightSpawnIndex = 0;

        foreach (GameObject item in activeSelectionItems)
        {
            if (item != null)
                Destroy(item);
        }

        activeSelectionItems.Clear();

        Debug.Log(
            "TEAM SELECTION → BATTLE RESET"
        );
    }
}