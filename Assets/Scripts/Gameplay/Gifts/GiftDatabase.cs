using System.Collections.Generic;
using UnityEngine;

public class GiftDatabase : MonoBehaviour
{
    [Header("Gift Configuration")]
    [Tooltip("When populated, this list replaces the built-in default catalog.")]
    [SerializeField] private List<GiftDefinition> configuredGifts =
        new List<GiftDefinition>();

    private Dictionary<string, GiftDefinition> giftLookup;

    private void Awake()
    {
        BuildDatabase();
    }

    private void BuildDatabase()
    {
        giftLookup = new Dictionary<string, GiftDefinition>();

        if (configuredGifts != null && configuredGifts.Count > 0)
        {
            foreach (GiftDefinition gift in configuredGifts)
                AddGift(gift);
        }
        else
        {
            LoadDefaultGifts();
        }

        Debug.Log($"Gift Database loaded: {giftLookup.Count} gifts.");
    }

    private void LoadDefaultGifts()
    {
        // =====================================================
        // TIKTOK
        // =====================================================

        // TEAM LEFT
        AddGift(
            "rose",
            "Rose",
            FighterSide.Left,
            GiftAction.Fatality,
            50
        );

        AddGift(
            "tiny_diny",
            "Tiny Diny",
            FighterSide.Left,
            GiftAction.Ultimate,
            500
        );

        // TEAM RIGHT
        AddGift(
            "tiktok",
            "TikTok",
            FighterSide.Right,
            GiftAction.Fatality,
            50
        );

        AddGift(
            "friendship_necklace",
            "Friendship Necklace",
            FighterSide.Right,
            GiftAction.Ultimate,
            500
        );

        // =====================================================
        // YOUTUBE
        // =====================================================

        // 2 JEWELS — FATALITY

        AddGift(
            "youtube_star",
            "Star",
            FighterSide.Left,
            GiftAction.Fatality,
            50
        );

        AddGift(
            "youtube_100",
            "100",
            FighterSide.Right,
            GiftAction.Fatality,
            50
        );

        // 10 JEWELS — ULTIMATE

        AddGift(
            "youtube_gold_coin",
            "Gold Coin",
            FighterSide.Left,
            GiftAction.Ultimate,
            500
        );

        AddGift(
            "youtube_thumbs_up",
            "Thumbs Up",
            FighterSide.Right,
            GiftAction.Ultimate,
            500
        );

    }

    private void AddGift(
        string giftId,
        string giftName,
        FighterSide team,
        GiftAction action,
        int points)
    {
        AddGift(new GiftDefinition
        {
            giftId = giftId,
            giftName = giftName,
            team = team,
            action = action,
            points = points
        });
    }

    private void AddGift(GiftDefinition gift)
    {
        if (gift == null || string.IsNullOrWhiteSpace(gift.giftId))
        {
            Debug.LogWarning(
                "Gift Database skipped an entry with an empty gift ID."
            );

            return;
        }

        if (giftLookup.ContainsKey(gift.giftId))
        {
            Debug.LogWarning($"Duplicate Gift ID: {gift.giftId}");
            return;
        }

        giftLookup.Add(
            gift.giftId,
            gift
        );
    }

    public bool TryGetGift(
        string giftId,
        out GiftDefinition gift)
    {
        if (giftLookup != null &&
            giftLookup.TryGetValue(
                giftId,
                out gift))
        {
            return true;
        }

        gift = null;
        return false;
    }
}
