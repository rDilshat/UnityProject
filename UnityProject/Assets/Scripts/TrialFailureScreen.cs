using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class TrialFailureScreen : MonoBehaviour
{
    [SerializeField] private CanvasGroup display;
    [SerializeField] private CanvasGroup content;
    [SerializeField] private Image artwork;
    [SerializeField] private Sprite maleArtwork;
    [SerializeField] private Sprite femaleArtwork;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button menuButton;

    private const float CurtainDuration = .16f;
    private const float RevealDuration = .22f;
    private const float ArtworkStartScale = .98f;

    private float elapsed;

    public bool IsVisible => gameObject.activeSelf;

    public void Initialize(UnityAction retry, UnityAction menu)
    {
        retryButton.onClick.AddListener(retry);
        menuButton.onClick.AddListener(menu);
        Hide();
    }

    public void Show(bool female)
    {
        artwork.sprite = female ? femaleArtwork : maleArtwork;
        elapsed = 0;
        display.alpha = 0;
        content.alpha = 0;
        content.interactable = false;
        content.blocksRaycasts = false;
        artwork.rectTransform.localScale = new Vector3(ArtworkStartScale, ArtworkStartScale, 1f);
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        EventSystem events = EventSystem.current;
        if (events != null && (events.currentSelectedGameObject == retryButton.gameObject ||
            events.currentSelectedGameObject == menuButton.gameObject))
            events.SetSelectedGameObject(null);

        gameObject.SetActive(false);
    }

    private void Update()
    {
        if (Time.timeScale == 0f || content.interactable)
            return;

        elapsed += Time.unscaledDeltaTime;
        display.alpha = Mathf.SmoothStep(0f, 1f, elapsed / CurtainDuration);
        float reveal = (elapsed - CurtainDuration) / RevealDuration;
        content.alpha = Mathf.SmoothStep(0f, 1f, reveal);
        float scale = Mathf.SmoothStep(ArtworkStartScale, 1f, reveal);
        artwork.rectTransform.localScale = new Vector3(scale, scale, 1f);
        if (reveal >= 1f)
        {
            content.interactable = true;
            content.blocksRaycasts = true;
            EventSystem.current?.SetSelectedGameObject(retryButton.gameObject);
        }
    }
}
