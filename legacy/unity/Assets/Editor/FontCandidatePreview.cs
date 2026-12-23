using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// A separate comparison sheet. Does not change the game's selected font or saved design baseline.
public static class FontCandidatePreview
{
    [MenuItem("Tools/Kuyashonin/Export font candidate sheet")]
    public static void Export()
    {
        const int width = 1600, height = 1800;
        var root = new GameObject("Temporary font comparison", typeof(Canvas), typeof(CanvasScaler));
        var cameraObject = new GameObject("Font preview camera", typeof(Camera));
        var target = new RenderTexture(width, height, 24);
        try
        {
            var ui = Font.CreateDynamicFontFromOSFont(new[] { "Hiragino Kaku Gothic ProN", "Noto Sans JP", "Yu Gothic" }, 32);
            if (ui == null) ui = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.96f, .94f, .88f);
            camera.orthographic = true;
            camera.targetTexture = target;
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(width, height);
            scaler.matchWidthOrHeight = .5f;
            Text(root.transform, ui, "和風フォントの候補", 38, 50, 28, 1450, 65, true);
            Text(root.transform, ui, "同じ文字・同じサイズで比較 ／ タイトル56・お題56・案内30・ボタン32", 23, 50, 98, 1450, 42);
            string[] paths = {
                "Assets/Resources/Fonts/KaiseiTokumin-Bold.ttf",
                "Assets/DesignPreview/Fonts/ZenAntique/ZenAntique-Regular.ttf",
                "Assets/DesignPreview/Fonts/YujiBoku/YujiBoku-Regular.ttf",
                "Assets/DesignPreview/Fonts/NewTegomin/NewTegomin-Regular.ttf",
                "Assets/DesignPreview/Fonts/YuseiMagic/YuseiMagic-Regular.ttf"
            };
            string[] names = { "Kaisei Tokumin Bold", "Zen Antique", "Yuji Boku", "New Tegomin", "Yusei Magic" };
            string[] notes = { "現行 ／ 端正な太めの明朝", "古風 ／ 太さに揺れのある書体", "素朴 ／ 温かい筆文字", "手書き感 ／ 不揃いな明朝", "親しみ ／ 太いマジック風" };
            for (int i = 0; i < paths.Length; i++)
            {
                var font = AssetDatabase.LoadAssetAtPath<Font>(paths[i]);
                if (font == null) throw new System.Exception("Missing font: " + paths[i]);
                float y = 175 + i * 310;
                var paper = Rect(root.transform, "Comparison " + (i + 1), 30, y, 1540, 290);
                paper.gameObject.AddComponent<AgedPaperCard>().Configure();
                Text(root.transform, ui, $"{i + 1:00}  {names[i]}", 25, 58, y + 18, 560, 44, true);
                Text(root.transform, ui, notes[i], 21, 58, y + 68, 550, 36);
                Text(root.transform, font, "空也上人", 56, 58, y + 125, 390, 100);
                Text(root.transform, font, "なむ　あみ　だ　ぶつ", 56, 470, y + 55, 1040, 100);
                Text(root.transform, font, "右から左へ、つなげて唱える", 30, 470, y + 172, 740, 65);
                var button = Rect(root.transform, "Sample brush button", 1260, y + 170, 270, 75).gameObject.AddComponent<BrushButton>();
                button.Initialize(font, "始める", BrushButton.Variant.Primary);
                button.CaptionLabel.resizeTextForBestFit = false;
                button.CaptionLabel.fontSize = 32;
                button.CaptionLabel.fontStyle = FontStyle.Normal;
            }
            Text(root.transform, ui, "実際のフォントをUnityで描画。疑似的な太字は加えていません。", 21, 50, 1738, 1480, 42);
            Canvas.ForceUpdateCanvases();
            camera.Render();
            string output = Path.GetFullPath("docs/design/screens/font-candidates.png");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var previous = RenderTexture.active;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                File.WriteAllBytes(output, image.EncodeToPNG());
            }
            finally { RenderTexture.active = previous; Object.DestroyImmediate(image); }
            Debug.Log("Font candidate sheet exported: " + output);
        }
        finally
        {
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(cameraObject);
            Object.DestroyImmediate(target);
        }
    }

    private static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    private static void Text(Transform parent, Font font, string caption, int size,
        float x, float y, float width, float height, bool bold = false)
    {
        var label = Rect(parent, "Text", x, y, width, height).gameObject.AddComponent<Text>();
        label.font = font;
        label.fontSize = size;
        label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        label.text = caption;
        label.color = new Color(.17f, .18f, .17f);
        label.alignment = TextAnchor.MiddleLeft;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;
    }
}
