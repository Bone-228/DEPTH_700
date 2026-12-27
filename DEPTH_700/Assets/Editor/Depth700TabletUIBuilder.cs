using UnityEditor;
using UnityEngine;
using UnityEngine.UI;


public static class Depth700TabletUIBuilder
{
    private const string PrefabPath = "Assets/Prefabs/instruments/DiagnosingModule.prefab";
    private const string SpritePath = "Assets/UI/Depth700/rounded_panel.png";
    private const string RootName = "CoolingUIRoot";
    private static Sprite panelSprite;
    private static Font font;

    [MenuItem("Tools/Depth 700/Rebuild Cooling Tablet UI")]
    private static void Rebuild()
    {
        if (EditorApplication.isPlaying) return;
        if (EditorUtility.DisplayDialog("Cooling tablet UI",
            "Replace the generated tablet UI in the prefab?", "Rebuild", "Cancel"))
        {
            Build();
        }
    }

    private static bool Build()
    {
        AssetDatabase.ImportAsset(SpritePath, ImportAssetOptions.ForceSynchronousImport);
        var importer = AssetImporter.GetAtPath(SpritePath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError("Depth 700: rounded panel sprite missing.");
            return false;
        }
        if (importer.textureType != TextureImporterType.Sprite ||
            importer.spriteBorder != new Vector4(32, 32, 32, 32))
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = new Vector4(32, 32, 32, 32);
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
        panelSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (panelSprite == null || font == null) return false;

        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var binder = root.GetComponentInChildren<CoolingTabletCanvas>(true);
            if (binder == null || binder.GetComponent<Canvas>() == null)
            {
                Debug.LogError("Depth 700: existing tablet Canvas was not found.");
                return false;
            }
            Transform canvas = binder.transform;
            // Only replace the original placeholder elements and our generated root.
            for (int i = canvas.childCount - 1; i >= 0; i--)
            {
                Transform child = canvas.GetChild(i);
                if (child.name == RootName || child.name == "Background" || child.name == "Graph")
                    Object.DestroyImmediate(child.gameObject);
            }

            RectTransform ui = Rect("CoolingUIRoot", canvas);
            ui.anchorMin = ui.anchorMax = new Vector2(.5f, .5f);
            ui.pivot = new Vector2(.5f, .5f);
            ui.sizeDelta = new Vector2(880, 450);
            ui.anchoredPosition = Vector2.zero;
            Image panel = Panel("Background", ui, 0, 0, 880, 450, "10232D");
            panel.raycastTarget = false;
            Label(ui, 24, 10, 530, 24, "REACTOR / SERVICE TERMINAL", 14, "8DAAB7");
            Label(ui, 24, 32, 540, 42, "COOLING CONTROL", 28, "E0F0F3");
            Label(ui, 680, 33, 176, 36, "CALIBRATION", 16, "FFBC63", TextAnchor.MiddleRight);
            Flat("Divider", ui, 24, 78, 832, 1, "33515D");

            RectTransform graph = Panel("Graph", ui, 24, 90, 546, 206, "0A1921").rectTransform;
            Label(graph, 14, 7, 300, 24, "SIGNAL ALIGNMENT", 14, "8DAAB7");
            RectTransform gridRect = Rect("Grid", graph, 14, 36, 518, 133);
            var grid = gridRect.gameObject.AddComponent<TabletGridGraphic>();
            grid.color = ColorOf("203945");
            grid.raycastTarget = false;
            var gridSettings = new SerializedObject(grid);
            gridSettings.FindProperty("columns").intValue = 8;
            gridSettings.FindProperty("rows").intValue = 4;
            gridSettings.FindProperty("thickness").floatValue = 1.5f;
            gridSettings.ApplyModifiedPropertiesWithoutUndo();
            var reference = Wave("ReferenceWave", graph, "65DDEA");
            var module = Wave("ModuleWave", graph, "FFBC63");
            Label(graph, 14, 173, 220, 25, "● REFERENCE", 13, "65DDEA");
            Label(graph, 260, 173, 220, 25, "● MODULE", 13, "FFBC63");

            RectTransform stats = Panel("Readout", ui, 584, 90, 272, 206, "0A1921").rectTransform;
            Label(stats, 16, 14, 240, 26, "SIGNAL MATCH", 14, "8DAAB7");
            Text match = Label(stats, 16, 40, 240, 46, "100%", 30, "E0F0F3");
            Flat("Divider", stats, 16, 96, 240, 1, "203945");
            Label(stats, 16, 108, 240, 26, "TEMP INDEX", 14, "8DAAB7");
            Text temp = Label(stats, 16, 137, 240, 44, "25%", 26, "E0F0F3");

            Label(ui, 24, 304, 600, 28, "OFFSET / Align both signals", 17, "E0F0F3");
            RectTransform sliderRect = Rect("OffsetSlider", ui, 32, 339, 610, 28);
            var slider = sliderRect.gameObject.AddComponent<Slider>();
            Flat("Track", sliderRect, 0, 11, 610, 6, "33515D");
            RectTransform handleArea = Rect("Handle Area", sliderRect, 0, 0, 610, 28);
            Image handle = Panel("Handle", handleArea, 0, 0, 14, 28, "FFBC63");
            handle.rectTransform.anchorMin = handle.rectTransform.anchorMax = new Vector2(.5f, .5f);
            handle.rectTransform.pivot = new Vector2(.5f, .5f);
            handle.rectTransform.anchoredPosition = Vector2.zero;
            slider.direction = Slider.Direction.LeftToRight;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = 0;
            slider.maxValue = 1;
            slider.value = .5f;
            slider.transition = Selectable.Transition.None;
            Label(ui, 32, 369, 90, 24, "0.00", 13, "8DAAB7");
            Label(ui, 562, 369, 80, 24, "1.00", 13, "8DAAB7", TextAnchor.MiddleRight);
            Flat("FooterDivider", ui, 24, 399, 832, 1, "33515D");
            Label(ui, 24, 407, 500, 33, "ESC / Close terminal", 14, "8DAAB7");
            Image confirmImage = Panel("ConfirmButton", ui, 680, 407, 176, 34, "285649");
            var button = confirmImage.gameObject.AddComponent<Button>();
            button.targetGraphic = confirmImage;
            button.transition = Selectable.Transition.None;
            Label(confirmImage.rectTransform, 0, 0, 176, 34, "CONFIRM", 17, "6ED8A1", TextAnchor.MiddleCenter);

            var serialized = new SerializedObject(binder);
            serialized.FindProperty("offsetSlider").objectReferenceValue = slider;
            serialized.FindProperty("confirmButton").objectReferenceValue = button;
            serialized.FindProperty("referenceWave").objectReferenceValue = reference;
            serialized.FindProperty("moduleWave").objectReferenceValue = module;
            serialized.FindProperty("matchText").objectReferenceValue = match;
            serialized.FindProperty("temperatureText").objectReferenceValue = temp;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log("Depth 700: cooling tablet UI saved to " + PrefabPath);
            return true;
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static Color ColorOf(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color color);
        return color;
    }

    private static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    private static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
    {
        var rect = Rect(name, parent);
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(w, h);
        return rect;
    }

    private static Image Panel(string name, Transform parent, float x, float y, float w, float h, string color)
    {
        var image = Rect(name, parent, x, y, w, h).gameObject.AddComponent<Image>();
        image.sprite = panelSprite;
        image.type = Image.Type.Sliced;
        image.color = ColorOf(color);
        image.raycastTarget = false;
        return image;
    }

    private static Image Flat(string name, Transform parent, float x, float y, float w, float h, string color)
    {
        var image = Rect(name, parent, x, y, w, h).gameObject.AddComponent<Image>();
        image.color = ColorOf(color);
        image.raycastTarget = false;
        return image;
    }

    private static Text Label(Transform parent, float x, float y, float w, float h,
        string value, int size, string color, TextAnchor align = TextAnchor.MiddleLeft)
    {
        var text = Rect(value, parent, x, y, w, h).gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.alignment = align;
        text.color = ColorOf(color);
        text.text = value;
        text.raycastTarget = false;
        return text;
    }

    private static TabletWaveGraphic Wave(string name, Transform parent, string color)
    {
        var wave = Rect(name, parent, 14, 36, 518, 133).gameObject.AddComponent<TabletWaveGraphic>();
        wave.color = ColorOf(color);
        wave.raycastTarget = false;
        return wave;
    }
}


