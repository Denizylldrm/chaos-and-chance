#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[DefaultExecutionOrder(-500)]
public class ChaosChanceUIThemeInstaller : MonoBehaviour
{
    public static ChaosChanceUIThemeInstaller Instance;

    [Header("Otomatik Kurulum Klasörü")]
    public string uiAssetFolderPath = "Assets/_Project/Assets/UI-UX";

    [Header("1. Lobi Oyuncu Kartı ve Karakter Seçim Çerçevesi Boyutları")]
    [Tooltip("Lobi sol taraftaki Player 1..4 kartlarının boyutu (Senin koyduğun YER asla değiştirilmez!)")]
    public Vector2 lobbyPlayerCardSize = new Vector2(204f, 222f);
    [Tooltip("Lobi sağ taraftaki 7 karakter seçim çerçevesinin boyutu (Daha büyük: 154x154)")]
    public Vector2 lobbyCharacterGridButtonSize = new Vector2(154f, 154f);

    [Header("2. Minimap ve Büyük Harita (M Tuşu) Çerçeve Kalınlık Ayarları")]
    [Tooltip("Minimap taş çerçevesinin dışa taşma payı (Piksel)")]
    public float minimapFrameBorderPadding = 26f;
    [Tooltip("M tuşu Büyük Harita taş/demir çerçevesinin dışa taşma payı (Piksel)")]
    public float fullMapFrameBorderPadding = 38f;

    [Header("3. Para Birimi İkonları (Altınım, Ortak Kasa, Kalıcı Ruh)")]
    public Sprite personalGoldIcon; // ChaosAndChance_Icon_Altinim_512
    public Sprite sharedVaultIcon;  // ChaosAndChance_Icon_OrtakKasa_512
    public Sprite soulCurrencyIcon; // Yeni tasarlatacağın Ruh ikonu (Boşsa prosedürel kristal ruh ikonu kullanır)

    [Header("4. Özel Can Barı & Kombo (Kill Streak) Görselleri (İsteğe Bağlı)")]
    [Tooltip("Yeni tasarlatacağın Can Barı Dış Yuvası (Boşsa mevcut yuvayı kusursuz hizalar)")]
    public Sprite customHealthBarTrack;
    [Tooltip("Yeni tasarlatacağın Can Barı İç Dolumu (Boşsa parlak fasetli bar kullanır)")]
    public Sprite customHealthBarFill;
    [Tooltip("Yeni tasarlatacağın Kombo Arka Plan Plakası")]
    public Sprite customComboPlaque;
    [Tooltip("Yeni tasarlatacağın Kombo Geri Sayım Barı Dolumu")]
    public Sprite customComboBarFill;

    [Header("Large Main Menu Buttons (340x76)")]
    public Sprite btnLargeTealNormal;
    public Sprite btnLargeTealHover;
    public Sprite btnLargeTealPressed;
    public Sprite btnLargeSlateNormal;
    public Sprite btnLargeSlateHover;
    public Sprite btnLargeSlatePressed;
    public Sprite btnLargeCrimsonNormal;
    public Sprite btnLargeCrimsonHover;
    public Sprite btnLargeCrimsonPressed;

    [Header("Medium Action Buttons (220x58)")]
    public Sprite btnMedTealNormal;
    public Sprite btnMedTealHover;
    public Sprite btnMedTealPressed;
    public Sprite btnMedSlateNormal;
    public Sprite btnMedSlateHover;
    public Sprite btnMedSlatePressed;
    public Sprite btnMedCrimsonNormal;
    public Sprite btnMedCrimsonHover;
    public Sprite btnMedCrimsonPressed;

    [Header("Small Arrow / Icon Buttons (56x56)")]
    public Sprite btnSmallTealNormal;
    public Sprite btnSmallTealHover;
    public Sprite btnSmallTealPressed;
    public Sprite btnSmallSlateNormal;
    public Sprite btnSmallSlateHover;
    public Sprite btnSmallSlatePressed;
    public Sprite btnSmallCrimsonNormal;
    public Sprite btnSmallCrimsonHover;
    public Sprite btnSmallCrimsonPressed;

    [Header("Slider & Settings Modal Kit (1020x760)")]
    public Sprite settingsPanelWithPlaque;
    public Sprite settingsPanelFrameOnly;
    public Sprite headerPlaqueGems;
    public Sprite optionRowBar;
    public Sprite sliderTrackEmpty;
    public Sprite sliderTrackFilled;
    public Sprite sliderFillBarTeal;
    public Sprite sliderThumbGold;
    public Sprite sliderThumbIron;

    [Header("TAB Score & Stats Board Kit (1280x720)")]
    public Sprite scoreBoardFrame;
    public Sprite playerCardNormal;
    public Sprite playerCardReady;
    public Sprite portraitFrameNormal;
    public Sprite portraitFrameReady;
    public Sprite nameBannerNormal;
    public Sprite nameBannerReady;
    public Sprite killCounterPlaque;
    public Sprite statsHeaderBanner;
    public Sprite statsTablet15Rows;

    private MainMenuController cachedMenuCtrl;
    private UIManager cachedUIManager;
    private MapManager cachedMapManager;

    private static Sprite proceduralKillSkullSprite;
    private static Sprite cachedHollowMinimapFrameSprite;
    private static Sprite cachedHollowFullMapFrameSprite;
    private static Sprite cachedBeveledBarFillSprite;
    private static readonly Dictionary<Sprite, Sprite> transparentPortraitCache = new Dictionary<Sprite, Sprite>();
    private static readonly Dictionary<CharacterData, Sprite> lobbyCharacterPortraitCache = new Dictionary<CharacterData, Sprite>();

    private readonly TextMeshProUGUI[] tabRowLeftTexts = new TextMeshProUGUI[15];
    private readonly TextMeshProUGUI[] tabRowRightLevelTexts = new TextMeshProUGUI[15];

    private bool inGameTabLayoutInitialized = false;
    private bool inGameHudLayoutInitialized = false;
    private bool inGameMapFramesInitialized = false;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            if (Application.isPlaying && transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }
        }
        else if (Instance != this)
        {
            // Eğer önceki sahneden gelen Instance'da yeni ikonlar doluysa ve bu sahnedekinde boşsa, dolu olanları kopyala!
            CopyMissingSpritesFrom(Instance);
            Instance = this;
        }

        if (Application.isPlaying)
        {
            GameSettingsManager.OnSettingsChanged = null;
        }
        DisableLegacyOverriders();
        SanitizeSceneAnimatorsToPreventWarnings();
    }

    private void CopyMissingSpritesFrom(ChaosChanceUIThemeInstaller other)
    {
        if (other == null) return;
        if (personalGoldIcon == null) personalGoldIcon = other.personalGoldIcon;
        if (sharedVaultIcon == null) sharedVaultIcon = other.sharedVaultIcon;
        if (soulCurrencyIcon == null) soulCurrencyIcon = other.soulCurrencyIcon;
        if (customHealthBarTrack == null) customHealthBarTrack = other.customHealthBarTrack;
        if (customHealthBarFill == null) customHealthBarFill = other.customHealthBarFill;
        if (customComboPlaque == null) customComboPlaque = other.customComboPlaque;
        if (customComboBarFill == null) customComboBarFill = other.customComboBarFill;
    }

    private void OnEnable()
    {
        Instance = this;
        GameSettingsManager.OnSettingsChanged -= SkinActiveSettingsPanels;
        GameSettingsManager.OnSettingsChanged += SkinActiveSettingsPanels;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        GameSettingsManager.OnSettingsChanged -= SkinActiveSettingsPanels;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        DisableLegacyOverriders();
        SanitizeSceneAnimatorsToPreventWarnings();
        ApplyCompleteThemeToCurrentScene(false);
    }

    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        inGameTabLayoutInitialized = false;
        inGameHudLayoutInitialized = false;
        inGameMapFramesInitialized = false;
        cachedMenuCtrl = null;
        cachedUIManager = null;
        cachedMapManager = null;
        ApplyCompleteThemeToCurrentScene(false);
    }

    private void LateUpdate()
    {
        if (!Application.isPlaying) return;

        DisableLegacyOverriders();

        if (cachedMenuCtrl == null) cachedMenuCtrl = FindFirstObjectByType<MainMenuController>();
        if (cachedUIManager == null) cachedUIManager = FindFirstObjectByType<UIManager>();
        if (cachedMapManager == null) cachedMapManager = FindFirstObjectByType<MapManager>();

        if (cachedMenuCtrl != null)
        {
            EnforceMainMenuLiveStates(cachedMenuCtrl);
        }

        if (cachedUIManager != null)
        {
            EnforceInGameLiveStates(cachedUIManager);
        }

        if (cachedMapManager != null && !inGameMapFramesInitialized)
        {
            SkinMinimapAndFullMapFrames(cachedMapManager);
            inGameMapFramesInitialized = true;
        }
    }

    private void SanitizeSceneAnimatorsToPreventWarnings()
    {
        Animator[] anims = FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Animator a in anims)
        {
            if (a == null) continue;
            a.logWarnings = false;
        }
    }

    private void DisableLegacyOverriders()
    {
        Menu3DBackgroundDiorama diorama = FindFirstObjectByType<Menu3DBackgroundDiorama>();
        if (diorama != null)
        {
            diorama.styleAllButtonsLikeSettings = false;
        }

        if (cachedMenuCtrl != null)
        {
            cachedMenuCtrl.tintSelectedCapacityButtons = false;
        }
    }

    private void Make3DCharacterStudioBackgroundTransparent(MainMenuController menu)
    {
        GameObject studioObj = GameObject.Find("3D_CharacterPreviewStudio");
        if (studioObj != null)
        {
            Camera[] cams = studioObj.GetComponentsInChildren<Camera>(true);
            foreach (Camera cam in cams)
            {
                if (cam == null) continue;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            }
        }

        if (menu != null && menu.preview3DRawImage != null)
        {
            RemoveLegacyOutline(menu.preview3DRawImage.gameObject);
            menu.preview3DRawImage.color = Color.white;
            SafeHideLegacyChild(menu.preview3DRawImage.transform, "Preview3D_StoneFrame");
        }
    }

    public void SkinMinimapAndFullMapFrames(MapManager mapMgr = null)
    {
        if (mapMgr == null) mapMgr = FindFirstObjectByType<MapManager>();
        if (mapMgr == null) return;

        RectTransform minimapMaskRT = GetPrivateField<RectTransform>(mapMgr, "minimapMaskRect");
        RectTransform fullMapRT = GetPrivateField<RectTransform>(mapMgr, "fullMapRect");

        if (minimapMaskRT != null && portraitFrameNormal != null)
        {
            Sprite hollowMiniSpr = GetOrCreateHollowFrameSprite(
                portraitFrameNormal,
                ref cachedHollowMinimapFrameSprite,
                0.205f, 0.795f, 0.215f, 0.795f
            );
            AttachNonClippingMapFrame(minimapMaskRT, "Minimap_ChaosStoneFrame", hollowMiniSpr, minimapFrameBorderPadding);
        }

        Sprite fullSourceSpr = settingsPanelFrameOnly != null ? settingsPanelFrameOnly : portraitFrameReady;
        if (fullMapRT != null && fullSourceSpr != null)
        {
            float cutMin = (fullSourceSpr == settingsPanelFrameOnly) ? 0.055f : 0.205f;
            float cutMax = (fullSourceSpr == settingsPanelFrameOnly) ? 0.945f : 0.795f;

            Sprite hollowFullSpr = GetOrCreateHollowFrameSprite(
                fullSourceSpr,
                ref cachedHollowFullMapFrameSprite,
                cutMin, cutMax, cutMin, cutMax
            );
            AttachNonClippingMapFrame(fullMapRT, "FullMap_ChaosStoneFrame", hollowFullSpr, fullMapFrameBorderPadding);
        }
    }

    private void AttachNonClippingMapFrame(RectTransform targetMapRect, string frameObjName, Sprite hollowFrameSprite, float borderExpandPixels)
    {
        if (targetMapRect == null || hollowFrameSprite == null) return;

        Transform existing = targetMapRect.Find(frameObjName);
        RectTransform frameRT;
        Image frameImg;

        if (existing == null)
        {
            GameObject fObj = new GameObject(frameObjName, typeof(RectTransform), typeof(Image));
            fObj.transform.SetParent(targetMapRect, false);
            frameRT = fObj.GetComponent<RectTransform>();
            frameImg = fObj.GetComponent<Image>();

            frameRT.anchorMin = Vector2.zero;
            frameRT.anchorMax = Vector2.one;
            frameRT.offsetMin = new Vector2(-borderExpandPixels, -borderExpandPixels);
            frameRT.offsetMax = new Vector2(borderExpandPixels, borderExpandPixels);
        }
        else
        {
            frameRT = existing.GetComponent<RectTransform>();
            frameImg = existing.GetComponent<Image>();
        }

        if (frameImg != null)
        {
            frameImg.sprite = hollowFrameSprite;
            frameImg.color = Color.white;
            frameImg.raycastTarget = false;
            frameImg.maskable = false;
        }

        frameRT.SetAsLastSibling();
    }

    private static Sprite GetOrCreateHollowFrameSprite(Sprite sourceSprite, ref Sprite cacheField, float minX, float maxX, float minY, float maxY)
    {
        if (cacheField != null) return cacheField;
        if (sourceSprite == null || sourceSprite.texture == null || !sourceSprite.texture.isReadable)
            return sourceSprite;

        Texture2D src = sourceSprite.texture;
        int w = src.width;
        int h = src.height;
        Color[] pixels = src.GetPixels();

        int x0 = Mathf.RoundToInt(w * minX);
        int x1 = Mathf.RoundToInt(w * maxX);
        int y0 = Mathf.RoundToInt(h * minY);
        int y1 = Mathf.RoundToInt(h * maxY);
        int innerStroke = Mathf.Max(3, Mathf.RoundToInt(w * 0.008f));

        Color strokeCol = new Color(0.05f, 0.06f, 0.08f, 0.96f);

        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                bool isInnerBezel = (x - x0 < innerStroke) || (x1 - x < innerStroke) ||
                                    (y - y0 < innerStroke) || (y1 - y < innerStroke);
                pixels[y * w + x] = isInnerBezel ? strokeCol : new Color(0f, 0f, 0f, 0f);
            }
        }

        Texture2D newTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        newTex.filterMode = FilterMode.Bilinear;
        newTex.wrapMode = TextureWrapMode.Clamp;
        newTex.SetPixels(pixels);
        newTex.Apply();

        cacheField = Sprite.Create(newTex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        cacheField.name = sourceSprite.name + "_HollowMapFrame";
        return cacheField;
    }

    private T GetPrivateField<T>(object target, string fieldName) where T : class
    {
        if (target == null) return null;
        var fld = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        return fld != null ? fld.GetValue(target) as T : null;
    }

    public static Sprite GetOrCreateTransparentPortrait(Sprite sourceSprite)
    {
        if (sourceSprite == null) return null;
        if (transparentPortraitCache.TryGetValue(sourceSprite, out Sprite cached) && cached != null)
            return cached;

        Texture2D srcTex = sourceSprite.texture;
        if (srcTex == null || !srcTex.isReadable)
        {
            transparentPortraitCache[sourceSprite] = sourceSprite;
            return sourceSprite;
        }

        int w = srcTex.width;
        int h = srcTex.height;
        Color[] pixels = srcTex.GetPixels();

        Color c0 = pixels[0];
        Color c1 = pixels[w - 1];
        Color c2 = pixels[(h - 1) * w];
        Color c3 = pixels[(h - 1) * w + (w - 1)];
        Color bgCol = (c0 + c1 + c2 + c3) * 0.25f;

        if (bgCol.a < 0.05f)
        {
            transparentPortraitCache[sourceSprite] = sourceSprite;
            return sourceSprite;
        }

        bool[] isBg = new bool[w * h];
        Queue<int> queue = new Queue<int>(w * 4);
        float strictThreshold = 0.085f;

        bool IsCloseToBg(Color c)
        {
            float dr = c.r - bgCol.r;
            float dg = c.g - bgCol.g;
            float db = c.b - bgCol.b;
            return Mathf.Sqrt(dr * dr + dg * dg + db * db) < strictThreshold;
        }

        for (int x = 0; x < w; x++)
        {
            int topIdx = (h - 1) * w + x;
            int botIdx = x;
            if (IsCloseToBg(pixels[topIdx])) { isBg[topIdx] = true; queue.Enqueue(topIdx); }
            if (IsCloseToBg(pixels[botIdx])) { isBg[botIdx] = true; queue.Enqueue(botIdx); }
        }
        for (int y = 0; y < h; y++)
        {
            int leftIdx = y * w;
            int rightIdx = y * w + (w - 1);
            if (!isBg[leftIdx] && IsCloseToBg(pixels[leftIdx])) { isBg[leftIdx] = true; queue.Enqueue(leftIdx); }
            if (!isBg[rightIdx] && IsCloseToBg(pixels[rightIdx])) { isBg[rightIdx] = true; queue.Enqueue(rightIdx); }
        }

        int[] dx = { -1, 1, 0, 0 };
        int[] dy = { 0, 0, -1, 1 };

        while (queue.Count > 0)
        {
            int idx = queue.Dequeue();
            int cx = idx % w;
            int cy = idx / w;

            for (int d = 0; d < 4; d++)
            {
                int nx = cx + dx[d];
                int ny = cy + dy[d];
                if (nx < 0 || nx >= w || ny < 0 || ny >= h) continue;
                int nIdx = ny * w + nx;
                if (!isBg[nIdx] && IsCloseToBg(pixels[nIdx]))
                {
                    isBg[nIdx] = true;
                    queue.Enqueue(nIdx);
                }
            }
        }

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                if (isBg[i])
                {
                    pixels[i] = new Color(0f, 0f, 0f, 0f);
                }
                else
                {
                    int bgNeighbors = 0;
                    if (x > 0 && isBg[i - 1]) bgNeighbors++;
                    if (x < w - 1 && isBg[i + 1]) bgNeighbors++;
                    if (y > 0 && isBg[i - w]) bgNeighbors++;
                    if (y < h - 1 && isBg[i + w]) bgNeighbors++;

                    if (bgNeighbors > 0)
                    {
                        Color p = pixels[i];
                        float dist = Vector3.Distance(new Vector3(p.r, p.g, p.b), new Vector3(bgCol.r, bgCol.g, bgCol.b));
                        p.a = Mathf.Clamp01(dist / (strictThreshold * 1.35f));
                        pixels[i] = p;
                    }
                    else
                    {
                        pixels[i].a = 1f;
                    }
                }
            }
        }

        Texture2D newTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        newTex.filterMode = FilterMode.Bilinear;
        newTex.wrapMode = TextureWrapMode.Clamp;
        newTex.SetPixels(pixels);
        newTex.Apply();

        Sprite transparentSpr = Sprite.Create(newTex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        transparentSpr.name = sourceSprite.name + "_Transparent";
        transparentPortraitCache[sourceSprite] = transparentSpr;
        return transparentSpr;
    }

    public void ApplyCompleteThemeToCurrentScene(bool resetInitialLayouts = false)
    {
        // Senin sahnede elinle yaptığın hiçbir boyutu veya konumu ezmemesi için her zaman false zorluyoruz!
        resetInitialLayouts = false;
        inGameTabLayoutInitialized = true;
        inGameHudLayoutInitialized = true;

        DisableLegacyOverriders();

        cachedMenuCtrl = FindFirstObjectByType<MainMenuController>();
        cachedUIManager = FindFirstObjectByType<UIManager>();
        cachedMapManager = FindFirstObjectByType<MapManager>();

        if (cachedMenuCtrl != null)
        {
            if (soulCurrencyIcon != null) cachedMenuCtrl.customSoulIconSprite = soulCurrencyIcon;
            SkinMainMenuAndLobby(cachedMenuCtrl, false);
        }

        if (cachedUIManager != null)
        {
            if (personalGoldIcon != null) cachedUIManager.personalGoldIconSprite = personalGoldIcon;
            if (sharedVaultIcon != null) cachedUIManager.sharedVaultIconSprite = sharedVaultIcon;
            SkinInGameHUDAndModals(cachedUIManager, false);
        }

        if (cachedMapManager != null)
        {
            SkinMinimapAndFullMapFrames(cachedMapManager);
            inGameMapFramesInitialized = true;
        }

        SkinActiveSettingsPanels();
    }

    private void SkinMainMenuAndLobby(MainMenuController menu, bool applyDefaultSizes)
    {
        if (menu == null) return;

        Make3DCharacterStudioBackgroundTransparent(menu);

        if (menu.mainPanel != null)
        {
            List<Button> mainBtns = new List<Button>();
            for (int i = 0; i < menu.mainPanel.transform.childCount; i++)
            {
                Transform ch = menu.mainPanel.transform.GetChild(i);
                if (ch == null) continue;

                if (ch.GetComponent<UISpriteSheetAnimator>() != null ||
                    ch.GetComponentInChildren<UISpriteSheetAnimator>(true) != null)
                {
                    continue;
                }

                Button b = ch.GetComponent<Button>();
                if (b != null)
                {
                    mainBtns.Add(b);
                }
            }

            for (int i = 0; i < mainBtns.Count; i++)
            {
                Button btn = mainBtns[i];
                string kind = ClassifyButtonRole(btn);
                Vector2 sz = applyDefaultSizes ? new Vector2(310f, 68f) : Vector2.zero;
                if (kind == "DANGER")
                    ApplyButtonSprites(btn, btnLargeCrimsonNormal, btnLargeCrimsonHover, btnLargeCrimsonPressed, sz, 20f);
                else if (kind == "PRIMARY" || i == 0 || i == 1)
                    ApplyButtonSprites(btn, btnLargeTealNormal, btnLargeTealHover, btnLargeTealPressed, sz, 20f);
                else
                    ApplyButtonSprites(btn, btnLargeSlateNormal, btnLargeSlateHover, btnLargeSlatePressed, sz, 20f);
            }
        }

        HashSet<Button> gridBtns = new HashSet<Button>();
        if (menu.characterFrameButtons != null)
        {
            for (int i = 0; i < menu.characterFrameButtons.Length; i++)
            {
                Button b = menu.characterFrameButtons[i];
                if (b == null) continue;
                gridBtns.Add(b);
                SetupRightCharacterGridButton(menu, b, i, applyDefaultSizes);
            }
        }

        if (menu.playerSlotPortraitImages != null)
        {
            for (int i = 0; i < menu.playerSlotPortraitImages.Length; i++)
            {
                SetupLobbyPlayerCardLikePhoto8(menu, i, applyDefaultSizes);
            }
        }

        FixAndSkinRoomSetupModal(menu);
        EnforceCharacterInspectPanelTheme(menu);

        Canvas rootCanvas = menu.GetComponentInParent<Canvas>();
        if (rootCanvas == null) rootCanvas = FindFirstObjectByType<Canvas>();
        if (rootCanvas != null)
        {
            // Keep the achievements panel's square close button and its authored state sprites.
            Button achievementsCloseButton = menu.GetComponent<AchievementsPanel>()?.CloseButton;
            Button[] allBtns = rootCanvas.GetComponentsInChildren<Button>(true);
            foreach (Button btn in allBtns)
            {
                if (btn == null || btn == achievementsCloseButton || gridBtns.Contains(btn)) continue;
                if (menu.mainPanel != null && btn.transform.parent == menu.mainPanel.transform) continue;
                if (menu.settingsPanel != null && btn.transform.IsChildOf(menu.settingsPanel.transform)) continue;
                if (btn == menu.capacity2Button || btn == menu.capacity3Button || btn == menu.capacity4Button) continue;
                if (btn == menu.closeInspectTopRightButton || btn == menu.upgradeCharacterButton) continue;

                Vector2 targetSize = Vector2.zero;
                if (applyDefaultSizes)
                {
                    RectTransform rt = btn.GetComponent<RectTransform>();
                    Vector2 curSize = rt != null ? rt.sizeDelta : new Vector2(200f, 52f);
                    targetSize = new Vector2(Mathf.Clamp(curSize.x, 155f, 250f), Mathf.Clamp(curSize.y, 44f, 56f));
                }

                string role = ClassifyButtonRole(btn);
                if (role == "PRIMARY")
                    ApplyButtonSprites(btn, btnMedTealNormal, btnMedTealHover, btnMedTealPressed, targetSize, 16.5f);
                else if (role == "DANGER")
                    ApplyButtonSprites(btn, btnMedCrimsonNormal, btnMedCrimsonHover, btnMedCrimsonPressed, targetSize, 16.5f);
                else
                    ApplyButtonSprites(btn, btnMedSlateNormal, btnMedSlateHover, btnMedSlatePressed, targetSize, 16.5f);
            }
        }

        SkinModalWindowFrame(menu.multiplayerChoicePanel, settingsPanelWithPlaque);
        SkinModalWindowFrame(menu.findRoomModalPanel, settingsPanelWithPlaque);
    }

    private void SetupRightCharacterGridButton(MainMenuController menu, Button btn, int charIndex, bool applySize)
    {
        if (btn == null) return;
        RemoveLegacyOutline(btn.gameObject);
        SafeHideLegacyChild(btn.transform, "OuterStoneFrame_Overlay");

        RectTransform btnRT = btn.GetComponent<RectTransform>();
        if (btnRT != null && (applySize || btnRT.sizeDelta.x < 140f))
        {
            btnRT.sizeDelta = lobbyCharacterGridButtonSize;
        }

        Image rootImg = btn.GetComponent<Image>();

        Transform maskT = btn.transform.Find("GridInnerWindowMask");
        RectTransform maskRT;
        if (maskT == null)
        {
            GameObject mObj = new GameObject("GridInnerWindowMask", typeof(RectTransform), typeof(RectMask2D));
            mObj.transform.SetParent(btn.transform, false);
            maskRT = mObj.GetComponent<RectTransform>();
            maskRT.anchorMin = new Vector2(0.195f, 0.205f);
            maskRT.anchorMax = new Vector2(0.805f, 0.815f);
            maskRT.offsetMin = Vector2.zero;
            maskRT.offsetMax = Vector2.zero;
            maskT = maskRT;
        }
        else
        {
            maskRT = maskT.GetComponent<RectTransform>();
            if (maskT.GetComponent<RectMask2D>() == null) maskT.gameObject.AddComponent<RectMask2D>();
        }

        Image childPortraitImg = null;
        Image[] allImgs = btn.GetComponentsInChildren<Image>(true);
        foreach (Image im in allImgs)
        {
            if (im != null && im.gameObject != btn.gameObject)
            {
                childPortraitImg = im;
                break;
            }
        }

        if (childPortraitImg == null)
        {
            GameObject pObj = new GameObject("PortraitChild_Image", typeof(RectTransform), typeof(Image));
            pObj.transform.SetParent(maskT, false);
            childPortraitImg = pObj.GetComponent<Image>();
            RectTransform pRT = childPortraitImg.GetComponent<RectTransform>();
            pRT.anchorMin = new Vector2(-0.08f, -0.12f);
            pRT.anchorMax = new Vector2(1.08f, 1.06f);
            pRT.offsetMin = Vector2.zero;
            pRT.offsetMax = Vector2.zero;

            if (rootImg != null && rootImg.sprite != null && rootImg.sprite != portraitFrameNormal && rootImg.sprite != portraitFrameReady)
            {
                childPortraitImg.sprite = rootImg.sprite;
            }
        }
        else if (childPortraitImg.transform.parent != maskT)
        {
            childPortraitImg.transform.SetParent(maskT, false);
            RectTransform pRT = childPortraitImg.GetComponent<RectTransform>();
            pRT.anchorMin = new Vector2(-0.08f, -0.12f);
            pRT.anchorMax = new Vector2(1.08f, 1.06f);
            pRT.offsetMin = Vector2.zero;
            pRT.offsetMax = Vector2.zero;
        }

        if (rootImg != null && portraitFrameNormal != null)
        {
            rootImg.sprite = portraitFrameNormal;
            rootImg.color = Color.white;
            rootImg.type = Image.Type.Simple;
        }

        if (childPortraitImg != null)
        {
            childPortraitImg.preserveAspect = true;
            childPortraitImg.color = Color.white;
            childPortraitImg.raycastTarget = false;

            if (childPortraitImg.sprite != null && childPortraitImg.sprite != portraitFrameNormal && childPortraitImg.sprite != portraitFrameReady)
            {
                Sprite cleanSpr = GetOrCreateTransparentPortrait(childPortraitImg.sprite);
                childPortraitImg.sprite = cleanSpr;

                if (menu != null && menu.availableCharacters != null && charIndex >= 0 && charIndex < menu.availableCharacters.Length)
                {
                    CharacterData cData = menu.availableCharacters[charIndex];
                    if (cData != null) lobbyCharacterPortraitCache[cData] = cleanSpr;
                }
            }
        }
    }

    private void SetupLobbyPlayerCardLikePhoto8(MainMenuController menu, int slotIdx, bool applySize)
    {
        if (menu == null || menu.playerSlotPortraitImages == null || slotIdx >= menu.playerSlotPortraitImages.Length) return;
        Image slotImg = menu.playerSlotPortraitImages[slotIdx];
        if (slotImg == null) return;

        RemoveLegacyOutline(slotImg.gameObject);

        SafeHideLegacyChild(slotImg.transform, "SlotStoneFrontRim");
        SafeHideLegacyChild(slotImg.transform, "SlotStoneBackdrop");
        SafeHideLegacyChild(slotImg.transform, "LobbyNameBanner_BG");

        RectTransform slotRT = slotImg.GetComponent<RectTransform>();
        if (slotRT != null && applySize)
        {
            slotRT.sizeDelta = lobbyPlayerCardSize;
        }

        Transform cardBody = slotImg.transform.Find("LobbyCard_StoneBody");
        RectTransform cbRT;
        Image cbImg;
        if (cardBody == null)
        {
            GameObject cbObj = new GameObject("LobbyCard_StoneBody", typeof(RectTransform), typeof(Image));
            cbObj.transform.SetParent(slotImg.transform, false);
            cbRT = cbObj.GetComponent<RectTransform>();
            cbImg = cbObj.GetComponent<Image>();
            cbRT.anchorMin = Vector2.zero;
            cbRT.anchorMax = Vector2.one;
            cbRT.offsetMin = Vector2.zero;
            cbRT.offsetMax = Vector2.zero;
            cardBody = cbRT;
        }
        else
        {
            cbRT = cardBody.GetComponent<RectTransform>();
            cbImg = cardBody.GetComponent<Image>();
        }
        cardBody.SetAsFirstSibling();

        if (cbImg != null)
        {
            cbImg.sprite = playerCardNormal != null ? playerCardNormal : portraitFrameNormal;
            cbImg.color = Color.white;
            cbImg.raycastTarget = false;
        }

        Transform windowMask = slotImg.transform.Find("CardCenterWindow_Mask");
        RectTransform wmRT;
        if (windowMask == null)
        {
            GameObject wmObj = new GameObject("CardCenterWindow_Mask", typeof(RectTransform), typeof(RectMask2D));
            wmObj.transform.SetParent(slotImg.transform, false);
            wmRT = wmObj.GetComponent<RectTransform>();
            wmRT.anchorMin = new Vector2(0.312f, 0.352f);
            wmRT.anchorMax = new Vector2(0.688f, 0.688f);
            wmRT.offsetMin = Vector2.zero;
            wmRT.offsetMax = Vector2.zero;
            windowMask = wmRT;
        }
        else
        {
            wmRT = windowMask.GetComponent<RectTransform>();
            if (windowMask.GetComponent<RectMask2D>() == null) windowMask.gameObject.AddComponent<RectMask2D>();
        }

        Transform charView = windowMask.Find("SelectedCharacter_PortraitView");
        if (charView == null)
        {
            charView = slotImg.transform.Find("SelectedCharacter_PortraitView");
        }
        RectTransform cvRT;
        Image cvImg;
        if (charView == null)
        {
            GameObject cvObj = new GameObject("SelectedCharacter_PortraitView", typeof(RectTransform), typeof(Image));
            cvObj.transform.SetParent(windowMask, false);
            cvRT = cvObj.GetComponent<RectTransform>();
            cvImg = cvObj.GetComponent<Image>();
            cvRT.anchorMin = new Vector2(-0.08f, -0.12f);
            cvRT.anchorMax = new Vector2(1.08f, 1.06f);
            cvRT.offsetMin = Vector2.zero;
            cvRT.offsetMax = Vector2.zero;
            charView = cvRT;
        }
        else
        {
            if (charView.parent != windowMask) charView.SetParent(windowMask, false);
            cvRT = charView.GetComponent<RectTransform>();
            cvImg = charView.GetComponent<Image>();
        }

        if (cvImg != null)
        {
            cvImg.preserveAspect = true;
            cvImg.raycastTarget = false;
        }

        if (menu.playerSlotNameTexts != null && slotIdx < menu.playerSlotNameTexts.Length && menu.playerSlotNameTexts[slotIdx] != null)
        {
            TextMeshProUGUI nameTxt = menu.playerSlotNameTexts[slotIdx];
            if (applySize)
            {
                RectTransform nRT = nameTxt.GetComponent<RectTransform>();
                nRT.anchorMin = new Vector2(0.16f, 0.785f);
                nRT.anchorMax = new Vector2(0.84f, 0.875f);
                nRT.pivot = new Vector2(0.5f, 0.5f);
                nRT.anchoredPosition = Vector2.zero;
                nRT.sizeDelta = Vector2.zero;
            }
            nameTxt.alignment = TextAlignmentOptions.Center;
            nameTxt.fontStyle = FontStyles.Bold;
            nameTxt.color = Color.white;
            nameTxt.enableAutoSizing = true;
            nameTxt.fontSizeMin = 9f;
            nameTxt.fontSizeMax = 14.5f;
        }

        if (menu.playerSlotReadyTexts != null && slotIdx < menu.playerSlotReadyTexts.Length && menu.playerSlotReadyTexts[slotIdx] != null)
        {
            TextMeshProUGUI rdyTxt = menu.playerSlotReadyTexts[slotIdx];
            if (applySize)
            {
                RectTransform rRT = rdyTxt.GetComponent<RectTransform>();
                rRT.anchorMin = new Vector2(0.38f, 0.175f);
                rRT.anchorMax = new Vector2(0.715f, 0.246f);
                rRT.pivot = new Vector2(0.5f, 0.5f);
                rRT.anchoredPosition = Vector2.zero;
                rRT.sizeDelta = Vector2.zero;
            }
            rdyTxt.alignment = TextAlignmentOptions.Center;
            rdyTxt.fontStyle = FontStyles.Bold;
            rdyTxt.enableAutoSizing = true;
            rdyTxt.fontSizeMin = 8f;
            rdyTxt.fontSizeMax = 12.5f;
        }

        if (menu.playerSlotReadyBorders != null && slotIdx < menu.playerSlotReadyBorders.Length && menu.playerSlotReadyBorders[slotIdx] != null)
        {
            Image[] oldEdges = menu.playerSlotReadyBorders[slotIdx].GetComponentsInChildren<Image>(true);
            foreach (Image e in oldEdges)
            {
                if (e != null) e.enabled = false;
            }
        }
    }

    private bool IsCharacterTakenByAnyPlayer(MainMenuController menu, CharacterData targetChar)
    {
        if (targetChar == null || GameSessionManager.Instance == null) return false;

        int maxSlots = GameSessionManager.Instance.isMultiplayer
            ? Mathf.Clamp(GameSessionManager.Instance.maxPlayers, 2, 4)
            : 1;

        for (int s = 0; s < maxSlots; s++)
        {
            bool connected = (s == 0) || (GameSessionManager.Instance.lobbySlotConnected != null && s < GameSessionManager.Instance.lobbySlotConnected.Length && GameSessionManager.Instance.lobbySlotConnected[s]);
            if (!connected) continue;

            CharacterData slotChar = null;
            if (GameSessionManager.Instance.lobbyPlayerCharacters != null && s < GameSessionManager.Instance.lobbyPlayerCharacters.Length)
                slotChar = GameSessionManager.Instance.lobbyPlayerCharacters[s];

            if (s == GameSessionManager.Instance.localPlayerSlotIndex && slotChar == null)
                slotChar = GameSessionManager.Instance.selectedCharacter;

            if (slotChar == targetChar)
                return true;
        }
        return false;
    }

    private void EnforceMainMenuLiveStates(MainMenuController menu)
    {
        Make3DCharacterStudioBackgroundTransparent(menu);

        if (menu.characterInspectPanel != null && menu.characterInspectPanel.activeSelf)
        {
            EnforceCharacterInspectPanelTheme(menu);
        }

        if (menu.roomSetupModalPanel != null && menu.roomSetupModalPanel.activeSelf)
        {
            FixAndSkinRoomSetupModal(menu);
        }

        if (menu.settingsPanel != null && menu.settingsPanel.activeSelf)
        {
            SkinSingleSettingsPanel(menu.settingsPanel);
        }

        if (menu.characterFrameButtons != null && menu.availableCharacters != null)
        {
            bool localReady = GameSessionManager.Instance != null && GameSessionManager.Instance.GetPlayerReady(GameSessionManager.Instance.localPlayerSlotIndex);

            for (int i = 0; i < menu.characterFrameButtons.Length && i < menu.availableCharacters.Length; i++)
            {
                Button b = menu.characterFrameButtons[i];
                CharacterData cData = menu.availableCharacters[i];
                if (b == null || cData == null) continue;

                Transform maskT = b.transform.Find("GridInnerWindowMask");
                if (maskT == null)
                {
                    SetupRightCharacterGridButton(menu, b, i, false);
                    maskT = b.transform.Find("GridInnerWindowMask");
                }

                Image pImg = maskT != null ? maskT.GetComponentInChildren<Image>(true) : null;
                if (pImg != null && pImg.sprite != null && pImg.sprite != portraitFrameNormal && pImg.sprite != portraitFrameReady)
                {
                    Sprite cleanSpr = GetOrCreateTransparentPortrait(pImg.sprite);
                    pImg.sprite = cleanSpr;
                    lobbyCharacterPortraitCache[cData] = cleanSpr;
                }

                bool isTaken = IsCharacterTakenByAnyPlayer(menu, cData);
                Sprite targetFrameSpr = isTaken
                    ? (portraitFrameReady != null ? portraitFrameReady : portraitFrameNormal)
                    : portraitFrameNormal;

                Image rootFrameImg = b.GetComponent<Image>();
                if (rootFrameImg != null && targetFrameSpr != null)
                {
                    rootFrameImg.sprite = targetFrameSpr;
                    rootFrameImg.color = Color.white;
                }

                b.transition = Selectable.Transition.SpriteSwap;
                b.spriteState = new SpriteState
                {
                    highlightedSprite = portraitFrameReady != null ? portraitFrameReady : targetFrameSpr,
                    pressedSprite = portraitFrameReady != null ? portraitFrameReady : targetFrameSpr,
                    selectedSprite = targetFrameSpr,
                    disabledSprite = targetFrameSpr
                };

                b.interactable = !isTaken && !localReady;
            }
        }

        if (menu.playerSlotPortraitImages != null)
        {
            for (int i = 0; i < menu.playerSlotPortraitImages.Length; i++)
            {
                Image slotImg = menu.playerSlotPortraitImages[i];
                if (slotImg == null || !slotImg.gameObject.activeInHierarchy) continue;

                slotImg.color = new Color(1f, 1f, 1f, 0f);

                CharacterData chosenChar = null;
                bool isReady = false;

                if (GameSessionManager.Instance != null)
                {
                    if (GameSessionManager.Instance.lobbyPlayerCharacters != null && i < GameSessionManager.Instance.lobbyPlayerCharacters.Length)
                        chosenChar = GameSessionManager.Instance.lobbyPlayerCharacters[i];

                    if (i == GameSessionManager.Instance.localPlayerSlotIndex && chosenChar == null)
                        chosenChar = GameSessionManager.Instance.selectedCharacter;

                    isReady = (chosenChar != null) && GameSessionManager.Instance.GetPlayerReady(i);
                }

                Transform cardBody = slotImg.transform.Find("LobbyCard_StoneBody");
                Transform windowMask = slotImg.transform.Find("CardCenterWindow_Mask");
                if (cardBody == null || windowMask == null)
                {
                    SetupLobbyPlayerCardLikePhoto8(menu, i, false);
                    cardBody = slotImg.transform.Find("LobbyCard_StoneBody");
                    windowMask = slotImg.transform.Find("CardCenterWindow_Mask");
                }

                if (cardBody != null)
                {
                    cardBody.SetAsFirstSibling();
                    Image cbImg = cardBody.GetComponent<Image>();
                    if (cbImg != null)
                    {
                        cbImg.sprite = isReady
                            ? (playerCardReady != null ? playerCardReady : portraitFrameReady)
                            : (playerCardNormal != null ? playerCardNormal : portraitFrameNormal);
                        cbImg.color = Color.white;
                    }
                }

                if (windowMask != null)
                {
                    windowMask.SetSiblingIndex(1);
                    Transform charView = windowMask.Find("SelectedCharacter_PortraitView");
                    if (charView != null)
                    {
                        Image cvImg = charView.GetComponent<Image>();
                        Sprite rawCharSprite = ResolveCharacterPortraitSprite(chosenChar, slotImg.sprite);
                        Sprite cleanCharSprite = GetOrCreateTransparentPortrait(rawCharSprite);

                        if (cvImg != null)
                        {
                            if (chosenChar != null && cleanCharSprite != null)
                            {
                                cvImg.sprite = cleanCharSprite;
                                cvImg.color = Color.white;
                                cvImg.enabled = true;
                            }
                            else
                            {
                                cvImg.sprite = null;
                                cvImg.color = new Color(1f, 1f, 1f, 0f);
                                cvImg.enabled = false;
                            }
                        }
                    }
                }

                if (menu.playerSlotNameTexts != null && i < menu.playerSlotNameTexts.Length && menu.playerSlotNameTexts[i] != null)
                {
                    TextMeshProUGUI nameTxt = menu.playerSlotNameTexts[i];
                    if (GameSessionManager.Instance != null)
                    {
                        nameTxt.text = GameSessionManager.Instance.GetPlayerName(i);
                    }
                    nameTxt.color = Color.white;
                    nameTxt.transform.SetAsLastSibling();
                }

                if (menu.playerSlotReadyTexts != null && i < menu.playerSlotReadyTexts.Length && menu.playerSlotReadyTexts[i] != null)
                {
                    TextMeshProUGUI rdyTxt = menu.playerSlotReadyTexts[i];
                    if (!rdyTxt.gameObject.activeSelf)
                        rdyTxt.gameObject.SetActive(true);

                    LocalizationManager.EnsureFontSupportForText(rdyTxt);
                    if (isReady)
                    {
                        rdyTxt.text = LocalizationManager.Get("LBL_SLOT_READY");
                        rdyTxt.color = new Color(0.35f, 1f, 0.62f, 1f);
                    }
                    else
                    {
                        rdyTxt.text = LocalizationManager.CurrentLanguage == "TR" ? "BEKLENİYOR" : "NOT READY";
                        rdyTxt.color = new Color(0.72f, 0.78f, 0.86f, 0.90f);
                    }
                    rdyTxt.transform.SetAsLastSibling();
                }
            }
        }
    }

    private Sprite ResolveCharacterPortraitSprite(CharacterData data, Sprite fallbackSlotSprite)
    {
        if (data == null) return null;
        if (lobbyCharacterPortraitCache.TryGetValue(data, out Sprite cached) && cached != null)
            return cached;
        if (data.characterIcon != null) return data.characterIcon;
        if (fallbackSlotSprite != null &&
            fallbackSlotSprite != portraitFrameNormal &&
            fallbackSlotSprite != portraitFrameReady &&
            fallbackSlotSprite != playerCardNormal &&
            fallbackSlotSprite != playerCardReady)
        {
            return fallbackSlotSprite;
        }
        return null;
    }

    private void SkinInGameHUDAndModals(UIManager ui, bool applyInitialLayouts)
    {
        if (ui == null) return;

        if (personalGoldIcon != null) ui.personalGoldIconSprite = personalGoldIcon;
        if (sharedVaultIcon != null) ui.sharedVaultIconSprite = sharedVaultIcon;

        SkinTabScoreBoardLikePhoto4(ui, applyInitialLayouts || !inGameTabLayoutInitialized);
        inGameTabLayoutInitialized = true;

        SkinBottomRightPlayerHUD(ui, applyInitialLayouts || !inGameHudLayoutInitialized);
        inGameHudLayoutInitialized = true;

        SkinKillStreakComboHUD(ui);

        SkinModalWindowFrame(ui.pauseMenuModalPanel, settingsPanelWithPlaque);
        SkinModalWindowFrame(ui.confirmLeaveModalPanel, settingsPanelFrameOnly != null ? settingsPanelFrameOnly : settingsPanelWithPlaque);
        SkinModalWindowFrame(ui.gameOverModalPanel, settingsPanelWithPlaque);

        Vector2 pauseBtnSz = applyInitialLayouts ? new Vector2(240f, 56f) : Vector2.zero;
        ApplyButtonSprites(ui.pauseResumeButton, btnMedTealNormal, btnMedTealHover, btnMedTealPressed, pauseBtnSz, 17.5f);
        ApplyButtonSprites(ui.pauseSettingsButton, btnMedSlateNormal, btnMedSlateHover, btnMedSlatePressed, pauseBtnSz, 17.5f);
        ApplyButtonSprites(ui.pauseMainMenuButton, btnMedCrimsonNormal, btnMedCrimsonHover, btnMedCrimsonPressed, pauseBtnSz, 17.5f);

        Vector2 confirmBtnSz = applyInitialLayouts ? new Vector2(195f, 54f) : Vector2.zero;
        ApplyButtonSprites(ui.confirmLeaveYesButton, btnMedCrimsonNormal, btnMedCrimsonHover, btnMedCrimsonPressed, confirmBtnSz, 17.5f);
        ApplyButtonSprites(ui.confirmLeaveNoButton, btnMedTealNormal, btnMedTealHover, btnMedTealPressed, confirmBtnSz, 17.5f);

        Vector2 goBtnSz = applyInitialLayouts ? new Vector2(215f, 56f) : Vector2.zero;
        ApplyButtonSprites(ui.playAgainButton, btnMedTealNormal, btnMedTealHover, btnMedTealPressed, goBtnSz, 17.5f);
        ApplyButtonSprites(ui.returnToLobbyButton, btnMedSlateNormal, btnMedSlateHover, btnMedSlatePressed, goBtnSz, 17.5f);
    }

    // 5. FOTOĞRAF: KOMBO KUTUSU VE GERİ SAYIM BARI TASARIMI
    private void SkinKillStreakComboHUD(UIManager ui)
    {
        if (ui == null || ui.killStreakContainer == null) return;

        Image bg = ui.killStreakContainer.GetComponent<Image>();
        if (bg != null)
        {
            Sprite targetPlaque = customComboPlaque != null ? customComboPlaque : (killCounterPlaque != null ? killCounterPlaque : optionRowBar);
            if (targetPlaque != null)
            {
                bg.sprite = targetPlaque;
                bg.color = Color.white;
            }
        }

        if (ui.killStreakTimerBar != null)
        {
            Image trackImg = ui.killStreakTimerBar.GetComponent<Image>();
            if (trackImg != null && sliderTrackEmpty != null)
            {
                trackImg.sprite = sliderTrackEmpty;
                trackImg.color = Color.white;
            }

            if (ui.killStreakBarFill != null)
            {
                Sprite fillSpr = customComboBarFill != null ? customComboBarFill : GetOrCreateBeveledBarFillSprite();
                ui.killStreakBarFill.sprite = fillSpr;
            }
        }
    }

    private void SkinTabScoreBoardLikePhoto4(UIManager ui, bool applyInitialTransforms)
    {
        if (ui == null || ui.tabStatsPanel == null) return;

        if (applyInitialTransforms)
        {
            RectTransform tabRT = ui.tabStatsPanel.GetComponent<RectTransform>();
            if (tabRT != null) tabRT.sizeDelta = new Vector2(1280f, 720f);
        }

        Image tabBg = ui.tabStatsPanel.GetComponent<Image>();
        if (tabBg != null && scoreBoardFrame != null)
        {
            tabBg.sprite = scoreBoardFrame;
            tabBg.color = Color.white;
        }

        Transform leftContainer = ui.tabStatsPanel.transform.Find("LeftPlayersContainer");
        if (leftContainer != null && applyInitialTransforms)
        {
            RectTransform leftRT = leftContainer.GetComponent<RectTransform>();
            if (leftRT != null)
            {
                leftRT.anchorMin = new Vector2(0.056f, 0.082f);
                leftRT.anchorMax = new Vector2(0.448f, 0.918f);
                leftRT.offsetMin = Vector2.zero;
                leftRT.offsetMax = Vector2.zero;
            }
        }

        Vector2[] cardMins = {
            new Vector2(0.015f, 0.515f),
            new Vector2(0.515f, 0.515f),
            new Vector2(0.015f, 0.015f),
            new Vector2(0.515f, 0.015f)
        };
        Vector2[] cardMaxs = {
            new Vector2(0.485f, 0.985f),
            new Vector2(0.985f, 0.985f),
            new Vector2(0.485f, 0.485f),
            new Vector2(0.985f, 0.485f)
        };

        if (ui.tabPlayerSlotCards != null)
        {
            for (int i = 0; i < ui.tabPlayerSlotCards.Length; i++)
            {
                GameObject card = ui.tabPlayerSlotCards[i];
                if (card == null) continue;

                if (applyInitialTransforms && i < 4)
                {
                    RectTransform cRT = card.GetComponent<RectTransform>();
                    if (cRT != null)
                    {
                        cRT.anchorMin = cardMins[i];
                        cRT.anchorMax = cardMaxs[i];
                        cRT.offsetMin = Vector2.zero;
                        cRT.offsetMax = Vector2.zero;
                    }
                }

                Image cardImg = card.GetComponent<Image>();
                if (cardImg != null && playerCardNormal != null)
                {
                    cardImg.sprite = (i == 0 && playerCardReady != null) ? playerCardReady : playerCardNormal;
                    cardImg.color = Color.white;
                }

                SafeHideLegacyChild(card.transform, "TabNameBanner_BG");
                SafeHideLegacyChild(card.transform, "TabKillPlaque_BG");

                if (ui.tabPlayerNameTexts != null && i < ui.tabPlayerNameTexts.Length && ui.tabPlayerNameTexts[i] != null)
                {
                    TextMeshProUGUI nTxt = ui.tabPlayerNameTexts[i];
                    if (applyInitialTransforms)
                    {
                        RectTransform nRT = nTxt.GetComponent<RectTransform>();
                        nRT.anchorMin = new Vector2(0.15f, 0.785f);
                        nRT.anchorMax = new Vector2(0.85f, 0.875f);
                        nRT.offsetMin = Vector2.zero;
                        nRT.offsetMax = Vector2.zero;
                    }
                    nTxt.alignment = TextAlignmentOptions.Center;
                    nTxt.enableAutoSizing = true;
                    nTxt.fontSizeMin = 9f;
                    nTxt.fontSizeMax = 14f;
                }

                Transform frameT = card.transform.Find("CharacterPortraitFrame");
                if (frameT != null)
                {
                    if (applyInitialTransforms)
                    {
                        RectTransform fRT = frameT.GetComponent<RectTransform>();
                        if (fRT != null)
                        {
                            fRT.anchorMin = new Vector2(0.312f, 0.352f);
                            fRT.anchorMax = new Vector2(0.688f, 0.688f);
                            fRT.offsetMin = Vector2.zero;
                            fRT.offsetMax = Vector2.zero;
                        }
                    }

                    Image fImg = frameT.GetComponent<Image>();
                    if (fImg != null)
                    {
                        fImg.color = new Color(1f, 1f, 1f, 0f);
                    }

                    if (frameT.GetComponent<RectMask2D>() == null)
                    {
                        frameT.gameObject.AddComponent<RectMask2D>();
                    }

                    Transform pT = frameT.Find("PortraitImage");
                    if (pT != null)
                    {
                        if (applyInitialTransforms)
                        {
                            RectTransform pRT = pT.GetComponent<RectTransform>();
                            pRT.anchorMin = new Vector2(-0.08f, -0.12f);
                            pRT.anchorMax = new Vector2(1.08f, 1.06f);
                            pRT.offsetMin = Vector2.zero;
                            pRT.offsetMax = Vector2.zero;
                        }

                        Image pImg = pT.GetComponent<Image>();
                        if (pImg != null && pImg.sprite != null)
                        {
                            pImg.sprite = GetOrCreateTransparentPortrait(pImg.sprite);
                            pImg.color = Color.white;
                        }
                    }
                }

                if (ui.tabPlayerKillTexts != null && i < ui.tabPlayerKillTexts.Length && ui.tabPlayerKillTexts[i] != null)
                {
                    TextMeshProUGUI kTxt = ui.tabPlayerKillTexts[i];

                    Transform killIconT = card.transform.Find("KillSkull_Icon");
                    RectTransform iconRT;
                    Image iconImg;
                    bool iconJustCreated = false;

                    if (killIconT == null)
                    {
                        GameObject iconObj = new GameObject("KillSkull_Icon", typeof(RectTransform), typeof(Image));
                        iconObj.transform.SetParent(card.transform, false);
                        iconRT = iconObj.GetComponent<RectTransform>();
                        iconImg = iconObj.GetComponent<Image>();
                        iconJustCreated = true;
                    }
                    else
                    {
                        iconRT = killIconT.GetComponent<RectTransform>();
                        iconImg = killIconT.GetComponent<Image>();
                    }

                    if (applyInitialTransforms || iconJustCreated)
                    {
                        iconRT.anchorMin = new Vector2(0.455f, 0.212f);
                        iconRT.anchorMax = new Vector2(0.455f, 0.212f);
                        iconRT.pivot = new Vector2(0.5f, 0.5f);
                        iconRT.anchoredPosition = Vector2.zero;
                        iconRT.sizeDelta = new Vector2(17f, 17f);
                    }

                    if (iconImg != null)
                    {
                        iconImg.sprite = GetOrCreateKillSkullIconSprite();
                        iconImg.color = new Color(1f, 0.85f, 0.28f, 1f);
                        iconImg.preserveAspect = true;
                        iconImg.raycastTarget = false;
                    }

                    if (applyInitialTransforms)
                    {
                        RectTransform kRT = kTxt.GetComponent<RectTransform>();
                        kRT.anchorMin = new Vector2(0.515f, 0.176f);
                        kRT.anchorMax = new Vector2(0.720f, 0.248f);
                        kRT.offsetMin = Vector2.zero;
                        kRT.offsetMax = Vector2.zero;
                    }

                    kTxt.alignment = TextAlignmentOptions.Left;
                    kTxt.enableAutoSizing = true;
                    kTxt.fontSizeMin = 10f;
                    kTxt.fontSizeMax = 15f;
                    kTxt.fontStyle = FontStyles.Bold;

                    string rawKillText = kTxt.text;
                    if (!string.IsNullOrEmpty(rawKillText) && rawKillText.Contains(":"))
                    {
                        int colonIdx = rawKillText.LastIndexOf(':');
                        if (colonIdx >= 0 && colonIdx + 1 < rawKillText.Length)
                        {
                            kTxt.text = rawKillText.Substring(colonIdx + 1).Trim();
                        }
                    }
                }
            }
        }

        Transform rightContainer = ui.tabStatsPanel.transform.Find("RightStatsContainer");
        if (rightContainer != null)
        {
            if (applyInitialTransforms)
            {
                RectTransform rBoxRT = rightContainer.GetComponent<RectTransform>();
                if (rBoxRT != null)
                {
                    rBoxRT.anchorMin = new Vector2(0.482f, 0.065f);
                    rBoxRT.anchorMax = new Vector2(0.955f, 0.935f);
                    rBoxRT.offsetMin = Vector2.zero;
                    rBoxRT.offsetMax = Vector2.zero;
                }
            }

            Image rBg = rightContainer.GetComponent<Image>();
            if (rBg != null && statsTablet15Rows != null)
            {
                rBg.sprite = statsTablet15Rows;
                rBg.color = Color.white;
            }

            if (ui.tabStatsHeaderTitleText != null)
            {
                if (applyInitialTransforms)
                {
                    RectTransform hRT = ui.tabStatsHeaderTitleText.GetComponent<RectTransform>();
                    hRT.anchorMin = new Vector2(0.035f, 0.895f);
                    hRT.anchorMax = new Vector2(0.965f, 0.975f);
                    hRT.offsetMin = Vector2.zero;
                    hRT.offsetMax = Vector2.zero;
                }

                ui.tabStatsHeaderTitleText.alignment = TextAlignmentOptions.Center;
                ui.tabStatsHeaderTitleText.fontSize = 20.5f;
                ui.tabStatsHeaderTitleText.color = new Color(0.88f, 0.96f, 1f, 1f);

                if (statsHeaderBanner != null && applyInitialTransforms)
                {
                    EnsureBannerBehindText(ui.tabStatsHeaderTitleText, "TabStatsHeader_BG", statsHeaderBanner, new Vector2(560f, 48f));
                    Transform hBg = rightContainer.Find("TabStatsHeader_BG");
                    if (hBg != null)
                    {
                        RectTransform hbRT = hBg.GetComponent<RectTransform>();
                        hbRT.anchorMin = new Vector2(0.03f, 0.892f);
                        hbRT.anchorMax = new Vector2(0.97f, 0.978f);
                        hbRT.offsetMin = Vector2.zero;
                        hbRT.offsetMax = Vector2.zero;
                    }
                }
            }

            Ensure15TabStatRowsExist(rightContainer, applyInitialTransforms);

            if (ui.tabPersonalStatsText != null)
            {
                ui.tabPersonalStatsText.color = new Color(1f, 1f, 1f, 0f);
                DistributeStatsInto15Rows(ui.tabPersonalStatsText.text);
            }
        }
    }

    private void Ensure15TabStatRowsExist(Transform rightContainer, bool applyInitialTransforms)
    {
        if (rightContainer == null) return;

        Transform rowsRoot = rightContainer.Find("Precision15Rows_Container");
        if (rowsRoot == null)
        {
            GameObject rObj = new GameObject("Precision15Rows_Container", typeof(RectTransform));
            rObj.transform.SetParent(rightContainer, false);
            RectTransform rt = rObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.035f, 0.024f);
            rt.anchorMax = new Vector2(0.965f, 0.872f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rowsRoot = rt;
            applyInitialTransforms = true;
        }

        for (int i = 0; i < 15; i++)
        {
            Transform rowT = rowsRoot.Find($"StatRow_{i + 1}");
            RectTransform rowRT;
            bool rowCreated = false;
            if (rowT == null)
            {
                GameObject rowObj = new GameObject($"StatRow_{i + 1}", typeof(RectTransform));
                rowObj.transform.SetParent(rowsRoot, false);
                rowRT = rowObj.GetComponent<RectTransform>();
                rowT = rowRT;
                rowCreated = true;
            }
            else
            {
                rowRT = rowT.GetComponent<RectTransform>();
            }

            if (applyInitialTransforms || rowCreated)
            {
                float step = 1f / 15f;
                float topY = 1f - (i * step);
                float botY = topY - step;

                rowRT.anchorMin = new Vector2(0f, botY);
                rowRT.anchorMax = new Vector2(1f, topY);
                rowRT.offsetMin = Vector2.zero;
                rowRT.offsetMax = Vector2.zero;
            }

            Transform leftT = rowT.Find("LeftStatText");
            TextMeshProUGUI lTmp;
            if (leftT == null)
            {
                GameObject lObj = new GameObject("LeftStatText", typeof(RectTransform), typeof(TextMeshProUGUI));
                lObj.transform.SetParent(rowT, false);
                RectTransform lRT = lObj.GetComponent<RectTransform>();
                lRT.anchorMin = new Vector2(0.015f, 0f);
                lRT.anchorMax = new Vector2(0.785f, 1f);
                lRT.offsetMin = Vector2.zero;
                lRT.offsetMax = Vector2.zero;

                lTmp = lObj.GetComponent<TextMeshProUGUI>();
                LocalizationManager.EnsureFontSupportForText(lTmp);
                lTmp.alignment = TextAlignmentOptions.MidlineLeft;
                lTmp.enableAutoSizing = true;
                lTmp.fontSizeMin = 10f;
                lTmp.fontSizeMax = 15.2f;
                lTmp.color = Color.white;
                lTmp.raycastTarget = false;
            }
            else
            {
                lTmp = leftT.GetComponent<TextMeshProUGUI>();
            }
            tabRowLeftTexts[i] = lTmp;

            Transform rightT = rowT.Find("RightLevelText");
            TextMeshProUGUI rTmp;
            if (rightT == null)
            {
                GameObject rObj = new GameObject("RightLevelText", typeof(RectTransform), typeof(TextMeshProUGUI));
                rObj.transform.SetParent(rowT, false);
                RectTransform rRT = rObj.GetComponent<RectTransform>();
                rRT.anchorMin = new Vector2(0.805f, 0f);
                rRT.anchorMax = new Vector2(0.985f, 1f);
                rRT.offsetMin = Vector2.zero;
                rRT.offsetMax = Vector2.zero;

                rTmp = rObj.GetComponent<TextMeshProUGUI>();
                LocalizationManager.EnsureFontSupportForText(rTmp);
                rTmp.alignment = TextAlignmentOptions.Center;
                rTmp.enableAutoSizing = true;
                rTmp.fontSizeMin = 10f;
                rTmp.fontSizeMax = 14.5f;
                rTmp.fontStyle = FontStyles.Bold;
                rTmp.color = new Color(0.56f, 0.68f, 0.78f, 1f);
                rTmp.raycastTarget = false;
            }
            else
            {
                rTmp = rightT.GetComponent<TextMeshProUGUI>();
            }
            tabRowRightLevelTexts[i] = rTmp;
        }
    }

    private void DistributeStatsInto15Rows(string rawFullText)
    {
        if (string.IsNullOrEmpty(rawFullText)) return;

        string[] lines = rawFullText.Split('\n');
        int rowIdx = 0;

        for (int i = 0; i < lines.Length && rowIdx < 15; i++)
        {
            string line = lines[i].Trim();
            if (string.IsNullOrEmpty(line)) continue;
            if (line.Contains("---")) continue;

            string leftPart = line;
            string rightLevelPart = "";

            Match m = Regex.Match(line, @"(<color=#[0-9A-Fa-f]+>\[Lv\.\d+\]</color>|\[Lv\.\d+\])");
            if (m.Success)
            {
                rightLevelPart = m.Value;
                leftPart = line.Replace(m.Value, "").Replace("<pos=82%>", "").Replace("<pos=83%>", "").Trim();
            }
            else if (rowIdx == 14)
            {
                int totalLv = 0;
                PlayerStats lp = PlayerStats.ActivePlayers.Find(x => x != null && x.isLocalPlayer);
                if (lp != null)
                    totalLv = lp.GetUpgradeTypeLevel(StoreUpgradeType.DamageMultiplier) + lp.GetUpgradeTypeLevel(StoreUpgradeType.Armor);
                rightLevelPart = $"<color=#8FA8BE>[Lv.{totalLv}]</color>";
            }

            if (tabRowLeftTexts[rowIdx] != null)
            {
                LocalizationManager.EnsureFontSupportForText(tabRowLeftTexts[rowIdx]);
                tabRowLeftTexts[rowIdx].text = leftPart;
            }

            if (tabRowRightLevelTexts[rowIdx] != null)
            {
                LocalizationManager.EnsureFontSupportForText(tabRowRightLevelTexts[rowIdx]);
                tabRowRightLevelTexts[rowIdx].text = rightLevelPart;
            }

            rowIdx++;
        }
    }

    public static Sprite GetOrCreateKillSkullIconSprite()
    {
        if (proceduralKillSkullSprite != null) return proceduralKillSkullSprite;

        int res = 64;
        Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        Color clear = new Color(1f, 1f, 1f, 0f);

        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float nx = (x - 31.5f) / 26f;
                float ny = (y - 31.5f) / 26f;

                float headDist = Vector2.Distance(new Vector2(nx, ny - 0.14f), Vector2.zero);
                bool inCranium = headDist <= 0.72f;
                bool inJaw = Mathf.Abs(nx) <= 0.42f && ny >= -0.72f && ny <= -0.10f;
                bool skullBody = inCranium || inJaw;

                float leftEye = Vector2.Distance(new Vector2(nx + 0.27f, ny - 0.10f), Vector2.zero);
                float rightEye = Vector2.Distance(new Vector2(nx - 0.27f, ny - 0.10f), Vector2.zero);
                bool eyeHole = leftEye < 0.19f || rightEye < 0.19f;
                bool noseHole = Mathf.Abs(nx) < 0.10f && ny > -0.22f && ny < -0.02f;
                bool teethSlit = ny >= -0.72f && ny <= -0.42f && (Mathf.Abs(nx) < 0.05f || Mathf.Abs(Mathf.Abs(nx) - 0.22f) < 0.05f);

                bool finalPixel = skullBody && !eyeHole && !noseHole && !teethSlit;
                tex.SetPixel(x, y, finalPixel ? Color.white : clear);
            }
        }

        tex.Apply();
        proceduralKillSkullSprite = Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f));
        return proceduralKillSkullSprite;
    }

    private void SkinBottomRightPlayerHUD(UIManager ui, bool applyInitialTransforms)
    {
        if (ui == null || ui.modernPlayerHudRoot == null) return;

        GameObject hud = ui.modernPlayerHudRoot;
        Image outerImg = hud.GetComponent<Image>();
        if (outerImg != null) outerImg.color = new Color(1f, 1f, 1f, 0f);

        Transform innerBg = hud.transform.Find("InnerDarkSlateBg");
        if (innerBg != null)
        {
            Image inImg = innerBg.GetComponent<Image>();
            if (inImg != null && optionRowBar != null)
            {
                inImg.sprite = optionRowBar;
                inImg.color = Color.white;
            }

            Transform portFrame = innerBg.Find("PortraitFrame");
            if (portFrame != null)
            {
                SafeHideLegacyChild(portFrame, "HUDPortrait_StoneRim");
                Image pfImg = portFrame.GetComponent<Image>();
                if (pfImg != null && portraitFrameReady != null)
                {
                    pfImg.sprite = portraitFrameReady;
                    pfImg.color = Color.white;
                }

                if (ui.hudPortraitImage != null)
                {
                    if (ui.hudPortraitImage.sprite != null)
                    {
                        ui.hudPortraitImage.sprite = GetOrCreateTransparentPortrait(ui.hudPortraitImage.sprite);
                    }
                    ui.hudPortraitImage.color = Color.white;
                    ui.hudPortraitImage.transform.SetAsLastSibling();
                }
            }

            Transform barTrack = innerBg.Find("HealthBarTrack");
            if (barTrack != null)
            {
                Image btImg = barTrack.GetComponent<Image>();
                Sprite trackSpr = customHealthBarTrack != null ? customHealthBarTrack : (optionRowBar != null ? optionRowBar : sliderTrackEmpty);
                if (btImg != null && trackSpr != null)
                {
                    btImg.sprite = trackSpr;
                    btImg.color = Color.white;
                }

                Sprite mainFillSpr = customHealthBarFill != null ? customHealthBarFill : GetOrCreateBeveledBarFillSprite();
                // HAYALET BAR İÇİN HER ZAMAN SAF BEYAZ DOKU KULLANIYORUZ Kİ KIRMIZI OLMASIN!
                Sprite whiteGhostSpr = GetOrCreateBeveledBarFillSprite();

                if (ui.hudGhostHealthFill != null)
                {
                    ui.hudGhostHealthFill.sprite = whiteGhostSpr;
                    ui.hudGhostHealthFill.type = Image.Type.Filled;
                    ui.hudGhostHealthFill.fillMethod = Image.FillMethod.Horizontal;
                    ui.hudGhostHealthFill.fillOrigin = (int)Image.OriginHorizontal.Left;
                    ui.hudGhostHealthFill.color = new Color(1f, 1f, 1f, 0.92f); // SAF BEYAZ HAYALET BAR!
                }

                if (ui.hudMainHealthFill != null)
                {
                    ui.hudMainHealthFill.sprite = mainFillSpr;
                    ui.hudMainHealthFill.type = Image.Type.Filled;
                    ui.hudMainHealthFill.fillMethod = Image.FillMethod.Horizontal;
                    ui.hudMainHealthFill.fillOrigin = (int)Image.OriginHorizontal.Left;
                    ui.hudMainHealthFill.color = customHealthBarFill != null ? Color.white : new Color(0.92f, 0.18f, 0.22f, 1f);
                }

                if (ui.hudHealthValueText != null)
                {
                    ui.hudHealthValueText.transform.SetAsLastSibling();
                }
            }

            if (ui.hudArmorBadgeText != null)
            {
                ui.hudArmorBadgeText.transform.SetAsLastSibling();
            }
        }

        if (ui.hudBuffIconsContainer != null)
        {
            for (int i = 0; i < ui.hudBuffIconsContainer.childCount; i++)
            {
                Transform slot = ui.hudBuffIconsContainer.GetChild(i);
                if (slot == null) continue;
                Image borderImg = slot.GetComponent<Image>();
                if (borderImg != null && portraitFrameNormal != null)
                {
                    borderImg.sprite = portraitFrameNormal;
                }
            }
        }
    }

    // Düz çirkin kırmızı dikdörtgen yerine üstü parlak bevel ışıklı, altı derin gölgeli ve hafif segment çizgili RPG bar dokusu üretir
    public static Sprite GetOrCreateBeveledBarFillSprite()
    {
        if (cachedBeveledBarFillSprite != null) return cachedBeveledBarFillSprite;

        int w = 256, h = 32;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < h; y++)
        {
            float ny = y / (float)(h - 1);
            // Üst %25 parlak bevel, orta gövde tok renk, alt %25 koyu metalik gölge
            float verticalShade;
            if (ny > 0.78f) verticalShade = 1.18f;
            else if (ny > 0.25f) verticalShade = Mathf.Lerp(0.88f, 1.04f, (ny - 0.25f) / 0.53f);
            else verticalShade = Mathf.Lerp(0.55f, 0.78f, ny / 0.25f);

            bool isBorderY = (y == 0 || y == h - 1);

            for (int x = 0; x < w; x++)
            {
                bool isBorderX = (x == 0 || x == w - 1);
                if (isBorderX || isBorderY)
                {
                    tex.SetPixel(x, y, new Color(0.08f, 0.08f, 0.10f, 0.95f));
                    continue;
                }

                // Hafif diyagonal RPG bar çentik dokusu
                int diag = (x + (y / 2)) % 32;
                float notch = (diag == 0) ? 0.86f : 1.0f;

                float v = Mathf.Clamp01(verticalShade * notch);
                tex.SetPixel(x, y, new Color(v, v, v, 1f));
            }
        }

        tex.Apply();
        cachedBeveledBarFillSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        return cachedBeveledBarFillSprite;
    }

    private void EnforceInGameLiveStates(UIManager ui)
    {
        if (ui.tabStatsPanel != null && ui.tabStatsPanel.activeSelf)
        {
            SkinTabScoreBoardLikePhoto4(ui, !inGameTabLayoutInitialized);
            inGameTabLayoutInitialized = true;
        }

        if (ui.inGameSettingsModalPanel != null && ui.inGameSettingsModalPanel.activeSelf)
        {
            SkinSingleSettingsPanel(ui.inGameSettingsModalPanel);
        }

        if (ui.modernPlayerHudRoot != null && ui.modernPlayerHudRoot.activeSelf)
        {
            SkinBottomRightPlayerHUD(ui, !inGameHudLayoutInitialized);
            inGameHudLayoutInitialized = true;
        }
    }

    private void FixAndSkinRoomSetupModal(MainMenuController menu)
    {
        if (menu == null || menu.roomSetupModalPanel == null) return;

        SkinModalWindowFrame(menu.roomSetupModalPanel, settingsPanelWithPlaque);

        Button[] capBtns = { menu.capacity2Button, menu.capacity3Button, menu.capacity4Button };
        int currentCap = GameSessionManager.Instance != null ? GameSessionManager.Instance.maxPlayers : 2;

        for (int i = 0; i < capBtns.Length; i++)
        {
            Button b = capBtns[i];
            if (b == null) continue;

            bool isSelected = (currentCap == i + 2);
            if (isSelected)
                ApplyButtonSprites(b, btnMedTealNormal, btnMedTealHover, btnMedTealPressed, Vector2.zero, 16f);
            else
                ApplyButtonSprites(b, btnMedSlateNormal, btnMedSlateHover, btnMedSlatePressed, Vector2.zero, 16f);
        }

        if (menu.privacyToggleButton != null)
            ApplyButtonSprites(menu.privacyToggleButton, btnMedSlateNormal, btnMedSlateHover, btnMedSlatePressed, Vector2.zero, 16.5f);
        if (menu.confirmRoomSetupButton != null)
            ApplyButtonSprites(menu.confirmRoomSetupButton, btnMedTealNormal, btnMedTealHover, btnMedTealPressed, Vector2.zero, 17f);
        if (menu.closeRoomSetupButton != null)
            ApplyButtonSprites(menu.closeRoomSetupButton, btnMedCrimsonNormal, btnMedCrimsonHover, btnMedCrimsonPressed, Vector2.zero, 17f);
    }

    private void EnforceCharacterInspectPanelTheme(MainMenuController menu)
    {
        if (menu == null || menu.characterInspectPanel == null) return;

        if (menu.soulHeaderPlaqueImage != null && headerPlaqueGems != null)
        {
            menu.soulHeaderPlaqueImage.sprite = headerPlaqueGems;
            menu.soulHeaderPlaqueImage.color = Color.white;
        }

        GameObject panel = menu.characterInspectPanel;
        RemoveLegacyOutline(panel);

        Image panelBg = panel.GetComponent<Image>();
        if (panelBg != null && (settingsPanelFrameOnly != null || settingsPanelWithPlaque != null))
        {
            panelBg.sprite = settingsPanelFrameOnly != null ? settingsPanelFrameOnly : settingsPanelWithPlaque;
            panelBg.color = Color.white;
        }

        Make3DCharacterStudioBackgroundTransparent(menu);

        if (menu.selectedCharacterText != null && !string.IsNullOrEmpty(menu.selectedCharacterText.text))
        {
            string t = menu.selectedCharacterText.text;
            if (t.IndexOf('\u2500') >= 0 || t.IndexOf('\u2605') >= 0)
            {
                menu.selectedCharacterText.text = t.Replace('\u2500', '-').Replace("★ ", "");
            }
        }

        Transform rightBox = panel.transform.Find("Modern_StatsInfoBox");
        if (rightBox != null)
        {
            RemoveLegacyOutline(rightBox.gameObject);
            Image boxBg = rightBox.GetComponent<Image>();
            if (boxBg != null && statsTablet15Rows != null)
            {
                boxBg.sprite = statsTablet15Rows;
                boxBg.color = Color.white;
            }
        }

        if (menu.masterySliderEmptyTrackImage != null && sliderTrackEmpty != null)
        {
            menu.masterySliderEmptyTrackImage.sprite = sliderTrackEmpty;
            menu.masterySliderEmptyTrackImage.color = Color.white;
        }
        if (menu.masterySliderFilledSegmentsImage != null)
        {
            Sprite segSpr = sliderTrackFilled != null ? sliderTrackFilled : sliderFillBarTeal;
            if (segSpr != null)
            {
                menu.masterySliderFilledSegmentsImage.sprite = segSpr;
                menu.masterySliderFilledSegmentsImage.color = Color.white;
                menu.masterySliderFilledSegmentsImage.type = Image.Type.Filled;
                menu.masterySliderFilledSegmentsImage.fillMethod = Image.FillMethod.Horizontal;
                menu.masterySliderFilledSegmentsImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            }
        }

        if (menu.confirmCharacterButton != null)
        {
            ApplyButtonSprites(menu.confirmCharacterButton, btnMedTealNormal, btnMedTealHover, btnMedTealPressed, Vector2.zero, 17.5f);
        }

        // GELİŞTİR Butonu: Üzerinde [GELİŞTİR] + [Ruh İkonu] + [Sayı] olduğu için metin hizalamasını bozmadan sadece arka plan taş görsellerini ata!
        if (menu.upgradeCharacterButton != null)
        {
            Sprite slNorm = btnMedSlateNormal != null ? btnMedSlateNormal : btnSmallSlateNormal;
            Sprite slHov = btnMedSlateHover != null ? btnMedSlateHover : btnSmallSlateHover;
            Sprite slPrs = btnMedSlatePressed != null ? btnMedSlatePressed : btnSmallSlatePressed;

            Image upgImg = menu.upgradeCharacterButton.GetComponent<Image>();
            if (upgImg != null && slNorm != null)
            {
                upgImg.sprite = slNorm;
                upgImg.color = Color.white;
            }
            menu.upgradeCharacterButton.transition = Selectable.Transition.SpriteSwap;
            menu.upgradeCharacterButton.spriteState = new SpriteState
            {
                highlightedSprite = slHov != null ? slHov : slNorm,
                pressedSprite = slPrs != null ? slPrs : slNorm,
                selectedSprite = slHov != null ? slHov : slNorm,
                disabledSprite = slNorm
            };
        }

        if (menu.closeInspectTopRightButton != null)
        {
            Sprite crNorm = btnSmallCrimsonNormal != null ? btnSmallCrimsonNormal : btnMedCrimsonNormal;
            Sprite crHov = btnSmallCrimsonHover != null ? btnSmallCrimsonHover : btnMedCrimsonHover;
            Sprite crPrs = btnSmallCrimsonPressed != null ? btnSmallCrimsonPressed : btnMedCrimsonPressed;
            ApplyButtonSprites(menu.closeInspectTopRightButton, crNorm, crHov, crPrs, new Vector2(58f, 58f), 24f);

            TMP_Text xTxt = menu.closeInspectTopRightButton.GetComponentInChildren<TMP_Text>(true);
            if (xTxt != null)
            {
                xTxt.text = "X";
                xTxt.color = Color.white;
                RectTransform xRT = xTxt.GetComponent<RectTransform>();
                if (xRT != null)
                {
                    xRT.offsetMin = new Vector2(4f, 4f);
                    xRT.offsetMax = new Vector2(-4f, -4f);
                }
            }
        }
    }

    public void SkinActiveSettingsPanels()
    {
        if (cachedMenuCtrl == null) cachedMenuCtrl = FindFirstObjectByType<MainMenuController>();
        if (cachedUIManager == null) cachedUIManager = FindFirstObjectByType<UIManager>();

        if (cachedMenuCtrl != null && cachedMenuCtrl.settingsPanel != null)
        {
            SkinSingleSettingsPanel(cachedMenuCtrl.settingsPanel);
        }

        if (cachedUIManager != null && cachedUIManager.inGameSettingsModalPanel != null)
        {
            SkinSingleSettingsPanel(cachedUIManager.inGameSettingsModalPanel);
        }
    }

    private void SkinSingleSettingsPanel(GameObject panelRoot)
    {
        if (panelRoot == null) return;

        RectTransform rootRT = panelRoot.GetComponent<RectTransform>();
        if (rootRT != null)
        {
            rootRT.localScale = Vector3.one;
            if (rootRT.sizeDelta.x < 850f) rootRT.sizeDelta = new Vector2(1020f, 760f);
        }

        Image rootImg = panelRoot.GetComponent<Image>();
        if (rootImg != null && settingsPanelWithPlaque != null)
        {
            rootImg.sprite = settingsPanelWithPlaque;
            rootImg.color = Color.white;
            RemoveLegacyOutline(panelRoot);
        }

        Transform content = panelRoot.transform.Find("ModernSettings_Content");
        if (content == null) return;

        for (int i = 0; i < content.childCount; i++)
        {
            Transform row = content.GetChild(i);
            if (row == null || !row.name.StartsWith("Row_")) continue;

            Image rowBg = row.GetComponent<Image>();
            if (rowBg != null && optionRowBar != null)
            {
                rowBg.sprite = optionRowBar;
                rowBg.color = Color.white;
            }

            Transform prevB = row.Find("Btn_Prev");
            Transform nextB = row.Find("Btn_Next");
            if (prevB != null && nextB != null)
            {
                ApplyButtonSprites(prevB.GetComponent<Button>(), btnSmallSlateNormal, btnSmallSlateHover, btnSmallSlatePressed, Vector2.zero, 18f);
                ApplyButtonSprites(nextB.GetComponent<Button>(), btnSmallSlateNormal, btnSmallSlateHover, btnSmallSlatePressed, Vector2.zero, 18f);
            }

            Slider slider = row.GetComponentInChildren<Slider>(true);
            if (slider != null)
            {
                Image trackImg = slider.GetComponent<Image>();
                if (trackImg != null && sliderTrackEmpty != null)
                {
                    trackImg.sprite = sliderTrackEmpty;
                    trackImg.color = Color.white;
                }
                if (slider.fillRect != null)
                {
                    Image fillImg = slider.fillRect.GetComponent<Image>();
                    if (fillImg != null && sliderFillBarTeal != null)
                    {
                        fillImg.sprite = sliderFillBarTeal;
                        fillImg.color = Color.white;
                    }
                }
                if (slider.handleRect != null)
                {
                    Image handleImg = slider.handleRect.GetComponent<Image>();
                    if (handleImg != null && sliderThumbGold != null)
                    {
                        handleImg.sprite = sliderThumbGold;
                        handleImg.color = Color.white;
                    }
                }
            }
        }

        Transform resetT = content.Find("Btn_ResetDefaults");
        if (resetT != null)
            ApplyButtonSprites(resetT.GetComponent<Button>(), btnMedSlateNormal, btnMedSlateHover, btnMedSlatePressed, Vector2.zero, 16.5f);

        Transform closeT = content.Find("Btn_CloseSettings");
        if (closeT != null)
            ApplyButtonSprites(closeT.GetComponent<Button>(), btnMedTealNormal, btnMedTealHover, btnMedTealPressed, Vector2.zero, 17.5f);
    }

    private void SafeHideLegacyChild(Transform parent, string childName)
    {
        if (parent == null) return;
        Transform t = parent.Find(childName);
        if (t != null)
        {
            t.gameObject.SetActive(false);
        }
    }

    private void ApplyButtonSprites(Button btn, Sprite normalSpr, Sprite hoverSpr, Sprite pressedSpr, Vector2 size, float maxFontSize)
    {
        if (btn == null || normalSpr == null) return;

        RemoveLegacyOutline(btn.gameObject);

        // Sadece size > 0 verildiğinde ve butonun kendi boyutu yoksa uygula; sahnedeki buton boyutlarını ve yazı konumlarını EZME!
        RectTransform rt = btn.GetComponent<RectTransform>();
        if (rt != null && size.x > 0f && size.y > 0f && rt.sizeDelta.x < 10f)
        {
            rt.sizeDelta = size;
        }

        Image img = btn.GetComponent<Image>();
        if (img != null)
        {
            img.sprite = normalSpr;
            img.color = Color.white;
            img.type = Image.Type.Simple;
        }

        btn.transition = Selectable.Transition.SpriteSwap;
        btn.spriteState = new SpriteState
        {
            highlightedSprite = hoverSpr != null ? hoverSpr : normalSpr,
            pressedSprite = pressedSpr != null ? pressedSpr : normalSpr,
            selectedSprite = hoverSpr != null ? hoverSpr : normalSpr,
            disabledSprite = normalSpr
        };
    }

    private void SkinModalWindowFrame(GameObject modalObj, Sprite frameSprite)
    {
        if (modalObj == null || frameSprite == null) return;
        RemoveLegacyOutline(modalObj);
        Image bg = modalObj.GetComponent<Image>();
        if (bg != null)
        {
            bg.sprite = frameSprite;
            bg.color = Color.white;
        }
    }

    private void EnsureBannerBehindText(TMP_Text textComp, string bannerName, Sprite bannerSprite, Vector2 bannerSize)
    {
        if (textComp == null || bannerSprite == null || textComp.transform.parent == null) return;

        Transform parent = textComp.transform.parent;
        Transform existing = parent.Find(bannerName);
        GameObject bannerObj;
        RectTransform bannerRT;
        Image img;

        if (existing != null)
        {
            bannerObj = existing.gameObject;
            bannerObj.SetActive(true);
            bannerRT = bannerObj.GetComponent<RectTransform>();
            img = bannerObj.GetComponent<Image>();
        }
        else
        {
            bannerObj = new GameObject(bannerName, typeof(RectTransform), typeof(Image));
            bannerObj.transform.SetParent(parent, false);
            bannerRT = bannerObj.GetComponent<RectTransform>();
            img = bannerObj.GetComponent<Image>();
        }

        RectTransform textRT = textComp.GetComponent<RectTransform>();
        bannerRT.anchorMin = textRT.anchorMin;
        bannerRT.anchorMax = textRT.anchorMax;
        bannerRT.pivot = textRT.pivot;
        bannerRT.anchoredPosition = textRT.anchoredPosition;
        bannerRT.sizeDelta = bannerSize;

        if (img != null)
        {
            img.sprite = bannerSprite;
            img.color = Color.white;
            img.raycastTarget = false;
        }

        int txtIdx = textComp.transform.GetSiblingIndex();
        bannerObj.transform.SetSiblingIndex(Mathf.Max(0, txtIdx));
        textComp.transform.SetSiblingIndex(bannerObj.transform.GetSiblingIndex() + 1);
    }

    private void RemoveLegacyOutline(GameObject obj)
    {
        if (obj == null) return;
        Outline[] outlines = obj.GetComponents<Outline>();
        for (int i = 0; i < outlines.Length; i++)
        {
            if (outlines[i] != null)
            {
                outlines[i].enabled = false;
            }
        }
    }

    private string ClassifyButtonRole(Button btn)
    {
        if (btn == null) return "NEUTRAL";
        string n = btn.gameObject.name.ToLowerInvariant();
        TMP_Text t = btn.GetComponentInChildren<TMP_Text>(true);
        string txt = t != null && t.text != null ? t.text.ToUpperInvariant() : "";

        if (n.Contains("quit") || n.Contains("exit") || n.Contains("close") || n.Contains("cancel") ||
            n.Contains("mainmenu") || txt.Contains("ÇIKIŞ") || txt.Contains("QUIT") ||
            txt.Contains("KAPAT") || txt.Contains("İPTAL") || txt.Contains("ANA MENÜ"))
        {
            return "DANGER";
        }

        if (n.Contains("single") || n.Contains("multi") || n.Contains("start") || n.Contains("ready") ||
            n.Contains("confirm") || n.Contains("join") || n.Contains("resume") || n.Contains("playagain") ||
            txt.Contains("OYUNCULU") || txt.Contains("BAŞLAT") || txt.Contains("HAZIR") ||
            txt.Contains("SEÇ") || txt.Contains("ONAYLA") || txt.Contains("KATIL") || txt.Contains("DEVAM"))
        {
            return "PRIMARY";
        }

        return "NEUTRAL";
    }

#if UNITY_EDITOR
    [MenuItem("Tools/ChaosAndChance/3. YENİ FIGMA UI KİTİNİ SAHNEYE OTOMATİK KUR VE BAĞLA", false, 12)]
    public static void EditorInstallFigmaUIKit()
    {
        ChaosChanceUIThemeInstaller installer = FindFirstObjectByType<ChaosChanceUIThemeInstaller>();
        if (installer == null)
        {
            GameObject go = new GameObject("ChaosChance_UIThemeInstaller");
            installer = go.AddComponent<ChaosChanceUIThemeInstaller>();
        }

        installer.AutoLoadSpritesFromFolder();
        installer.ApplyCompleteThemeToCurrentScene(true);

        EditorUtility.SetDirty(installer);
        EditorSceneManager.MarkSceneDirty(installer.gameObject.scene);
        Selection.activeGameObject = installer.gameObject;

        Debug.Log("[ChaosChanceUIThemeInstaller] Altınım, Ortak Kasa, Ruh İkonları ve Can Barı hizalamaları başarıyla uygulandı!");
    }

    [ContextMenu("1. Klasördeki Tüm PNG'leri Otomatik Sprite Yap ve Yükle")]
    public void AutoLoadSpritesFromFolder()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D");

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string lowerPath = path.Replace("\\", "/").ToLowerInvariant();
            bool isTargetIcon = lowerPath.Contains("ui-ux") || lowerPath.Contains("altinim") || lowerPath.Contains("ortakkasa") || lowerPath.Contains("soul") || lowerPath.Contains("ruh");
            if (!isTargetIcon) continue;

            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null && (ti.textureType != TextureImporterType.Sprite || ti.textureCompression != TextureImporterCompression.Uncompressed || !ti.isReadable))
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.isReadable = true;
                ti.mipmapEnabled = false;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }
        }

        Dictionary<string, Sprite> loaded = new Dictionary<string, Sprite>();
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string lowerPath = path.Replace("\\", "/").ToLowerInvariant();
            bool isTargetIcon = lowerPath.Contains("ui-ux") || lowerPath.Contains("altinim") || lowerPath.Contains("ortakkasa") || lowerPath.Contains("soul") || lowerPath.Contains("ruh");
            if (!isTargetIcon) continue;

            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp != null)
            {
                string cleanName = sp.name.ToLowerInvariant().Replace("@4x", "").Replace("@2x", "").Trim();
                loaded[cleanName] = sp;
            }
        }

        Sprite FindSpr(params string[] keywords)
        {
            foreach (var kvp in loaded)
            {
                bool allMatch = true;
                foreach (string kw in keywords)
                {
                    if (!kvp.Key.Contains(kw.ToLowerInvariant()))
                    {
                        allMatch = false;
                        break;
                    }
                }
                if (allMatch) return kvp.Value;
            }
            return null;
        }

        personalGoldIcon = FindSpr("altinim") ?? FindSpr("icon_gold") ?? personalGoldIcon;
        sharedVaultIcon = FindSpr("ortakkasa") ?? FindSpr("shared_gold") ?? sharedVaultIcon;
        soulCurrencyIcon = FindSpr("icon_ruh") ?? FindSpr("icon_soul") ?? soulCurrencyIcon;

        customHealthBarTrack = FindSpr("health_bar", "track") ?? customHealthBarTrack;
        customHealthBarFill = FindSpr("health_bar", "fill") ?? customHealthBarFill;
        customComboPlaque = FindSpr("combo", "plaque") ?? FindSpr("combo", "banner") ?? customComboPlaque;
        customComboBarFill = FindSpr("combo", "fill") ?? customComboBarFill;

        btnLargeTealNormal = FindSpr("btn_large", "teal", "normal");
        btnLargeTealHover = FindSpr("btn_large", "teal", "hover");
        btnLargeTealPressed = FindSpr("btn_large", "teal", "pressed");

        btnLargeSlateNormal = FindSpr("btn_large", "slate", "normal");
        btnLargeSlateHover = FindSpr("btn_large", "slate", "hover");
        btnLargeSlatePressed = FindSpr("btn_large", "slate", "pressed");

        btnLargeCrimsonNormal = FindSpr("btn_large", "crimson", "normal");
        btnLargeCrimsonHover = FindSpr("btn_large", "crimson", "hover");
        btnLargeCrimsonPressed = FindSpr("btn_large", "crimson", "pressed");

        btnMedTealNormal = FindSpr("btn_medium", "teal", "normal");
        btnMedTealHover = FindSpr("btn_medium", "teal", "hover");
        btnMedTealPressed = FindSpr("btn_medium", "teal", "pressed");

        btnMedSlateNormal = FindSpr("btn_medium", "slate", "normal");
        btnMedSlateHover = FindSpr("btn_medium", "slate", "hover");
        btnMedSlatePressed = FindSpr("btn_medium", "slate", "pressed");

        btnMedCrimsonNormal = FindSpr("btn_medium", "crimson", "normal");
        btnMedCrimsonHover = FindSpr("btn_medium", "crimson", "hover");
        btnMedCrimsonPressed = FindSpr("btn_medium", "crimson", "pressed");

        btnSmallTealNormal = FindSpr("btn_small", "teal", "normal");
        btnSmallTealHover = FindSpr("btn_small", "teal", "hover");
        btnSmallTealPressed = FindSpr("btn_small", "teal", "pressed");

        btnSmallSlateNormal = FindSpr("btn_small", "slate", "normal");
        btnSmallSlateHover = FindSpr("btn_small", "slate", "hover");
        btnSmallSlatePressed = FindSpr("btn_small", "slate", "pressed");

        btnSmallCrimsonNormal = FindSpr("btn_small", "crimson", "normal");
        btnSmallCrimsonHover = FindSpr("btn_small", "crimson", "hover");
        btnSmallCrimsonPressed = FindSpr("btn_small", "crimson", "pressed");

        settingsPanelWithPlaque = FindSpr("settings_panel", "bg") ?? FindSpr("settings_panel", "plaque") ?? FindSpr("settings_panel");
        settingsPanelFrameOnly = FindSpr("settings_panel", "frame") ?? settingsPanelWithPlaque;
        headerPlaqueGems = FindSpr("header_plaque");
        optionRowBar = FindSpr("option_row");
        sliderTrackEmpty = FindSpr("slider_track", "empty") ?? FindSpr("slider_track");
        sliderTrackFilled = FindSpr("slider_track", "fill");
        sliderFillBarTeal = FindSpr("slider_fill");
        sliderThumbGold = FindSpr("slider_thumb", "gold") ?? FindSpr("thumb", "gold");
        sliderThumbIron = FindSpr("slider_thumb", "iron") ?? FindSpr("thumb", "iron");

        scoreBoardFrame = FindSpr("stats_board") ?? FindSpr("score_board");
        playerCardReady = FindSpr("player_card", "ready");
        playerCardNormal = FindSpr("player_card", "normal") ?? FindNonReady(loaded, "player_card");
        portraitFrameReady = FindSpr("portrait_frame", "ready");
        portraitFrameNormal = FindSpr("portrait_frame", "normal") ?? FindNonReady(loaded, "portrait_frame");
        nameBannerReady = FindSpr("name_banner", "ready");
        nameBannerNormal = FindSpr("name_banner", "normal") ?? FindNonReady(loaded, "name_banner");
        killCounterPlaque = FindSpr("kill_plaque") ?? FindSpr("kill_counter");
        statsHeaderBanner = FindSpr("stats_header");
        statsTablet15Rows = FindSpr("stats_tablet");

        EditorUtility.SetDirty(this);
    }

    private Sprite FindNonReady(Dictionary<string, Sprite> dict, string prefix)
    {
        foreach (var kvp in dict)
        {
            if (kvp.Key.Contains(prefix) && !kvp.Key.Contains("ready"))
                return kvp.Value;
        }
        return null;
    }
#endif
}

#if UNITY_EDITOR
[CustomEditor(typeof(ChaosChanceUIThemeInstaller))]
public class ChaosChanceUIThemeInstallerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        ChaosChanceUIThemeInstaller script = (ChaosChanceUIThemeInstaller)target;

        EditorGUILayout.Space(12);
        GUI.backgroundColor = new Color(0.25f, 0.90f, 0.78f);
        if (GUILayout.Button("1. KLASÖRDEKİ PNG VE İKONLARI OTOMATİK BUL VE YÜKLE", GUILayout.Height(36)))
        {
            script.AutoLoadSpritesFromFolder();
        }

        GUI.backgroundColor = new Color(1f, 0.78f, 0.25f);
        if (GUILayout.Button("2. TÜM SAHNEYE YENİ UI TASARIMLARINI ŞİMDİ UYGULA", GUILayout.Height(40)))
        {
            script.ApplyCompleteThemeToCurrentScene(false);
            EditorSceneManager.MarkSceneDirty(script.gameObject.scene);
        }
        GUI.backgroundColor = Color.white;
    }
}
#endif