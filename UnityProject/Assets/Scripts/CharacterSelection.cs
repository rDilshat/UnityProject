using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class CharacterSelection : MonoBehaviour
{
    [SerializeField] private GameObject mainMenu;
    [SerializeField] private GameObject selectionPanel;
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button maleButton;
    [SerializeField] private Button femaleButton;
    [SerializeField] private TMP_Text selectionStatus;
    [SerializeField] private string firstLevelScene = "Level01";

    private bool isLoading;
    private GameMenu gameMenu;
    private CharacterIntro intro;
    private Button DefaultCharacterButton => GameSettings.Skin == "female" ? femaleButton : maleButton;

    private void Start()
    {
        settingsButton.onClick.AddListener(OpenSettings);
        bool hasSave = TrialProgress.TryLoad(out _);
        continueButton.interactable = hasSave;

        Selectable afterContinue = continueButton.navigation.selectOnDown;
        Navigation newGameNavigation = newGameButton.navigation;
        newGameNavigation.selectOnDown = hasSave ? continueButton : afterContinue;
        newGameButton.navigation = newGameNavigation;
        if (afterContinue != null)
        {
            Navigation nextNavigation = afterContinue.navigation;
            nextNavigation.selectOnUp = hasSave ? continueButton : newGameButton;
            afterContinue.navigation = nextNavigation;
        }
    }

    public void Open()
    {
        if (isLoading)
            return;

        selectionStatus.text = string.Empty;
        mainMenu.SetActive(false);
        selectionPanel.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(DefaultCharacterButton.gameObject);
    }

    public void Close()
    {
        if (isLoading)
            return;

        selectionPanel.SetActive(false);
        mainMenu.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(newGameButton.gameObject);
    }

    public void Continue()
    {
        if (!isLoading && TrialProgress.TryLoad(out TrialProgress progress))
            TryStartScene(progress.level);
    }

    public void Exit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void SelectMale() => SelectCharacter("male", maleButton);

    public void SelectFemale() => SelectCharacter("female", femaleButton);

    private void Update()
    {
        if (GameMenu.BackPressed)
        {
            if (gameMenu != null && gameMenu.IsOpen)
                gameMenu.Back();
            else if (selectionPanel.activeInHierarchy)
                Close();
            return;
        }

        if (isLoading || (gameMenu != null && gameMenu.BlocksGameplay) ||
            Keyboard.current?.spaceKey.wasPressedThisFrame != true)
            return;

        if (mainMenu.activeInHierarchy)
        {
            GameMenu.SubmitFocusedButton(mainMenu.transform, newGameButton);
            return;
        }

        if (!selectionPanel.activeInHierarchy)
            return;

        GameObject focused = EventSystem.current?.currentSelectedGameObject;
        Button character = focused == null ? DefaultCharacterButton : focused.GetComponent<Button>();
        if ((character == maleButton || character == femaleButton) && character.IsInteractable())
            character.onClick.Invoke();
    }

    private void OpenSettings()
    {
        if (isLoading)
            return;

        gameMenu ??= GameMenu.Create(transform);
        TrialProgress.TryLoad(out TrialProgress saved);
        gameMenu.ShowFromMainMenu(settingsButton, saved?.hero ?? GameSettings.Skin, skin =>
        {
            if (saved == null)
                return;

            saved.hero = skin;
            saved.Save();
        });
    }

    private void SelectCharacter(string id, Button selectedButton)
    {
        if (isLoading || intro != null)
            return;

        if (!Application.CanStreamedLevelBeLoaded(firstLevelScene))
        {
            selectionStatus.text = "Trial I is not available yet.";
            return;
        }

        var story = Resources.Load<CharacterIntroStory>("TheFiveTrials/CharacterIntroStory");
        CharacterIntro.Frame[] frames = story != null ? story.FramesFor(id) : null;
        if (frames == null || frames.Length == 0 || System.Array.Exists(frames, frame => frame.artwork == null))
        {
            selectionStatus.text = "The introduction is not available yet.";
            return;
        }

        selectionPanel.SetActive(false);
        intro = CharacterIntro.Show(transform, frames, selectionStatus.font, newGameButton.image.sprite,
            () => StartFirstLevel(id, selectedButton));
    }

    private void StartFirstLevel(string id, Button selectedButton)
    {
        if (!TryStartScene(firstLevelScene))
        {
            intro.gameObject.SetActive(false);
            Destroy(intro.gameObject);
            intro = null;
            selectionPanel.SetActive(true);
            selectionStatus.text = "Trial I could not be loaded.";
            EventSystem.current?.SetSelectedGameObject(selectedButton.gameObject);
            return;
        }

        GameSettings.SetSkin(id);
        new TrialProgress { hero = id, level = firstLevelScene }.Save();
    }

    private bool TryStartScene(string scene)
    {
        if (SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single) == null)
            return false;

        isLoading = true;
        return true;
    }
}
