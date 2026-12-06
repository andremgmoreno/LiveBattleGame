using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(
    fileName = "TikTokGiftCatalog",
    menuName = "TikTok/TikTok Gift Catalog"
)]
public class TikTokGiftCatalog : ScriptableObject
{
    [SerializeField]
    private List<TikTokGiftCatalogEntry> gifts = new();

    public bool TryGetGift(
        long tiktokId,
        out TikTokGiftCatalogEntry gift
    )
    {
        foreach (var entry in gifts)
        {
            if (entry.tiktokId == tiktokId)
            {
                gift = entry;
                return true;
            }
        }

        gift = null;
        return false;
    }
}

[Serializable]
public class TikTokGiftCatalogEntry
{
    public long tiktokId;
    public string name;
    public int coins;

    // Nosso ID interno usado pelo jogo
    public string gameGiftId;
}