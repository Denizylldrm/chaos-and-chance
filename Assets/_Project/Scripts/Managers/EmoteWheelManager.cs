using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public class DanceEmoteDefinition
{
    public string emoteName;
    public string animatorStateName;
    public AnimationClip danceClip;
    public Sprite iconSprite;
    public bool loopDance;
}

public class EmoteWheelManager : MonoBehaviour
{
    public static EmoteWheelManager Instance { get; private set; }
    public static bool IsWheelOpen { get; private set; }
    public static bool BlocksCameraLook => IsWheelOpen || closedFrame == Time.frameCount;

    private static int closedFrame = -1;

    [SerializeField] private Sprite circularWheelBackgroundSprite;
    [SerializeField] private Sprite slotNormalSprite;
    [SerializeField] private Sprite slotHoverSprite;
    [SerializeField] private List<DanceEmoteDefinition> dances = new();

    private const float WheelDiameter = 540f;
    private const float SlotOrbit = 180f;
    private const float SlotSize = 110f;
    private const float SlotHitRadius = 48f;
    private const float IconSwayDistance = 6f;
    private const float IconSwayPeriod = 1.2f;
    private static readonly Vector2 CenterIconPosition = new(0f, 25f);

    private static readonly Color PreviewColor = new(0.43f, 0.91f, 1f);
    private readonly List<Image> slots = new();
    private RectTransform wheelRoot;
    private Sprite centerBackingSprite;
    private Image centerIcon;
    private TextMeshProUGUI centerTitle;
    private TextMeshProUGUI centerStatus;

    private PlayerMovement playbackOwner;
    private int lastPlayedIndex = -1;
    private int displayedIndex = -1;
    private float swayElapsed;
    private Vector2? openingPointerPosition;
    private bool waitingForPointer;
    private int hoveredIndex = -1;
    private int pressedIndex = -1;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (dances.Count == 0) return;

        BuildWheel();
    }

    private void OnDisable()
    {
        if (Instance != this) return;

        SetWheelVisible(false);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        if (centerBackingSprite != null)
        {
            Destroy(centerBackingSprite.texture);
            Destroy(centerBackingSprite);
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus || Instance != this) return;

        SetWheelVisible(false);
    }

    private void Update()
    {
        if (wheelRoot == null) return;

        if (!IsWheelOpen && !Input.GetKeyDown(KeyCode.T)) return;

        PlayerStats localPlayer = FindLocalPlayer();
        if (UIManager.IsGamePausedOrModalOpen || localPlayer == null || localPlayer.IsIncapacitated)
        {
            SetWheelVisible(false);
            return;
        }

        if (!IsWheelOpen)
        {
            SetWheelVisible(true);
            return;
        }

        PlayerMovement movement = localPlayer.GetComponent<PlayerMovement>();
        UpdatePointer(Input.mousePosition, Input.GetMouseButtonDown(0), Input.GetMouseButtonUp(0));
        if (!IsWheelOpen) return;
        if (!Input.GetKey(KeyCode.T))
        {
            SetWheelVisible(false);
            return;
        }

        RefreshCenter(movement);
    }

    private void UpdatePointer(Vector2 screenPosition, bool pressed, bool released)
    {
        if (waitingForPointer)
        {
            // Use the first position after unlocking, in case Unity restores an old cursor position.
            openingPointerPosition ??= screenPosition;
            if (!pressed && screenPosition == openingPointerPosition.Value) return;
            waitingForPointer = false;
        }

        int newHover = GetSlotAt(screenPosition);
        if (newHover != hoveredIndex)
        {
            hoveredIndex = newHover;
            RefreshSlotSprites();
            if (hoveredIndex >= 0) AudioManager.PlayUIHover();
        }

        if (pressed) pressedIndex = hoveredIndex;
        if (!released) return;

        int clickedIndex = pressedIndex;
        pressedIndex = -1;
        if (clickedIndex < 0 || clickedIndex != hoveredIndex) return;

        SetWheelVisible(false);
        TriggerDanceAtIndex(clickedIndex);
    }

    private int GetSlotAt(Vector2 screenPosition)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(wheelRoot, screenPosition, null, out Vector2 point))
            return -1;

        for (int i = 0; i < slots.Count; i++)
        {
            Vector2 offset = point - slots[i].rectTransform.anchoredPosition;
            if (offset.sqrMagnitude <= SlotHitRadius * SlotHitRadius)
                return i;
        }
        return -1;
    }

    private void RefreshSlotSprites()
    {
        for (int i = 0; i < slots.Count; i++)
            slots[i].sprite = i == hoveredIndex ? slotHoverSprite : slotNormalSprite;
    }

    private void RefreshCenter(PlayerMovement movement)
    {
        int index = hoveredIndex;
        if (index != displayedIndex)
        {
            displayedIndex = index;
            centerIcon.sprite = index >= 0 ? dances[index].iconSprite : null;
            centerIcon.enabled = centerIcon.sprite != null;
            centerTitle.text = index >= 0 ? dances[index].emoteName.ToUpperInvariant() : string.Empty;
            ResetIconSway();
        }

        if (index < 0)
        {
            centerStatus.text = string.Empty;
            return;
        }

        bool playing = index == lastPlayedIndex && movement != null && movement == playbackOwner && movement.IsDancing;
        centerTitle.color = playing ? Color.white : PreviewColor;
        centerStatus.text = playing ? string.Empty : "CLICK TO EQUIP";

        const float radiansPerSecond = 2f * Mathf.PI / IconSwayPeriod;
        float offset = Mathf.Sin(swayElapsed * radiansPerSecond) * IconSwayDistance;
        centerIcon.rectTransform.anchoredPosition = CenterIconPosition + Vector2.right * offset;
        swayElapsed = (swayElapsed + Time.unscaledDeltaTime) % IconSwayPeriod;
    }

    private void ResetIconSway()
    {
        swayElapsed = 0f;
        centerIcon.rectTransform.anchoredPosition = CenterIconPosition;
    }

    public void TriggerDanceAtIndex(int index)
    {
        if (index < 0 || index >= dances.Count) return;

        PlayerStats localPlayer = FindLocalPlayer();
        if (localPlayer == null || localPlayer.IsIncapacitated) return;

        PlayerMovement movement = localPlayer.GetComponent<PlayerMovement>();
        DanceEmoteDefinition chosen = dances[index];
        if (movement == null || !movement.PlayDanceEmote(chosen.animatorStateName, chosen.danceClip, chosen.loopDance))
            return;

        playbackOwner = movement;
        lastPlayedIndex = index;
        AchievementService.RecordEmote(chosen.animatorStateName);

        if (NetworkManager.Instance != null && GameSessionManager.Instance != null && GameSessionManager.Instance.isMultiplayer)
            NetworkManager.Instance.BroadcastEmotePlayed(localPlayer.playerSlotIndex, index);
    }

    public void PlayRemotePlayerDance(int slotIndex, int danceIndex)
    {
        if (danceIndex < 0 || danceIndex >= dances.Count) return;

        foreach (PlayerStats player in PlayerStats.ActivePlayers)
        {
            if (player == null || player.playerSlotIndex != slotIndex || player.isLocalPlayer) continue;

            DanceEmoteDefinition chosen = dances[danceIndex];
            player.GetComponent<PlayerMovement>()?.PlayDanceEmote(chosen.animatorStateName, chosen.danceClip, chosen.loopDance);
            return;
        }
    }

    private void SetWheelVisible(bool visible)
    {
        if (visible == IsWheelOpen) return;

        IsWheelOpen = visible;
        if (!visible) closedFrame = Time.frameCount;
        if (wheelRoot != null) wheelRoot.gameObject.SetActive(visible);
        hoveredIndex = -1;
        pressedIndex = -1;
        openingPointerPosition = null;
        waitingForPointer = visible;
        RefreshSlotSprites();
        RefreshCenter(null);
        ResetIconSway();

        if (visible)
        {
            previousCursorLock = Cursor.lockState;
            previousCursorVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            AudioManager.PlayUIHover();
        }
        else if (!UIManager.IsGamePausedOrModalOpen)
        {
            Cursor.lockState = previousCursorLock;
            Cursor.visible = previousCursorVisible;
        }
    }

    private void BuildWheel()
    {
        GameObject canvasObject = new("Emote Wheel Canvas", typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        GameObject panel = new("Emote Wheel", typeof(RectTransform));
        panel.transform.SetParent(canvasObject.transform, false);
        panel.SetActive(false);
        panel.AddComponent<UIPanelPopAnimator>();
        wheelRoot = panel.GetComponent<RectTransform>();

        centerBackingSprite = CreateCenterBacking();
        AddImage(wheelRoot, "Center Backing", centerBackingSprite, Vector2.zero, Vector2.one * 229f);
        AddImage(wheelRoot, "Wheel Base", circularWheelBackgroundSprite, Vector2.zero, Vector2.one * WheelDiameter);
        centerIcon = AddImage(wheelRoot, "Preview Icon", null, CenterIconPosition, Vector2.one * 89f);
        centerIcon.enabled = false;
        centerTitle = AddCenterText(wheelRoot, "Emote Name", -36f, 26f);
        centerStatus = AddCenterText(wheelRoot, "Emote Status", -62f, 13f);
        centerStatus.color = new Color(0.63f, 0.80f, 0.88f);

        for (int i = 0; i < dances.Count; i++)
        {
            float angle = Mathf.PI / 2f - i * (2f * Mathf.PI / dances.Count);
            Vector2 position = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * SlotOrbit;
            DanceEmoteDefinition dance = dances[i];
            Image slot = AddImage(wheelRoot, dance.emoteName, slotNormalSprite, position, Vector2.one * SlotSize);
            AddImage(slot.transform, "Dance Icon", dance.iconSprite, Vector2.zero, Vector2.one * 60f);
            slots.Add(slot);
        }
    }

    private static TextMeshProUGUI AddCenterText(Transform parent, string objectName, float y, float fontSize)
    {
        GameObject label = new(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(parent, false);
        RectTransform rect = label.GetComponent<RectTransform>();
        rect.anchoredPosition = new Vector2(0f, y);
        rect.sizeDelta = new Vector2(170f, 26f);

        TextMeshProUGUI text = label.GetComponent<TextMeshProUGUI>();
        LocalizationManager.EnsureFontSupportForText(text);
        text.alignment = TextAlignmentOptions.Center;
        text.fontStyle = FontStyles.Bold;
        text.fontSize = fontSize;
        text.enableAutoSizing = true;
        text.fontSizeMin = fontSize * 0.68f;
        text.fontSizeMax = fontSize;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }

    private static Image AddImage(Transform parent, string objectName, Sprite sprite, Vector2 position, Vector2 size)
    {
        GameObject child = new(objectName, typeof(RectTransform), typeof(Image));
        child.transform.SetParent(parent, false);
        Image image = child.GetComponent<Image>();
        image.rectTransform.anchoredPosition = position;
        image.rectTransform.sizeDelta = size;
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    // The supplied wheel art leaves the center transparent.
    private static Sprite CreateCenterBacking()
    {
        const int size = 128;
        const float radius = (size - 1) * 0.5f;
        Texture2D texture = new(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = new Vector2(x - radius, y - radius).magnitude;
                pixels[y * size + x] = new Color(0.035f, 0.06f, 0.09f, Mathf.Clamp01(radius - distance));
            }
        }
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f);
    }

    private static PlayerStats FindLocalPlayer()
    {
        foreach (PlayerStats player in PlayerStats.ActivePlayers)
        {
            if (player != null && player.isLocalPlayer) return player;
        }
        return null;
    }
}
