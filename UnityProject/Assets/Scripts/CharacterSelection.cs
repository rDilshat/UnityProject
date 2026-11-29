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
    [SerializeField] private Button maleButton;
    [SerializeField] private TMP_Text selectionStatus;
    [SerializeField] private string firstLevelScene = "Level01";

    private bool isLoading;

    private void Start()
    {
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
        EventSystem.current?.SetSelectedGameObject(maleButton.gameObject);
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

    public void SelectMale() => SelectCharacter("male", "Male");

    public void SelectFemale() => SelectCharacter("female", "Female");

    private void Update()
    {
        if (!selectionPanel.activeInHierarchy)
            return;

        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
            Gamepad.current?.buttonEast.wasPressedThisFrame == true)
            Close();
    }

    private void SelectCharacter(string id, string label)
    {
        if (isLoading)
            return;

        if (!Application.CanStreamedLevelBeLoaded(firstLevelScene))
        {
            selectionStatus.text = $"{label} selected.\nTrial I is not available yet.";
            return;
        }

        if (!TryStartScene(firstLevelScene))
        {
            selectionStatus.text = "Trial I could not be loaded.";
            return;
        }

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
