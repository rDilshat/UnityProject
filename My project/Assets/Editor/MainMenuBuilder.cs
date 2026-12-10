using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class MainMenuBuilder
{
    private const string RoundedSpritePath = "Assets/UI/rounded_button.png";

    [MenuItem("Tools/Build Reference Main Menu")]
    public static void Build()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasObject.GetComponent<Canvas>();
        }

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>() ?? canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.scaleFactor = 1f;
        scaler.referencePixelsPerUnit = 100f;

        Transform previousBackground = canvas.transform.Find("Background");
        if (previousBackground != null)
            Object.DestroyImmediate(previousBackground.gameObject);

        GameObject background = CreateUIObject("Background", canvas.transform);
        RectTransform backgroundRect = background.GetComponent<RectTransform>();
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = Vector2.zero;
        backgroundRect.offsetMax = Vector2.zero;
        Image backgroundImage = background.AddComponent<Image>();
        backgroundImage.color = Html("#252B33");
        backgroundImage.raycastTarget = false;

        GameObject menuRoot = CreateUIObject("MenuRoot", background.transform);
        RectTransform menuRect = menuRoot.GetComponent<RectTransform>();
        menuRect.anchorMin = new Vector2(0.05f, 0.5f);
        menuRect.anchorMax = new Vector2(0.05f, 0.5f);
        menuRect.pivot = new Vector2(0f, 0.5f);
        menuRect.anchoredPosition = Vector2.zero;
        menuRect.sizeDelta = new Vector2(500f, 500f);

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        CreateTitle(menuRoot.transform, font);

        Sprite rounded = GetOrCreateRoundedSprite();
        CreateButton(menuRoot.transform, "NewGame", "New Game", -10f, Html("#FAFAFA"), Html("#383838"), rounded, font);
        CreateButton(menuRoot.transform, "Continue", "Continue", -135f, Html("#FAFAFA"), Html("#383838"), rounded, font);
        CreateButton(menuRoot.transform, "Settings", "Settings", -260f, Html("#FAFAFA"), Html("#383838"), rounded, font);
        CreateButton(menuRoot.transform, "Exit", "Exit", -385f, Html("#D12D30"), Color.white, rounded, font);

        if (Object.FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        Selection.activeGameObject = menuRoot;
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("Reference main menu built and scene saved.");
    }

    [MenuItem("Tools/Export Main Menu UnityPackage")]
    public static void ExportPackage()
    {
        EditorSceneManager.SaveOpenScenes();
        string scenePath = EditorSceneManager.GetActiveScene().path;
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string outputPath = Path.Combine(projectRoot, "Rakhmatulin_MainMenu.unitypackage");
        string[] assets = { scenePath, RoundedSpritePath };
        AssetDatabase.ExportPackage(assets, outputPath,
            ExportPackageOptions.IncludeDependencies | ExportPackageOptions.Recurse);
        Debug.Log("Unity package exported to: " + outputPath);
        EditorUtility.RevealInFinder(outputPath);
    }

    private static void CreateTitle(Transform parent, TMP_FontAsset font)
    {
        GameObject title = CreateUIObject("GameTitle", parent);
        RectTransform rect = title.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0f);
        rect.anchoredPosition = new Vector2(10f, 0f);
        rect.sizeDelta = new Vector2(480f, 100f);

        TextMeshProUGUI text = title.AddComponent<TextMeshProUGUI>();
        text.text = "Game Title";
        text.font = font;
        text.fontSize = 60f;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.BottomLeft;
        text.enableWordWrapping = false;
        text.raycastTarget = false;
    }

    private static void CreateButton(Transform parent, string objectName, string label, float y,
        Color backgroundColor, Color textColor, Sprite sprite, TMP_FontAsset font)
    {
        GameObject buttonObject = CreateUIObject(objectName, parent);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(10f, y);
        rect.sizeDelta = new Vector2(480f, 105f);

        Image image = buttonObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.color = backgroundColor;

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.94f, 0.94f, 0.94f, 1f);
        colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
        button.colors = colors;

        GameObject textObject = CreateUIObject("Text (TMP)", buttonObject.transform);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.text = label;
        text.font = font;
        text.fontSize = 48f;
        text.color = textColor;
        text.alignment = TextAlignmentOptions.Center;
        text.enableWordWrapping = false;
        text.raycastTarget = false;
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        var result = new GameObject(name, typeof(RectTransform));
        result.transform.SetParent(parent, false);
        return result;
    }

    private static Color Html(string value)
    {
        ColorUtility.TryParseHtmlString(value, out Color result);
        return result;
    }

    private static Sprite GetOrCreateRoundedSprite()
    {
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedSpritePath);
        if (existing != null)
            return existing;

        Directory.CreateDirectory("Assets/UI");
        const int width = 128;
        const int height = 64;
        const float radius = 20f;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[width * height];

        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(x - (width - 1) * 0.5f) - (width * 0.5f - radius));
            float dy = Mathf.Max(0f, Mathf.Abs(y - (height - 1) * 0.5f) - (height * 0.5f - radius));
            float distance = Mathf.Sqrt(dx * dx + dy * dy);
            float alpha = Mathf.Clamp01(radius + 0.5f - distance);
            pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
        }

        texture.SetPixels(pixels);
        texture.Apply();
        File.WriteAllBytes(RoundedSpritePath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(RoundedSpritePath, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(RoundedSpritePath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.spritePixelsPerUnit = 100f;
        importer.spriteBorder = new Vector4(20f, 20f, 20f, 20f);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(RoundedSpritePath);
    }
}
