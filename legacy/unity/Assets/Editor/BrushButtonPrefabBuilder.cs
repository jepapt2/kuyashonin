using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;

public static class BrushButtonPrefabBuilder
{
    [MenuItem("Tools/Kuyashonin/Create brush button prefabs")]
    public static void CreatePrefabs()
    {
        const string folder = "Assets/Prefabs/UI";
        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();
        SaveSprite("Assets/Resources/UI/brush-primary-sprite.asset", false);
        SaveSprite("Assets/Resources/UI/brush-secondary-sprite.asset", true);
        Save(folder + "/BrushButtonPrimary.prefab", BrushButton.Variant.Primary, "始める");
        Save(folder + "/BrushButtonSecondary.prefab", BrushButton.Variant.Secondary, "ステージ選択");
        AssetDatabase.SaveAssets();
        Debug.Log("Created brush button prefabs in " + folder);
    }

    public static void CreateAndVerify()
    {
        CreatePrefabs();
        foreach (string name in new[] { "BrushButtonPrimary", "BrushButtonSecondary" })
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/" + name + ".prefab");
            var clone = Object.Instantiate(prefab);
            try
            {
                var button = clone.GetComponent<BrushButton>();
                button.Initialize();
                button.Caption = "確認";
                if (button.CaptionLabel.text != "確認" || button.Control.targetGraphic == null ||
                    clone.GetComponent<BrushButtonSurface>().sprite == null)
                    throw new System.Exception("Button configuration failed: " + name);
                int clicks = 0;
                button.OnClick.AddListener(() => clicks++);
                var pointer = new PointerEventData(null) { button = PointerEventData.InputButton.Left };
                button.Control.OnPointerClick(pointer);
                button.Interactable = false;
                button.Control.OnPointerClick(pointer);
                if (clicks != 1) throw new System.Exception("Click/disabled behavior failed: " + name);
            }
            finally { Object.DestroyImmediate(clone); }
        }
        RecitationUiPreview.Export();
        Debug.Log("PASS: Brush button prefab configuration, clicks and disabled state");
    }

    private static void SaveSprite(string path, bool secondary)
    {
        if (AssetDatabase.LoadAssetAtPath<Sprite>(path) != null) return;
        var root = new GameObject("Temporary brush sprite", typeof(RectTransform));
        try
        {
            var surface = root.AddComponent<BrushButtonSurface>();
            surface.Configure(secondary);
            AssetDatabase.CreateAsset(surface.sprite, path);
        }
        finally { Object.DestroyImmediate(root); }
    }

    private static void Save(string path, BrushButton.Variant variant, string caption)
    {
        // Explicit regeneration should not silently overwrite a user's edited prefab.
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;
        var root = new GameObject(Path.GetFileNameWithoutExtension(path), typeof(RectTransform));
        try
        {
            ((RectTransform)root.transform).sizeDelta = new Vector2(300, 72);
            var component = root.AddComponent<BrushButton>();
            component.Initialize(text: caption, style: variant);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { Object.DestroyImmediate(root); }
    }
}
