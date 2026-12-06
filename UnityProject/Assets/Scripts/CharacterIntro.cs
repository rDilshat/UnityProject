using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class CharacterIntro : MonoBehaviour
{
    internal enum FrameMotion
    {
        None,
        FinalArtwork,
        Credits
    }

    [Serializable]
    internal struct Frame
    {
        public Sprite artwork;
        [TextArea] public string caption;
        public FrameMotion motion;
    }

    private const float FadeDuration = 0.35f;
    private static readonly Color Ivory = new Color32(244, 227, 215, 255);

    private Frame[] frames;
    private Action onFinished;
    private string finishLabel;
    private int frameIndex;
    private CanvasGroup content;
    private Image artwork;
    private TextMeshProUGUI caption;
    private Button nextButton;
    private TextMeshProUGUI nextLabel;

    internal static CharacterIntro Show(Transform canvas, Frame[] frames, TMP_FontAsset font, Sprite buttonSprite,
        Action onFinished, string panelName = "IntroPanel", string finishLabel = "Begin Trial")
    {
        RectTransform panel = AddRect(canvas, panelName, Vector2.zero, Vector2.one);
        var intro = panel.gameObject.AddComponent<CharacterIntro>();
        intro.frames = frames;
        intro.onFinished = onFinished;
        intro.finishLabel = finishLabel;
        intro.Build(font, buttonSprite);
        intro.ShowFrame();
        intro.StartCoroutine(intro.FadeIn());
        return intro;
    }

    private void Build(TMP_FontAsset font, Sprite buttonSprite)
    {
        Image backdrop = gameObject.AddComponent<Image>();
        backdrop.color = Color.black;

        RectTransform foreground = AddRect(transform, "Content", Vector2.zero, Vector2.one);
        content = foreground.gameObject.AddComponent<CanvasGroup>();
        content.alpha = 0f;

        artwork = AddRect(foreground, "Artwork", new Vector2(.08f, .25f), new Vector2(.92f, .93f))
            .gameObject.AddComponent<Image>();
        artwork.preserveAspect = true;
        artwork.raycastTarget = false;

        RectTransform captionArea = AddRect(foreground, "Caption", new Vector2(.12f, .11f), new Vector2(.88f, .24f));
        caption = AddLabel(captionArea, font, 38, Ivory);

        Vector2 buttonAnchor = new Vector2(.5f, .065f);
        RectTransform buttonArea = AddRect(foreground, "Next", buttonAnchor, buttonAnchor);
        buttonArea.sizeDelta = new Vector2(258, 60);
        Image buttonImage = buttonArea.gameObject.AddComponent<Image>();
        buttonImage.sprite = buttonSprite;
        buttonImage.type = Image.Type.Sliced;
        nextButton = buttonArea.gameObject.AddComponent<Button>();
        nextButton.targetGraphic = buttonImage;
        nextButton.navigation = new Navigation { mode = Navigation.Mode.Explicit };
        nextButton.interactable = false;
        nextButton.onClick.AddListener(Advance);

        RectTransform labelArea = AddRect(buttonArea, "Label", Vector2.zero, Vector2.one);
        nextLabel = AddLabel(labelArea, font, 30, new Color32(34, 23, 38, 255));
    }

    private void ShowFrame()
    {
        Frame frame = frames[frameIndex];
        bool hasArtwork = frame.artwork != null;
        bool hasCaption = !string.IsNullOrEmpty(frame.caption);
        artwork.enabled = hasArtwork;
        artwork.sprite = frame.artwork;
        artwork.rectTransform.anchorMin = new Vector2(.08f, hasCaption ? .25f : .12f);
        caption.rectTransform.anchorMax = new Vector2(.88f, hasArtwork ? .24f : .9f);
        caption.text = frame.caption;
        nextLabel.text = frameIndex == frames.Length - 1 ? finishLabel : "Next";
    }

    private void Advance()
    {
        if (!nextButton.interactable)
            return;

        GameAudio.PlayMenuClick();
        nextButton.interactable = false;
        if (frameIndex < frames.Length - 1)
        {
            StartCoroutine(TransitionToNextFrame());
            return;
        }

        StartCoroutine(FadeOut());
    }

    private IEnumerator TransitionToNextFrame()
    {
        yield return AnimateFrame(1f, 0f, .15f);
        frameIndex++;
        ShowFrame();

        FrameMotion motion = frames[frameIndex].motion;
        float entranceDuration = motion == FrameMotion.None ? .25f : .75f;
        yield return AnimateFrame(0f, 1f, entranceDuration, motion);
        EnableNextButton();
    }

    private IEnumerator AnimateFrame(float startAlpha, float endAlpha, float duration, FrameMotion motion = FrameMotion.None)
    {
        RectTransform captionRect = caption.rectTransform;
        float elapsed = 0f;
        while (true)
        {
            float progress = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            float alpha = Mathf.Lerp(startAlpha, endAlpha, progress);
            artwork.color = new Color(1f, 1f, 1f, alpha);
            caption.alpha = alpha;
            if (motion == FrameMotion.FinalArtwork)
                artwork.rectTransform.localScale = Vector3.one * Mathf.Lerp(.96f, 1f, progress);
            if (motion == FrameMotion.Credits)
                captionRect.anchoredPosition = Vector2.up * Mathf.Lerp(-42f, 0f, progress);

            if (elapsed >= duration)
                break;
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }
    }

    private IEnumerator FadeIn()
    {
        yield return FadeTo(1f);
        EnableNextButton();
    }

    private void EnableNextButton()
    {
        nextButton.interactable = true;
        nextButton.Select();
    }

    private IEnumerator FadeOut()
    {
        yield return FadeTo(0f);
        onFinished();
    }

    private IEnumerator FadeTo(float targetAlpha)
    {
        float startAlpha = content.alpha;
        for (float elapsed = 0f; elapsed < FadeDuration; elapsed += Time.unscaledDeltaTime)
        {
            content.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / FadeDuration);
            yield return null;
        }
        content.alpha = targetAlpha;
    }

    private void LateUpdate()
    {
        if (nextButton.interactable && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
            nextButton.Select();
    }

    private static RectTransform AddRect(Transform parent, string name, Vector2 min, Vector2 max)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static TextMeshProUGUI AddLabel(RectTransform rect, TMP_FontAsset font, float size, Color color)
    {
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }
}
