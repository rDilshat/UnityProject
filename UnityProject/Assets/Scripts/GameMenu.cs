using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class GameMenu : MonoBehaviour
{
    [SerializeField] private Sprite ivoryButton;
    [SerializeField] private Sprite burgundyButton;
    [SerializeField] private Sprite menuDivider;
    [SerializeField] private Sprite gothicCard;
    [SerializeField] private Sprite malePortrait;
    [SerializeField] private Sprite femalePortrait;
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private TMP_FontAsset titleFont;

    private static readonly Color Ivory = new Color32(239, 214, 198, 255);
    private static readonly Color Ink = new Color32(34, 23, 38, 255);
    private static readonly Color PanelBackground = new Color32(27, 21, 35, 255);
    private static readonly Color Frame = new Color32(128, 82, 100, 255);
    private static readonly Color Accent = new Color32(169, 44, 64, 255);
    private static readonly Color Peach = new Color32(223, 181, 164, 255);

    private RectTransform pausePanel;
    private RectTransform settingsPanel;
    private Button resumeButton;
    private Button settingsButton;
    private Slider menuMusic;
    private Slider gameplayMusic;
    private Slider soundEffects;
    private TextMeshProUGUI menuMusicPercentage;
    private TextMeshProUGUI gameplayMusicPercentage;
    private TextMeshProUGUI effectsPercentage;
    private Outline maleHighlight;
    private Outline femaleHighlight;
    private GameObject previousSelection;
    private Action<string> changeSkin;
    private UnityAction restartTrial;
    private UnityAction returnToMenu;
    private string skin;
    private float previousTimeScale;
    private bool paused;
    private int closedFrame = -1;

    internal bool IsOpen => gameObject.activeSelf;
    internal bool BlocksGameplay => IsOpen || closedFrame == Time.frameCount;
    private Slider SettingsDefaultSlider => paused ? gameplayMusic : menuMusic;
    internal static bool BackPressed => Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
        Gamepad.current?.buttonEast.wasPressedThisFrame == true;

    internal static GameMenu Create(Transform canvas)
    {
        GameMenu menu = Instantiate(Resources.Load<GameMenu>("TheFiveTrials/GameMenu"), canvas);
        menu.Build();
        return menu;
    }

    internal void ShowFromMainMenu(Button opener, string selectedSkin, Action<string> onSkinChanged)
    {
        previousSelection = opener.gameObject;
        PrepareSettings(selectedSkin, onSkinChanged);
        gameObject.SetActive(true);
        ShowSettings();
    }

    internal void ShowPause(string selectedSkin, Action<string> onSkinChanged, UnityAction restart, UnityAction mainMenu)
    {
        previousSelection = EventSystem.current?.currentSelectedGameObject;
        PrepareSettings(selectedSkin, onSkinChanged);
        restartTrial = restart;
        returnToMenu = mainMenu;
        previousTimeScale = Time.timeScale;
        paused = true;
        Time.timeScale = 0;
        gameObject.SetActive(true);
        ShowPauseButtons(resumeButton);
    }

    internal void Back()
    {
        if (paused && settingsPanel.gameObject.activeSelf)
        {
            PlayerPrefs.Save();
            ShowPauseButtons(settingsButton);
        }
        else
        {
            Hide();
        }
    }

    internal void Hide()
    {
        if (!IsOpen)
            return;

        closedFrame = Time.frameCount;
        gameObject.SetActive(false);
        EventSystem.current?.SetSelectedGameObject(previousSelection);
        previousSelection = null;
    }

    private void OnDisable()
    {
        if (paused)
        {
            Time.timeScale = previousTimeScale;
            paused = false;
        }
        PlayerPrefs.Save();
    }

    private void LateUpdate()
    {
        EventSystem events = EventSystem.current;
        if (events == null)
            return;

        bool showingSettings = settingsPanel.gameObject.activeSelf;
        if (events.currentSelectedGameObject == null)
            events.SetSelectedGameObject(showingSettings ? SettingsDefaultSlider.gameObject : resumeButton.gameObject);

        if (BackPressed || Keyboard.current?.spaceKey.wasPressedThisFrame != true)
            return;

        SubmitFocusedButton(showingSettings ? settingsPanel : pausePanel);
    }

    internal static void SubmitFocusedButton(Transform panel, Button defaultButton = null)
    {
        EventSystem events = EventSystem.current;
        if (events == null)
            return;

        GameObject selected = events.currentSelectedGameObject;
        if (selected == null || !selected.activeInHierarchy)
            defaultButton?.Select();

        selected = events.currentSelectedGameObject;
        if (selected != null && selected.transform.IsChildOf(panel) && selected.TryGetComponent(out Button button))
            button.OnSubmit(new BaseEventData(events));
    }

    private void PrepareSettings(string selectedSkin, Action<string> onSkinChanged)
    {
        changeSkin = onSkinChanged;
        skin = selectedSkin;
        menuMusic.SetValueWithoutNotify(GameSettings.MenuMusicVolume);
        gameplayMusic.SetValueWithoutNotify(GameSettings.GameplayMusicVolume);
        soundEffects.SetValueWithoutNotify(GameSettings.SoundEffectsVolume);
        SetPercentage(menuMusicPercentage, menuMusic.value);
        SetPercentage(gameplayMusicPercentage, gameplayMusic.value);
        SetPercentage(effectsPercentage, soundEffects.value);
        UpdateSkinHighlight();
    }

    private void Restart()
    {
        Hide();
        restartTrial();
    }

    private void ReturnToMainMenu()
    {
        Hide();
        returnToMenu();
    }

    private void ShowSettings()
    {
        pausePanel.gameObject.SetActive(false);
        settingsPanel.gameObject.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(SettingsDefaultSlider.gameObject);
    }

    private void ShowPauseButtons(Button selectedButton)
    {
        settingsPanel.gameObject.SetActive(false);
        pausePanel.gameObject.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(selectedButton.gameObject);
    }

    private void SelectSkin(string selectedSkin)
    {
        skin = selectedSkin;
        GameSettings.SetSkin(skin);
        changeSkin(skin);
        UpdateSkinHighlight();
    }

    private void UpdateSkinHighlight()
    {
        maleHighlight.enabled = skin == "male";
        femaleHighlight.enabled = skin == "female";
    }

    private void Build()
    {
        RectTransform curtain = (RectTransform)transform;
        curtain.anchorMin = Vector2.zero;
        curtain.anchorMax = Vector2.one;
        curtain.offsetMin = curtain.offsetMax = Vector2.zero;
        Image shade = gameObject.AddComponent<Image>();
        shade.color = new Color32(13, 9, 20, 188);

        pausePanel = Panel("Pause", new Vector2(490, 450));
        PanelHeading(pausePanel, "Paused", 158, 58, 248);
        var pauseButtonSize = new Vector2(350, 58);
        resumeButton = MenuButton(pausePanel, "Resume", new Vector2(0, 54), pauseButtonSize, Hide);
        ColorBlock resumeColors = resumeButton.colors;
        resumeColors.normalColor = new Color32(245, 232, 224, 255);
        resumeButton.colors = resumeColors;
        settingsButton = MenuButton(pausePanel, "Settings", new Vector2(0, -16), pauseButtonSize, ShowSettings);
        Button restart = MenuButton(pausePanel, "Restart", new Vector2(0, -86), pauseButtonSize, Restart);
        Button mainMenu = MenuButton(pausePanel, "Main Menu", new Vector2(0, -156), pauseButtonSize, ReturnToMainMenu,
            burgundy: true);
        Navigate(resumeButton, down: settingsButton);
        Navigate(settingsButton, up: resumeButton, down: restart);
        Navigate(restart, up: settingsButton, down: mainMenu);
        Navigate(mainMenu, up: restart);

        settingsPanel = Panel("Settings", new Vector2(680, 798));
        PanelHeading(settingsPanel, "Settings", 326, 60, 278);

        menuMusic = VolumeSlider("Menu Music", 224, GameSettings.SetMenuMusicVolume, out menuMusicPercentage);
        gameplayMusic = VolumeSlider("Gameplay Music", 126, GameSettings.SetGameplayMusicVolume, out gameplayMusicPercentage);
        soundEffects = VolumeSlider("Sound Effects", 28, GameSettings.SetSoundEffectsVolume, out effectsPercentage);
        Label(settingsPanel, "Character Skin", new Vector2(0, -61), new Vector2(500, 42), 32, Ivory);
        Button male = SkinButton("Male", -110, malePortrait, "male", out maleHighlight);
        Button female = SkinButton("Female", 110, femalePortrait, "female", out femaleHighlight);
        Button back = MenuButton(settingsPanel, "Back", new Vector2(0, -347), new Vector2(266, 60), Back);

        Navigate(menuMusic, down: gameplayMusic);
        Navigate(gameplayMusic, up: menuMusic, down: soundEffects);
        Navigate(soundEffects, up: gameplayMusic, down: male);
        Navigate(male, up: soundEffects, down: back, right: female);
        Navigate(female, up: soundEffects, down: back, left: male);
        Navigate(back, up: male);
    }

    private void PanelHeading(RectTransform panel, string text, float y, float fontSize, float dividerWidth)
    {
        Label(panel, text, new Vector2(0, y), new Vector2(panel.sizeDelta.x - 80, 72), fontSize, Ivory).font = titleFont;
        Image divider = Block(Item(panel, "Title Divider", new Vector2(0, y - 50), new Vector2(dividerWidth, 28)),
            Color.white);
        divider.sprite = menuDivider;
        divider.preserveAspect = true;
    }

    private Slider VolumeSlider(string title, float y, UnityAction<float> apply, out TextMeshProUGUI percentage)
    {
        TextMeshProUGUI label = Label(settingsPanel, title, new Vector2(-78, y), new Vector2(344, 42), 32, Ivory);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        TextMeshProUGUI value = Label(settingsPanel, string.Empty, new Vector2(200, y), new Vector2(100, 42), 30, Peach);
        value.alignment = TextAlignmentOptions.MidlineRight;
        percentage = value;

        RectTransform area = Item(settingsPanel, title + " Slider", new Vector2(0, y - 42), new Vector2(500, 48));
        Image hitArea = Block(area, Color.clear);
        hitArea.raycastTarget = true;
        Image track = Block(Item(area, "Track", Vector2.zero, new Vector2(500, 14)),
            Color.Lerp(PanelBackground, Frame, .72f));
        RectTransform fill = Item(track.rectTransform, "Fill", Vector2.zero, Vector2.zero);
        Stretch(fill);
        Block(fill, Accent);
        RectTransform handleArea = Item(area, "Handle Area", Vector2.zero, new Vector2(470, 34));
        Image handle = Block(Item(handleArea, "Handle", Vector2.zero, new Vector2(30, 0)), Color.white);
        handle.sprite = ivoryButton;
        handle.type = Image.Type.Sliced;

        Slider slider = area.gameObject.AddComponent<Slider>();
        slider.fillRect = fill;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        SetSelectableColors(slider);
        slider.onValueChanged.AddListener(volume =>
        {
            SetPercentage(value, volume);
            apply(volume);
        });
        return slider;
    }

    private static void SetPercentage(TMP_Text label, float value)
    {
        label.text = $"{Mathf.RoundToInt(value * 100)}%";
    }

    private Button SkinButton(string title, float x, Sprite sprite, string id, out Outline highlight)
    {
        RectTransform rect = Item(settingsPanel, title, new Vector2(x, -200), new Vector2(174, 202));
        Image background = Block(rect, Color.white);
        background.sprite = gothicCard;
        Button button = BindButton(background, () => SelectSkin(id));
        ColorBlock colors = button.colors;
        colors.normalColor = new Color32(191, 163, 181, 255);
        button.colors = colors;

        highlight = rect.gameObject.AddComponent<Outline>();
        highlight.effectColor = Accent;
        highlight.effectDistance = new Vector2(4, -4);
        highlight.useGraphicAlpha = false;

        Image portrait = Block(Item(rect, "Portrait", new Vector2(0, 9), new Vector2(130, 132)), Color.white);
        portrait.sprite = sprite;
        portrait.preserveAspect = true;
        Label(rect, title, new Vector2(0, -77), new Vector2(164, 32), 28, Ivory);
        return button;
    }

    private RectTransform Panel(string name, Vector2 size)
    {
        RectTransform border = Item(transform, name, Vector2.zero, size);
        Block(border, Frame);
        Block(Item(border, "Background", Vector2.zero, size - new Vector2(6, 6)), PanelBackground);
        AddCornerBrackets(border);
        return border;
    }

    private static void AddCornerBrackets(RectTransform panel)
    {
        foreach (Vector2 anchor in new[] { Vector2.zero, Vector2.up, Vector2.right, Vector2.one })
        {
            Vector2 inward = Vector2.one - anchor * 2;
            RectTransform corner = Item(panel, "Corner Bracket", Vector2.zero, new Vector2(24, 24));
            corner.anchorMin = corner.anchorMax = corner.pivot = anchor;
            corner.anchoredPosition = inward * 4;
            Block(Item(corner, "Horizontal", new Vector2(0, -10 * inward.y), new Vector2(24, 4)), Peach);
            Block(Item(corner, "Vertical", new Vector2(-10 * inward.x, 0), new Vector2(4, 24)), Peach);
        }
    }

    private Button MenuButton(Transform parent, string title, Vector2 position, Vector2 size, UnityAction action,
        bool burgundy = false)
    {
        RectTransform rect = Item(parent, title, position, size);
        Image background = Block(rect, Color.white);
        background.sprite = burgundy ? burgundyButton : ivoryButton;
        background.type = Image.Type.Sliced;
        Label(rect, title, Vector2.zero, new Vector2(size.x, 48), 32, burgundy ? Ivory : Ink);
        return BindButton(background, action);
    }

    private static Button BindButton(Image background, UnityAction action)
    {
        background.raycastTarget = true;
        Button button = background.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        SetSelectableColors(button);
        button.onClick.AddListener(GameAudio.PlayMenuClick);
        button.onClick.AddListener(action);
        return button;
    }

    private TextMeshProUGUI Label(Transform parent, string text, Vector2 position, Vector2 size, float fontSize, Color color)
    {
        RectTransform rect = Item(parent, string.IsNullOrEmpty(text) ? "Volume Percentage" : text + " Label", position, size);
        TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = text;
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }

    private static void SetSelectableColors(Selectable selectable)
    {
        ColorBlock colors = ColorBlock.defaultColorBlock;
        colors.normalColor = new Color32(222, 194, 188, 255);
        colors.highlightedColor = colors.selectedColor = Color.white;
        colors.pressedColor = new Color32(201, 153, 164, 255);
        selectable.colors = colors;
    }

    private static void Navigate(Selectable item, Selectable up = null, Selectable down = null,
        Selectable left = null, Selectable right = null)
    {
        item.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit,
            selectOnUp = up,
            selectOnDown = down,
            selectOnLeft = left,
            selectOnRight = right
        };
    }

    private static RectTransform Item(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static Image Block(RectTransform rect, Color color)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }
}
