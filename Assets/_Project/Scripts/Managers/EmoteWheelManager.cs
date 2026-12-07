#if UNITY_EDITOR
using UnityEditor;
#endif
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

[System.Serializable]
public class DanceEmoteDefinition
{
    public string emoteName = "Gangnam Style";
    public string animatorStateName = "Gangnam Style";
    public AnimationClip danceClip;
    public Sprite iconSprite;
    public bool loopDance = true;
}

public class EmoteWheelManager : MonoBehaviour
{
    public static EmoteWheelManager Instance;
    public static bool IsWheelOpen { get; private set; } = false;

    [Header("1. Yuvarlak Panel ve Buton Görselleri (Figma'dan Gelen PNG'ler)")]
    public Sprite circularWheelBackgroundSprite;
    public Sprite slotNormalSprite;
    public Sprite slotHoverSprite;

    [Header("2. Yuvarlak Panel Boyut ve Esnek Yerleþim Ayarlarý")]
    public float wheelDiameter = 540f;
    public float buttonOrbitRadius = 186f;
    public float centerCancelDeadzoneRadius = 68f;

    [Header("3. Dans Listesi (Sýnýrsýz Sayýda Ekleyebilirsin)")]
    public List<DanceEmoteDefinition> dances = new List<DanceEmoteDefinition>();

    private RectTransform wheelRoot;
    private TextMeshProUGUI centerTitleText;
    private TextMeshProUGUI centerHintText;

    private readonly List<RectTransform> slotRects = new List<RectTransform>();
    private readonly List<Image> slotBgImages = new List<Image>();
    private readonly List<Image> slotIconImages = new List<Image>();

    private int hoveredIndex = -1;
    private bool emoteTriggeredThisHold = false;

    private static Sprite proceduralWheelRingSprite;
    private static Sprite proceduralSlotCircleSprite;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoSpawnInGameScene()
    {
        if (Instance != null) return;
        if (FindFirstObjectByType<UIManager>() == null && FindFirstObjectByType<GameManager>() == null)
            return;

        GameObject go = new GameObject("EmoteWheelManager");
        go.AddComponent<EmoteWheelManager>();
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        IsWheelOpen = false;
        EnsureDefaultDancesIfEmpty();
        BuildOrRebuildCircularWheelUI();
        SetWheelVisible(false);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            IsWheelOpen = false;
        }
    }

    [ContextMenu("Varsayýlan Tüm Danslarý Listeye Doldur")]
    public void EnsureDefaultDancesIfEmpty()
    {
        if (dances != null && dances.Count >= 10) return;

        dances = new List<DanceEmoteDefinition>
        {
            new DanceEmoteDefinition { emoteName = "Gangnam Style", animatorStateName = "Gangnam Style", loopDance = true },
            new DanceEmoteDefinition { emoteName = "Locking Hip Hop", animatorStateName = "Locking Hip Hop Dance", loopDance = true },
            new DanceEmoteDefinition { emoteName = "Moonwalk", animatorStateName = "Moonwalk", loopDance = true },
            new DanceEmoteDefinition { emoteName = "Swing Dancing", animatorStateName = "Swing Dancing", loopDance = true },
            new DanceEmoteDefinition { emoteName = "Salsa Dancing", animatorStateName = "Salsa Dancing", loopDance = true },
            new DanceEmoteDefinition { emoteName = "Wave Hip Hop", animatorStateName = "Wave Hip Hop Dance", loopDance = true },
            new DanceEmoteDefinition { emoteName = "Silly Dancing", animatorStateName = "Silly Dancing", loopDance = true },
            new DanceEmoteDefinition { emoteName = "Head Spin", animatorStateName = "Head Spin", loopDance = true },
            new DanceEmoteDefinition { emoteName = "Robot Hip Hop", animatorStateName = "Robot Hip Hop Dance", loopDance = true },
            new DanceEmoteDefinition { emoteName = "Samba", animatorStateName = "SambaDancing", loopDance = true }
        };
    }

    private void Update()
    {
        if (UIManager.IsGamePausedOrModalOpen)
        {
            if (IsWheelOpen)
            {
                hoveredIndex = -1;
                SetWheelVisible(false);
            }
            return;
        }

        PlayerStats localPlayer = FindLocalPlayer();
        if (localPlayer == null || localPlayer.IsIncapacitated)
        {
            if (IsWheelOpen)
            {
                hoveredIndex = -1;
                SetWheelVisible(false);
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.T) && !IsWheelOpen)
        {
            hoveredIndex = -1;
            emoteTriggeredThisHold = false;
            BuildOrRebuildCircularWheelUI();
            SetWheelVisible(true);
            AudioManager.PlayUIHover();
        }

        if (IsWheelOpen)
        {
            UpdateRadialHoverFromMouse();
            AnimateSlotScales();

            if (Input.GetMouseButtonDown(0) && hoveredIndex >= 0 && hoveredIndex < dances.Count)
            {
                emoteTriggeredThisHold = true;
                TriggerDanceAtIndex(hoveredIndex);
                SetWheelVisible(false);
                return;
            }
        }

        if (Input.GetKeyUp(KeyCode.T) && IsWheelOpen)
        {
            int chosenIndex = hoveredIndex;
            SetWheelVisible(false);

            if (!emoteTriggeredThisHold && chosenIndex >= 0 && chosenIndex < dances.Count)
            {
                TriggerDanceAtIndex(chosenIndex);
            }
        }
    }

    private void UpdateRadialHoverFromMouse()
    {
        if (wheelRoot == null) return;

        Canvas parentCanvas = wheelRoot.GetComponentInParent<Canvas>();
        Camera uiCam = (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? parentCanvas.worldCamera
            : null;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(wheelRoot, Input.mousePosition, uiCam, out Vector2 localMouse))
            return;

        float distFromCenter = localMouse.magnitude;
        float maxOuterRadius = (wheelDiameter * 0.5f) + 32f;

        if (distFromCenter < centerCancelDeadzoneRadius || distFromCenter > maxOuterRadius || slotRects.Count == 0)
        {
            SetHoveredIndex(-1);
            return;
        }

        int closestIdx = -1;
        float bestDist = float.MaxValue;
        float maxSnapDist = (slotRects[0].sizeDelta.x * 0.72f);

        for (int i = 0; i < slotRects.Count; i++)
        {
            if (slotRects[i] == null) continue;
            float d = Vector2.Distance(localMouse, slotRects[i].anchoredPosition);
            if (d <= maxSnapDist && d < bestDist)
            {
                bestDist = d;
                closestIdx = i;
            }
        }

        SetHoveredIndex(closestIdx);
    }

    private void SetHoveredIndex(int newIndex)
    {
        if (hoveredIndex == newIndex) return;
        hoveredIndex = newIndex;

        if (hoveredIndex >= 0 && hoveredIndex < dances.Count)
        {
            AudioManager.PlayUIHover();
            if (centerTitleText != null)
            {
                LocalizationManager.EnsureFontSupportForText(centerTitleText);
                centerTitleText.text = dances[hoveredIndex].emoteName.ToUpperInvariant();
                centerTitleText.color = new Color(0.28f, 0.92f, 1.0f, 1f);
            }
            if (centerHintText != null)
            {
                centerHintText.text = LocalizationManager.CurrentLanguage == "TR" ? "T'YÝ BIRAK" : "RELEASE T";
            }
        }
        else
        {
            if (centerTitleText != null)
            {
                centerTitleText.text = LocalizationManager.CurrentLanguage == "TR" ? "DANS SEÇ" : "EMOTES";
                centerTitleText.color = new Color(0.75f, 0.82f, 0.90f, 1f);
            }
            if (centerHintText != null)
            {
                centerHintText.text = LocalizationManager.CurrentLanguage == "TR" ? "ÝPTAL" : "CANCEL";
            }
        }
    }

    private void AnimateSlotScales()
    {
        for (int i = 0; i < slotRects.Count; i++)
        {
            if (slotRects[i] == null) continue;
            bool isHovered = (i == hoveredIndex);

            float targetScale = isHovered ? 1.15f : 1.0f;
            slotRects[i].localScale = Vector3.Lerp(slotRects[i].localScale, Vector3.one * targetScale, Time.unscaledDeltaTime * 18f);

            if (i < slotBgImages.Count && slotBgImages[i] != null)
            {
                if (slotHoverSprite != null && slotNormalSprite != null)
                {
                    slotBgImages[i].sprite = isHovered ? slotHoverSprite : slotNormalSprite;
                    slotBgImages[i].color = Color.white;
                }
                else
                {
                    slotBgImages[i].color = isHovered
                        ? new Color(0.22f, 0.88f, 1.00f, 1f)
                        : new Color(0.85f, 0.90f, 0.95f, 0.92f);
                }
            }
        }
    }

    public void TriggerDanceAtIndex(int index)
    {
        if (dances == null || index < 0 || index >= dances.Count) return;

        PlayerStats localPlayer = FindLocalPlayer();
        if (localPlayer == null || localPlayer.IsIncapacitated) return;

        DanceEmoteDefinition chosen = dances[index];
        PlayerMovement pm = localPlayer.GetComponent<PlayerMovement>();
        if (pm != null)
        {
            pm.PlayDanceEmote(chosen.animatorStateName, chosen.danceClip, chosen.loopDance);
        }

        if (NetworkManager.Instance != null && GameSessionManager.Instance != null && GameSessionManager.Instance.isMultiplayer)
        {
            NetworkManager.Instance.BroadcastEmotePlayed(localPlayer.playerSlotIndex, index);
        }
    }

    public void PlayRemotePlayerDance(int slotIndex, int danceIndex)
    {
        if (dances == null || danceIndex < 0 || danceIndex >= dances.Count) return;

        for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
        {
            PlayerStats p = PlayerStats.ActivePlayers[i];
            if (p != null && p.playerSlotIndex == slotIndex && !p.isLocalPlayer)
            {
                PlayerMovement pm = p.GetComponent<PlayerMovement>();
                if (pm != null)
                {
                    DanceEmoteDefinition chosen = dances[danceIndex];
                    pm.PlayDanceEmote(chosen.animatorStateName, chosen.danceClip, chosen.loopDance);
                }
                break;
            }
        }
    }

    private void SetWheelVisible(bool visible)
    {
        IsWheelOpen = visible;
        if (wheelRoot != null)
        {
            wheelRoot.gameObject.SetActive(visible);
            if (visible)
            {
                UIJuiceAnimator.AnimatePanelOpen(wheelRoot.gameObject);
            }
        }

        if (!UIManager.IsGamePausedOrModalOpen)
        {
            Cursor.lockState = visible ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = visible;
        }
    }

    [ContextMenu("Yuvarlak Dans Panelini Sýnýrsýz Esnek Modda Oluþtur")]
    public void BuildOrRebuildCircularWheelUI()
    {
        EnsureDefaultDancesIfEmpty();

        Canvas targetCanvas = FindMainHudCanvas();
        if (targetCanvas == null) return;

        Transform existing = targetCanvas.transform.Find("EmoteWheel_CircularPanel");
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        GameObject rootObj = new GameObject("EmoteWheel_CircularPanel", typeof(RectTransform), typeof(Image));
        rootObj.transform.SetParent(targetCanvas.transform, false);
        wheelRoot = rootObj.GetComponent<RectTransform>();
        wheelRoot.anchorMin = new Vector2(0.5f, 0.5f);
        wheelRoot.anchorMax = new Vector2(0.5f, 0.5f);
        wheelRoot.pivot = new Vector2(0.5f, 0.5f);
        wheelRoot.anchoredPosition = Vector2.zero;
        wheelRoot.sizeDelta = new Vector2(wheelDiameter, wheelDiameter);

        Image wheelBg = rootObj.GetComponent<Image>();
        wheelBg.sprite = circularWheelBackgroundSprite != null ? circularWheelBackgroundSprite : GetOrCreateProceduralWheelSprite();
        wheelBg.color = Color.white;
        wheelBg.raycastTarget = false;

        GameObject centerLabelObj = new GameObject("CenterEmoteTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        centerLabelObj.transform.SetParent(wheelRoot, false);
        RectTransform ctRT = centerLabelObj.GetComponent<RectTransform>();
        ctRT.anchoredPosition = new Vector2(0f, 10f);
        ctRT.sizeDelta = new Vector2(145f, 36f);
        centerTitleText = centerLabelObj.GetComponent<TextMeshProUGUI>();
        LocalizationManager.EnsureFontSupportForText(centerTitleText);
        centerTitleText.fontSize = 15f;
        centerTitleText.fontStyle = FontStyles.Bold;
        centerTitleText.alignment = TextAlignmentOptions.Center;
        centerTitleText.color = new Color(0.75f, 0.82f, 0.90f, 1f);
        centerTitleText.text = "DANS SEÇ";
        centerTitleText.raycastTarget = false;

        GameObject centerHintObj = new GameObject("CenterEmoteHint", typeof(RectTransform), typeof(TextMeshProUGUI));
        centerHintObj.transform.SetParent(wheelRoot, false);
        RectTransform chRT = centerHintObj.GetComponent<RectTransform>();
        chRT.anchoredPosition = new Vector2(0f, -14f);
        chRT.sizeDelta = new Vector2(130f, 24f);
        centerHintText = centerHintObj.GetComponent<TextMeshProUGUI>();
        LocalizationManager.EnsureFontSupportForText(centerHintText);
        centerHintText.fontSize = 11.5f;
        centerHintText.fontStyle = FontStyles.Bold;
        centerHintText.alignment = TextAlignmentOptions.Center;
        centerHintText.color = new Color(0.55f, 0.65f, 0.75f, 0.9f);
        centerHintText.text = "ÝPTAL";
        centerHintText.raycastTarget = false;

        slotRects.Clear();
        slotBgImages.Clear();
        slotIconImages.Clear();

        int count = Mathf.Max(1, dances.Count);
        float angleStep = 360f / count;

        // DANS SAYISI ARTTIKÇA BUTONLARI AKILLICA KÜÇÜLTEN DÝNAMÝK FORMÜL (Sýnýrsýz Sýðdýrma Garantisi)
        float dynamicOrbit = count > 8 ? Mathf.Max(145f, buttonOrbitRadius - ((count - 8) * 4.5f)) : buttonOrbitRadius;
        float btnSize = count > 8 ? Mathf.Clamp(540f / count + 12f, 52f, 88f) : Mathf.Clamp(580f / count, 72f, 102f);

        for (int i = 0; i < count; i++)
        {
            float angleDeg = 90f - (i * angleStep);
            float rad = angleDeg * Mathf.Deg2Rad;
            Vector2 pos = new Vector2(Mathf.Cos(rad) * dynamicOrbit, Mathf.Sin(rad) * dynamicOrbit);

            GameObject slotObj = new GameObject($"EmoteSlot_{i + 1}_{dances[i].emoteName}", typeof(RectTransform), typeof(Image), typeof(Button));
            slotObj.transform.SetParent(wheelRoot, false);
            RectTransform sRT = slotObj.GetComponent<RectTransform>();
            sRT.anchoredPosition = pos;
            sRT.sizeDelta = new Vector2(btnSize, btnSize);

            Image slotBg = slotObj.GetComponent<Image>();
            slotBg.sprite = slotNormalSprite != null ? slotNormalSprite : GetOrCreateProceduralSlotSprite();
            slotBg.color = new Color(0.85f, 0.90f, 0.95f, 0.92f);

            int capturedIdx = i;
            Button btn = slotObj.GetComponent<Button>();
            btn.targetGraphic = slotBg;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                emoteTriggeredThisHold = true;
                TriggerDanceAtIndex(capturedIdx);
                SetWheelVisible(false);
            });

            GameObject iconObj = new GameObject("DanceIcon", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(slotObj.transform, false);
            RectTransform icRT = iconObj.GetComponent<RectTransform>();
            icRT.anchorMin = new Vector2(0.14f, 0.14f);
            icRT.anchorMax = new Vector2(0.86f, 0.86f);
            icRT.offsetMin = Vector2.zero;
            icRT.offsetMax = Vector2.zero;

            Image iconImg = iconObj.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            if (dances[i].iconSprite != null)
            {
                iconImg.sprite = dances[i].iconSprite;
                iconImg.color = Color.white;
            }
            else
            {
                iconImg.color = new Color(1f, 1f, 1f, 0f);
            }

            if (dances[i].iconSprite == null)
            {
                GameObject lblObj = new GameObject("FallbackLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
                lblObj.transform.SetParent(slotObj.transform, false);
                RectTransform lRT = lblObj.GetComponent<RectTransform>();
                lRT.anchorMin = new Vector2(0.08f, 0.08f);
                lRT.anchorMax = new Vector2(0.92f, 0.92f);
                lRT.offsetMin = Vector2.zero;
                lRT.offsetMax = Vector2.zero;

                TextMeshProUGUI lbl = lblObj.GetComponent<TextMeshProUGUI>();
                LocalizationManager.EnsureFontSupportForText(lbl);
                lbl.text = dances[i].emoteName;
                lbl.fontSize = count > 10 ? 9.5f : 12f;
                lbl.fontStyle = FontStyles.Bold;
                lbl.alignment = TextAlignmentOptions.Center;
                lbl.color = Color.white;
                lbl.raycastTarget = false;
            }

            slotRects.Add(sRT);
            slotBgImages.Add(slotBg);
            slotIconImages.Add(iconImg);
        }
    }

    private Canvas FindMainHudCanvas()
    {
        UIManager ui = FindFirstObjectByType<UIManager>();
        if (ui != null)
        {
            Canvas c = ui.GetComponentInParent<Canvas>();
            if (c != null && c.renderMode != RenderMode.WorldSpace) return c;
        }

        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < canvases.Length; i++)
        {
            if (canvases[i] != null && canvases[i].isRootCanvas && canvases[i].renderMode != RenderMode.WorldSpace && !canvases[i].name.Contains("Jackpot"))
                return canvases[i];
        }
        return null;
    }

    private PlayerStats FindLocalPlayer()
    {
        for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
        {
            PlayerStats p = PlayerStats.ActivePlayers[i];
            if (p != null && p.isLocalPlayer) return p;
        }
        return null;
    }

    private static Sprite GetOrCreateProceduralWheelSprite()
    {
        if (proceduralWheelRingSprite != null) return proceduralWheelRingSprite;

        int res = 512;
        Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float center = (res - 1) * 0.5f;
        float outerR = center - 4f;
        float innerR = center * 0.27f;

        Color clear = new Color(0f, 0f, 0f, 0f);
        Color darkSlate = new Color(0.07f, 0.10f, 0.15f, 0.90f);
        Color tealBorder = new Color(0.16f, 0.82f, 0.96f, 0.95f);
        Color darkInk = new Color(0.02f, 0.03f, 0.05f, 1f);

        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                if (d > outerR || d < innerR)
                {
                    tex.SetPixel(x, y, clear);
                }
                else if (d > outerR - 4f || d < innerR + 3f)
                {
                    tex.SetPixel(x, y, darkInk);
                }
                else if (d > outerR - 10f || d < innerR + 8f)
                {
                    tex.SetPixel(x, y, tealBorder);
                }
                else
                {
                    tex.SetPixel(x, y, darkSlate);
                }
            }
        }
        tex.Apply();
        proceduralWheelRingSprite = Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f));
        return proceduralWheelRingSprite;
    }

    private static Sprite GetOrCreateProceduralSlotSprite()
    {
        if (proceduralSlotCircleSprite != null) return proceduralSlotCircleSprite;

        int res = 128;
        Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float center = (res - 1) * 0.5f;
        float outerR = center - 2f;

        Color clear = new Color(0f, 0f, 0f, 0f);
        Color innerBg = new Color(0.11f, 0.16f, 0.23f, 0.96f);
        Color rim = new Color(0.24f, 0.78f, 0.94f, 1f);

        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                if (d > outerR) tex.SetPixel(x, y, clear);
                else if (d > outerR - 5f) tex.SetPixel(x, y, rim);
                else tex.SetPixel(x, y, innerBg);
            }
        }
        tex.Apply();
        proceduralSlotCircleSprite = Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f));
        return proceduralSlotCircleSprite;
    }
}