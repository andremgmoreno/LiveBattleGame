#if UNITY_EDITOR

using System.IO;
using UnityEditor;
using UnityEngine;

public static class TikTokGiftCatalogImporter
{
    [MenuItem("TikTok/Import Gift Catalog")]
    public static void Import()
    {
        string path = EditorUtility.OpenFilePanel(
            "Select TikTok Gift Catalog",
            "",
            "json"
        );

        if (string.IsNullOrEmpty(path))
            return;

        string json = File.ReadAllText(path);

        TikTokGiftJsonCatalog source =
            JsonUtility.FromJson<TikTokGiftJsonCatalog>(json);

        if (source == null || source.gifts == null)
        {
            Debug.LogError(
                "TikTok Gift Catalog: Invalid JSON."
            );

            return;
        }

        string[] guids = AssetDatabase.FindAssets(
            "t:TikTokGiftCatalog"
        );

        if (guids.Length == 0)
        {
            Debug.LogError(
                "TikTokGiftCatalog asset not found."
            );

            return;
        }

        string assetPath =
            AssetDatabase.GUIDToAssetPath(guids[0]);

        TikTokGiftCatalog catalog =
            AssetDatabase.LoadAssetAtPath<TikTokGiftCatalog>(
                assetPath
            );

        if (catalog == null)
        {
            Debug.LogError(
                "Could not load TikTokGiftCatalog asset."
            );

            return;
        }

        SerializedObject serializedCatalog =
            new SerializedObject(catalog);

        SerializedProperty giftsProperty =
            serializedCatalog.FindProperty("gifts");

        giftsProperty.ClearArray();

        for (int i = 0; i < source.gifts.Length; i++)
        {
            TikTokGiftJsonEntry sourceGift =
                source.gifts[i];

            giftsProperty.InsertArrayElementAtIndex(i);

            SerializedProperty entry =
                giftsProperty.GetArrayElementAtIndex(i);

            entry.FindPropertyRelative("tiktokId").longValue =
                sourceGift.id;

            entry.FindPropertyRelative("name").stringValue =
                sourceGift.name;

            entry.FindPropertyRelative("coins").intValue =
                sourceGift.coins;
            
            entry.FindPropertyRelative("gameGiftId").stringValue =
                sourceGift.gameGiftId;

        }

        serializedCatalog.ApplyModifiedProperties();

        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            $"TikTok Gift Catalog imported: " +
            $"{source.gifts.Length} gifts."
        );
    }
}

[System.Serializable]
public class TikTokGiftJsonCatalog
{
    public TikTokGiftJsonEntry[] gifts;
}

[System.Serializable]
public class TikTokGiftJsonEntry
{
    public long id;
    public string name;
    public int coins;
    public string gameGiftId;
}

#endif