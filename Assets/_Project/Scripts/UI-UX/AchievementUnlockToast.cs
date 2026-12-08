using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class AchievementUnlockToast : MonoBehaviour
{
    private const float Height = 132f;
    private const float HoldSeconds = 3.5f;
    private static readonly Vector2 ShownPosition = new(16f, 10f);
    private static readonly Vector2 HiddenPosition = new(16f, -Height);

    private readonly Queue<AchievementDefinition> pending = new();
    private AchievementDefinition current;
    private Coroutine presentation;
    private RectTransform card;
    private CanvasGroup visibility;
    private Image icon;
    private TMP_Text header;
    private TMP_Text title;
    private TMP_Text description;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        var root = new GameObject("Achievement Unlock Toast", typeof(RectTransform));
        DontDestroyOnLoad(root);
        root.AddComponent<AchievementUnlockToast>();
    }

    private void Awake()
    {
        AchievementService.Unlocked += Enqueue;
        LocalizationManager.OnLanguageChanged += RefreshText;
    }

    private void OnDestroy()
    {
        AchievementService.Unlocked -= Enqueue;
        LocalizationManager.OnLanguageChanged -= RefreshText;
    }

    private void Enqueue(AchievementDefinition definition)
    {
        pending.Enqueue(definition);
        if (presentation == null)
            presentation = StartCoroutine(ShowPending());
    }

    private IEnumerator ShowPending()
    {
        // Start on the next frame so the unlock and its scene can finish updating.
        yield return null;
        if (card == null) BuildCanvas();

        while (pending.Count > 0)
        {
            current = pending.Dequeue();
            icon.sprite = current.Icon;
            icon.enabled = icon.sprite != null;
            RefreshText();
            card.anchoredPosition = HiddenPosition;
            visibility.alpha = 0f;
            card.gameObject.SetActive(true);
            AudioManager.PlayAchievementUnlock(AchievementService.Catalog.UnlockSound);

            yield return Slide(HiddenPosition, ShownPosition, 0f, 1f, 0.34f);
            yield return new WaitForSecondsRealtime(HoldSeconds);
            yield return Slide(ShownPosition, HiddenPosition, 1f, 0f, 0.28f);

            card.gameObject.SetActive(false);
            current = null;
        }

        presentation = null;
    }

    private IEnumerator Slide(Vector2 from, Vector2 to, float startAlpha, float endAlpha, float duration)
    {
        float startTime = Time.unscaledTime;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float fraction = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            card.anchoredPosition = Vector2.LerpUnclamped(from, to, fraction);
            visibility.alpha = Mathf.LerpUnclamped(startAlpha, endAlpha, fraction);
            yield return null;
            elapsed = Time.unscaledTime - startTime;
        }

        card.anchoredPosition = to;
        visibility.alpha = endAlpha;
    }

    private void BuildCanvas()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        card = CreateRect(transform, "Card", HiddenPosition, new Vector2(448f, Height));
        card.gameObject.SetActive(false);
        visibility = card.gameObject.AddComponent<CanvasGroup>();
        visibility.blocksRaycasts = false;
        visibility.interactable = false;

        var background = card.gameObject.AddComponent<Image>();
        background.sprite = AchievementService.Catalog.UnlockToastBackground;
        background.raycastTarget = false;

        RectTransform iconRect = CreateRect(card, "Achievement Icon", new Vector2(37f, 43f), new Vector2(61f, 61f));
        icon = iconRect.gameObject.AddComponent<Image>();
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        header = CreateLabel("Unlock Header", new Vector2(134f, 87f), new Vector2(286f, 22f), 16f, 12f,
            new Color(1f, 0.89f, 0.62f), TextWrappingModes.NoWrap);
        title = CreateLabel("Achievement Title", new Vector2(118f, 60f), new Vector2(302f, 29f), 24f, 15f,
            Color.white, TextWrappingModes.NoWrap);
        description = CreateLabel("Achievement Description", new Vector2(118f, 25f), new Vector2(302f, 36f), 17f, 12f,
            new Color(0.84f, 0.89f, 0.95f), TextWrappingModes.Normal);
    }

    private TMP_Text CreateLabel(string name, Vector2 position, Vector2 size, float fontSize, float minimumFontSize,
        Color color, TextWrappingModes wrapping)
    {
        RectTransform rect = CreateRect(card, name, position, size);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.fontSize = fontSize;
        label.fontSizeMax = fontSize;
        label.fontSizeMin = minimumFontSize;
        label.enableAutoSizing = true;
        label.textWrappingMode = wrapping;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.color = color;
        label.raycastTarget = false;
        LocalizationManager.EnsureFontSupportForText(label);
        return label;
    }

    private static RectTransform CreateRect(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private void RefreshText()
    {
        if (current == null) return;

        header.text = LocalizationManager.Get("ACH_UI_UNLOCK_TOAST");
        title.text = current.Title;
        description.text = current.Description;
    }
}
