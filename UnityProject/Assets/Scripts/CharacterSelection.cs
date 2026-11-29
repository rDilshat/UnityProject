using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class CharacterSelection : MonoBehaviour
{
    public const string SelectedCharacterKey = "SelectedCharacter";
    public const string CurrentLevelKey = "CurrentLevel";

    [SerializeField] private GameObject mainMenu;
    [SerializeField] private GameObject selectionPanel;
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button maleButton;
    [SerializeField] private TMP_Text selectionStatus;
    [SerializeField] private string firstLevelScene = "Level01";

    private bool isLoading;

    public void Open()
    {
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

        isLoading = true;
        AsyncOperation load = SceneManager.LoadSceneAsync(firstLevelScene, LoadSceneMode.Single);
        if (load == null)
        {
            isLoading = false;
            selectionStatus.text = "Trial I could not be loaded.";
            return;
        }

        PlayerPrefs.SetString(SelectedCharacterKey, id);
        PlayerPrefs.SetString(CurrentLevelKey, firstLevelScene);
        PlayerPrefs.Save();
    }
}
