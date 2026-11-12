#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[ExecuteAlways]
public class ChaosChanceUIThemeInstaller : MonoBehaviour
{
    public static ChaosChanceUIThemeInstaller Instance;

    [Header("Otomatik Kurulum Klasörü")]
    public string uiAssetFolderPath = "Assets/_Project/Assets/UI-UX";

    [Header("Ana Menü Sol Hizalama (UX) Ayarlarý")]
    [Tooltip("Açýksa Ana Menüdeki 4 ana butonu sol tarafa hizalar. 64 karelik Ýkon/Logo objesine ASLA dokunmaz!")]
    public bool alignMainMenuButtonsToLeft = true;
    public Vector2 leftMenuStartPos = new Vector2(-560f, -20f);
    public float leftMenuButtonSpacing = 84f;

    [Header("1. Large Main Menu Buttons (340x76)")]
    public Sprite btnLargeTealNormal;
    public Sprite btnLargeTealHover;
    public Sprite btnLargeTealPressed;

    public Sprite btnLargeSlateNormal;
    public Sprite btnLargeSlateHover;
    public Sprite btnLargeSlatePressed;

    public Sprite btnLargeCrimsonNormal;
    public Sprite btnLargeCrimsonHover;
    public Sprite btnLargeCrimsonPressed;

    [Header("2. Medium Action Buttons (220x58)")]
    public Sprite btnMedTealNormal;
    public Sprite btnMedTealHover;
    public Sprite btnMedTealPressed;

    public Sprite btnMedSlateNormal;
    public Sprite btnMedSlateHover;
    public Sprite btnMedSlatePressed;

    public Sprite btnMedCrimsonNormal;
    public Sprite btnMedCrimsonHover;
    public Sprite btnMedCrimsonPressed;

    [Header("3. Small Arrow / Icon Buttons (56x56)")]
    public Sprite btnSmallTealNormal;
    public Sprite btnSmallTealHover;
    public Sprite btnSmallTealPressed;

    public Sprite btnSmallSlateNormal;
    public Sprite btnSmallSlateHover;
    public Sprite btnSmallSlatePressed;

    public Sprite btnSmallCrimsonNormal;
    public Sprite btnSmallCrimsonHover;
    public Sprite btnSmallCrimsonPressed;

    [Header("4. Slider & Settings Modal Kit (1020x760 Ferah Boyut)")]
    public Sprite settingsPanelWithPlaque;
    public Sprite settingsPanelFrameOnly;
    public Sprite headerPlaqueGems;
    public Sprite optionRowBar;
    public Sprite sliderTrackEmpty;
    public Sprite sliderTrackFilled;
    public Sprite sliderFillBarTeal;
    public Sprite sliderThumbGold;
    public Sprite sliderThumbIron;

    [Header("5. TAB Score & Stats Board Kit (1260x700 Ferah Boyut)")]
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
    private string lastFormattedTabText = "";

    private void Awake()
    {
        Instance = this;
        DisableLegacyOverriders();
    }

    private void OnEnable()
    {
        Instance = this;
        GameSettingsManager.OnSettingsChanged -= SkinActiveSettingsPanels;
        GameSettingsManager.OnSettingsChanged += SkinActiveSettingsPanels;
    }

    private void OnDisable()
    {
        GameSettingsManager.OnSettingsChanged -= SkinActiveSettingsPanels;
    }

    private void Start()
    {
        DisableLegacyOverriders();
        ApplyCompleteThemeToCurrentScene();
    }

    private void LateUpdate()
    {
        DisableLegacyOverriders();

        if (cachedMenuCtrl == null) cachedMenuCtrl = FindFirstObjectByType<MainMenuController>();
        if (cachedUIManager == null) cachedUIManager = FindFirstObjectByType<UIManager>();

        if (cachedMenuCtrl != null)
        {
            EnforceMainMenuLiveStates(cachedMenuCtrl);
        }

        if (cachedUIManager != null)
        {
            EnforceInGameLiveStates(cachedUIManager);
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

    public void ApplyCompleteThemeToCurrentScene()
    {
        DisableLegacyOverriders();

        cachedMenuCtrl = FindFirstObjectByType<MainMenuController>();
        cachedUIManager = FindFirstObjectByType<UIManager>();

        if (cachedMenuCtrl != null)
        {
            SkinMainMenuAndLobby(cachedMenuCtrl);
        }

        if (cachedUIManager != null)
        {
            SkinInGameHUDAndModals(cachedUIManager);
        }

        SkinActiveSettingsPanels();
    }

    // =========================================================================================
    // 1. ANA MENÜ VE LOBÝ (KARAKTER PORTRELERÝNÝN GÖRÜNME SORUNUNU %100 ÇÖZER)
    // =========================================================================================
    private void SkinMainMenuAndLobby(MainMenuController menu)
    {
        if (menu == null) return;

        // A) ANA MENÜ 4 ANA BUTON (64 KARELÝK LOGO/ÝKONA ASLA DOKUNMAZ!)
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

            mainBtns.Sort((a, b) => b.GetComponent<RectTransform>().anchoredPosition.y.CompareTo(a.GetComponent<RectTransform>().anchoredPosition.y));

            for (int i = 0; i < mainBtns.Count; i++)
            {
                Button btn = mainBtns[i];
                RectTransform rt = btn.GetComponent<RectTransform>();

                if (alignMainMenuButtonsToLeft && rt != null)
                {
                    rt.anchorMin = new Vector2(0.5f, 0.5f);
                    rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    float posY = leftMenuStartPos.y - (i * leftMenuButtonSpacing);
                    rt.anchoredPosition = new Vector2(leftMenuStartPos.x, posY);
                }

                string kind = ClassifyButtonRole(btn);
                if (kind == "DANGER")
                    ApplyButtonSprites(btn, btnLargeCrimsonNormal, btnLargeCrimsonHover, btnLargeCrimsonPressed, new Vector2(310f, 68f), 20f);
                else if (kind == "PRIMARY" || i == 0 || i == 1)
                    ApplyButtonSprites(btn, btnLargeTealNormal, btnLargeTealHover, btnLargeTealPressed, new Vector2(310f, 68f), 20f);
                else
                    ApplyButtonSprites(btn, btnLargeSlateNormal, btnLargeSlateHover, btnLargeSlatePressed, new Vector2(310f, 68f), 20f);
            }
        }

        // B) SAÐDAKÝ KARAKTER SEÇÝM IZGARASI (ÇERÇEVE ARKADA, KARAKTER RESMÝ ÖNDE!)
        HashSet<Button> gridBtns = new HashSet<Button>();
        if (menu.characterFrameButtons != null)
        {
            foreach (Button b in menu.characterFrameButtons)
            {
                if (b == null) continue;
                gridBtns.Add(b);
                SetupCharacterGridButtonWithVisiblePortrait(b);
            }
        }

        // C) LOBÝ SOL ÜSTTEKÝ PLAYER 1..4 YUVALARI (ÇERÇEVE ARKADA, SEÇÝLEN KARAKTER ÖNDE!)
        if (menu.playerSlotPortraitImages != null)
        {
            for (int i = 0; i < menu.playerSlotPortraitImages.Length; i++)
            {
                SetupLobbyPlayerSlotWithVisiblePortrait(menu, i);
            }
        }

        // D) ODA AYARLARI VE KARAKTER ÝNCELEME PANELÝ
        FixAndSkinRoomSetupModal(menu);
        EnforceCharacterInspectPanelTheme(menu);

        // E) DÝÐER LOBÝ VE MODAL BUTONLARI
        Canvas rootCanvas = menu.GetComponentInParent<Canvas>();
        if (rootCanvas == null) rootCanvas = FindFirstObjectByType<Canvas>();
        if (rootCanvas != null)
        {
            Button[] allBtns = rootCanvas.GetComponentsInChildren<Button>(true);
            foreach (Button btn in allBtns)
            {
                if (btn == null || gridBtns.Contains(btn)) continue;
                if (menu.mainPanel != null && btn.transform.parent == menu.mainPanel.transform) continue;
                if (menu.settingsPanel != null && btn.transform.IsChildOf(menu.settingsPanel.transform)) continue;
                if (btn == menu.capacity2Button || btn == menu.capacity3Button || btn == menu.capacity4Button) continue;

                RectTransform rt = btn.GetComponent<RectTransform>();
                Vector2 curSize = rt != null ? rt.sizeDelta : new Vector2(200f, 52f);
                Vector2 targetSize = new Vector2(Mathf.Clamp(curSize.x, 155f, 250f), Mathf.Clamp(curSize.y, 44f, 56f));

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

    // Saðdaki karakter seçim butonlarýnda: Siyah dolgulu üst çerçeveyi SÝLER, 
    // taþ çerçeveyi ARKAYA koyar ve karakter resmini ÖNDE (içeride) gösterir!
    private void SetupCharacterGridButtonWithVisiblePortrait(Button btn)
    {
        if (btn == null) return;
        RemoveLegacyOutline(btn.gameObject);

        // Eski sürümde eklenen ve karakterin üstünü kapatan OuterStoneFrame_Overlay varsa hemen sil!
        Transform oldBlockingOverlay = btn.transform.Find("OuterStoneFrame_Overlay");
        if (oldBlockingOverlay != null)
        {
            if (Application.isPlaying) Destroy(oldBlockingOverlay.gameObject);
            else DestroyImmediate(oldBlockingOverlay.gameObject);
        }

        RectTransform btnRT = btn.GetComponent<RectTransform>();
        if (btnRT != null && btnRT.sizeDelta.x < 96f)
        {
            btnRT.sizeDelta = new Vector2(108f, 108f);
        }

        // MainMenuController.FindPortraitImageOnButton ilk alt Image'ý portre olarak kullanýr.
        // Eðer butonun altýnda ayrý bir PortraitChild_Image yoksa hemen oluþtur ve mevcut karakter resmini ona aktar!
        Image rootImg = btn.GetComponent<Image>();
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
            GameObject pObj = new GameObject("PortraitChild_Image");
            pObj.transform.SetParent(btn.transform, false);
            childPortraitImg = pObj.AddComponent<Image>();
            if (rootImg != null && rootImg.sprite != null && rootImg.sprite != portraitFrameNormal && rootImg.sprite != portraitFrameReady)
            {
                childPortraitImg.sprite = rootImg.sprite;
            }
        }

        // 1. Dýþ Butonun Kendisi = Taþ Çerçeve (ARKADA DURUR)
        if (rootImg != null && portraitFrameNormal != null)
        {
            rootImg.sprite = portraitFrameNormal;
            rootImg.color = Color.white;
            rootImg.type = Image.Type.Simple;
        }

        btn.transition = Selectable.Transition.SpriteSwap;
        btn.spriteState = new SpriteState
        {
            highlightedSprite = portraitFrameReady != null ? portraitFrameReady : portraitFrameNormal,
            pressedSprite = portraitFrameReady != null ? portraitFrameReady : portraitFrameNormal,
            selectedSprite = portraitFrameReady != null ? portraitFrameReady : portraitFrameNormal
        };

        // 2. Alt Obje = Karakterin Portre Fotoðrafý (ÖNDE Ve Çerçevenin Tam Ýçinde Durur!)
        if (childPortraitImg != null)
        {
            RectTransform pRT = childPortraitImg.GetComponent<RectTransform>();
            pRT.anchorMin = Vector2.zero;
            pRT.anchorMax = Vector2.one;
            pRT.offsetMin = new Vector2(12f, 12f);
            pRT.offsetMax = new Vector2(-12f, -12f);
            childPortraitImg.preserveAspect = true;
            childPortraitImg.color = Color.white;
            childPortraitImg.raycastTarget = false;
            childPortraitImg.transform.SetAsLastSibling();
        }
    }

    // Lobi sol üstteki Player 1..4 yuvalarýnda: Siyah dolgulu SlotStoneFrontRim'i SÝLER,
    // Taþ çerçeveyi ARKAYA koyar ve seçilen karakterin fotoðrafýný ÖNDE gösterir!
    private void SetupLobbyPlayerSlotWithVisiblePortrait(MainMenuController menu, int slotIdx)
    {
        if (menu == null || menu.playerSlotPortraitImages == null || slotIdx >= menu.playerSlotPortraitImages.Length) return;
        Image slotImg = menu.playerSlotPortraitImages[slotIdx];
        if (slotImg == null) return;

        RemoveLegacyOutline(slotImg.gameObject);

        // Eski sürümde karakterin üstünü kapatan SlotStoneFrontRim varsa hemen sil!
        Transform oldBlockingRim = slotImg.transform.Find("SlotStoneFrontRim");
        if (oldBlockingRim != null)
        {
            if (Application.isPlaying) Destroy(oldBlockingRim.gameObject);
            else DestroyImmediate(oldBlockingRim.gameObject);
        }

        RectTransform slotRT = slotImg.GetComponent<RectTransform>();
        if (slotRT != null)
        {
            slotRT.sizeDelta = new Vector2(92f, 92f);
            if (slotIdx > 0 && menu.playerSlotPortraitImages[0] != null)
            {
                RectTransform firstRT = menu.playerSlotPortraitImages[0].GetComponent<RectTransform>();
                slotRT.anchoredPosition = firstRT.anchoredPosition + new Vector2(slotIdx * 134f, 0f);
            }
        }

        // 1. Arka Plan Taþ Çerçeve (SlotStoneBackdrop): Karakter resminin (slotImg) biraz dýþýna taþar (-12px)
        // Böylece slotImg karakter fotoðrafýný çizdiðinde taþ çerçeve etrafýnda tam görünür!
        Transform bgFrame = slotImg.transform.Find("SlotStoneBackdrop");
        if (bgFrame == null)
        {
            GameObject bgObj = new GameObject("SlotStoneBackdrop");
            bgObj.transform.SetParent(slotImg.transform, false);
            bgFrame = bgObj.transform;
            bgObj.AddComponent<RectTransform>();
            bgObj.AddComponent<Image>();
        }

        bgFrame.SetAsFirstSibling();
        RectTransform bgRT = bgFrame.GetComponent<RectTransform>();
        bgRT.anchorMin = Vector2.zero;
        bgRT.anchorMax = Vector2.one;
        bgRT.offsetMin = new Vector2(-13f, -13f);
        bgRT.offsetMax = new Vector2(13f, 13f);

        Image bgImg = bgFrame.GetComponent<Image>();
        bgImg.sprite = portraitFrameNormal;
        bgImg.color = Color.white;
        bgImg.raycastTarget = false;

        // 2. Üstteki "Player 1" Yazýsý ve Taþ Ýsim Plakasý
        if (menu.playerSlotNameTexts != null && slotIdx < menu.playerSlotNameTexts.Length && menu.playerSlotNameTexts[slotIdx] != null)
        {
            TextMeshProUGUI nameTxt = menu.playerSlotNameTexts[slotIdx];
            RectTransform nRT = nameTxt.GetComponent<RectTransform>();
            nRT.anchoredPosition = new Vector2(0f, 18f);
            nRT.sizeDelta = new Vector2(124f, 28f);
            nameTxt.fontSize = 13.5f;
            nameTxt.color = Color.white;
            EnsureBannerBehindText(nameTxt, "LobbyNameBanner_BG", nameBannerNormal, new Vector2(128f, 32f));
        }

        // Eski düz yeþil çizgileri gizle
        if (menu.playerSlotReadyBorders != null && slotIdx < menu.playerSlotReadyBorders.Length && menu.playerSlotReadyBorders[slotIdx] != null)
        {
            Image[] oldEdges = menu.playerSlotReadyBorders[slotIdx].GetComponentsInChildren<Image>(true);
            foreach (Image e in oldEdges)
            {
                if (e != null) e.enabled = false;
            }
        }
    }

    private void FixAndSkinRoomSetupModal(MainMenuController menu)
    {
        if (menu == null || menu.roomSetupModalPanel == null) return;

        RectTransform modalRT = menu.roomSetupModalPanel.GetComponent<RectTransform>();
        if (modalRT != null) modalRT.sizeDelta = new Vector2(540f, 390f);

        SkinModalWindowFrame(menu.roomSetupModalPanel, settingsPanelWithPlaque);

        Transform titleT = menu.roomSetupModalPanel.transform.Find("ModalTitle_Text");
        if (titleT != null)
        {
            RectTransform tRT = titleT.GetComponent<RectTransform>();
            if (tRT != null) tRT.anchoredPosition = new Vector2(0f, 166f);
        }

        Button[] capBtns = { menu.capacity2Button, menu.capacity3Button, menu.capacity4Button };
        float[] xPositions = { -152f, 0f, 152f };

        int currentCap = GameSessionManager.Instance != null ? GameSessionManager.Instance.maxPlayers : 2;

        for (int i = 0; i < capBtns.Length; i++)
        {
            Button b = capBtns[i];
            if (b == null) continue;

            RectTransform bRT = b.GetComponent<RectTransform>();
            if (bRT != null)
            {
                bRT.anchoredPosition = new Vector2(xPositions[i], 32f);
                bRT.sizeDelta = new Vector2(140f, 48f);
            }

            bool isSelected = (currentCap == i + 2);
            if (isSelected)
                ApplyButtonSprites(b, btnMedTealNormal, btnMedTealHover, btnMedTealPressed, new Vector2(140f, 48f), 16f);
            else
                ApplyButtonSprites(b, btnMedSlateNormal, btnMedSlateHover, btnMedSlatePressed, new Vector2(140f, 48f), 16f);
        }

        if (menu.privacyToggleButton != null)
        {
            ApplyButtonSprites(menu.privacyToggleButton, btnMedSlateNormal, btnMedSlateHover, btnMedSlatePressed, new Vector2(280f, 50f), 16.5f);
        }
        if (menu.confirmRoomSetupButton != null)
        {
            RectTransform cRT = menu.confirmRoomSetupButton.GetComponent<RectTransform>();
            if (cRT != null) cRT.anchoredPosition = new Vector2(-115f, -135f);
            ApplyButtonSprites(menu.confirmRoomSetupButton, btnMedTealNormal, btnMedTealHover, btnMedTealPressed, new Vector2(205f, 52f), 17f);
        }
        if (menu.closeRoomSetupButton != null)
        {
            RectTransform clRT = menu.closeRoomSetupButton.GetComponent<RectTransform>();
            if (clRT != null) clRT.anchoredPosition = new Vector2(115f, -135f);
            ApplyButtonSprites(menu.closeRoomSetupButton, btnMedCrimsonNormal, btnMedCrimsonHover, btnMedCrimsonPressed, new Vector2(205f, 52f), 17f);
        }
    }

    private void EnforceCharacterInspectPanelTheme(MainMenuController menu)
    {
        if (menu == null || menu.characterInspectPanel == null) return;

        GameObject panel = menu.characterInspectPanel;
        RemoveLegacyOutline(panel);

        Image panelBg = panel.GetComponent<Image>();
        if (panelBg != null && (settingsPanelFrameOnly != null || settingsPanelWithPlaque != null))
        {
            panelBg.sprite = settingsPanelFrameOnly != null ? settingsPanelFrameOnly : settingsPanelWithPlaque;
            panelBg.color = Color.white;
        }

        // Sol 3D Önizleme Ekraný: Üstünü kapatan Preview3D_StoneFrame varsa sil!
        if (menu.preview3DRawImage != null)
        {
            RemoveLegacyOutline(menu.preview3DRawImage.gameObject);
            Transform oldRawFrame = menu.preview3DRawImage.transform.Find("Preview3D_StoneFrame");
            if (oldRawFrame != null)
            {
                if (Application.isPlaying) Destroy(oldRawFrame.gameObject);
                else DestroyImmediate(oldRawFrame.gameObject);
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

        Button[] btns = panel.GetComponentsInChildren<Button>(true);
        foreach (Button b in btns)
        {
            if (b == null) continue;
            if (b == menu.confirmCharacterButton)
                ApplyButtonSprites(b, btnMedTealNormal, btnMedTealHover, btnMedTealPressed, new Vector2(215f, 54f), 17.5f);
            else
                ApplyButtonSprites(b, btnMedCrimsonNormal, btnMedCrimsonHover, btnMedCrimsonPressed, new Vector2(215f, 54f), 17.5f);
        }
    }

    private void EnforceMainMenuLiveStates(MainMenuController menu)
    {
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

        // Lobi Player 1..4 yuvalarýnda karakter seçildiðinde resmin %100 görünmesini saðla!
        if (menu.playerSlotPortraitImages != null && GameSessionManager.Instance != null)
        {
            for (int i = 0; i < menu.playerSlotPortraitImages.Length; i++)
            {
                Image slotImg = menu.playerSlotPortraitImages[i];
                if (slotImg == null || !slotImg.gameObject.activeInHierarchy) continue;

                CharacterData chosenChar = GameSessionManager.Instance.lobbyPlayerCharacters != null && i < GameSessionManager.Instance.lobbyPlayerCharacters.Length
                    ? GameSessionManager.Instance.lobbyPlayerCharacters[i]
                    : null;
                if (i == GameSessionManager.Instance.localPlayerSlotIndex && chosenChar == null)
                    chosenChar = GameSessionManager.Instance.selectedCharacter;

                bool hasCharacter = (chosenChar != null && slotImg.sprite != null);
                bool isReady = GameSessionManager.Instance.GetPlayerReady(i);

                // Karakter seçildiyse fotoðrafý tam parlak (Color.white) göster, seçilmediyse þeffaf yap ki arkadaki taþ çerçeve görünsün!
                slotImg.color = hasCharacter ? Color.white : new Color(1f, 1f, 1f, 0f);

                Transform bgFrame = slotImg.transform.Find("SlotStoneBackdrop");
                if (bgFrame != null)
                {
                    bgFrame.SetAsFirstSibling();
                    Image bgImg = bgFrame.GetComponent<Image>();
                    if (bgImg != null)
                    {
                        bgImg.sprite = (isReady && portraitFrameReady != null) ? portraitFrameReady : portraitFrameNormal;
                        bgImg.color = Color.white;
                    }
                }

                if (menu.playerSlotNameTexts != null && i < menu.playerSlotNameTexts.Length && menu.playerSlotNameTexts[i] != null)
                {
                    TextMeshProUGUI nameTxt = menu.playerSlotNameTexts[i];
                    Transform bannerBg = slotImg.transform.Find("LobbyNameBanner_BG");
                    if (bannerBg != null)
                    {
                        Image bImg = bannerBg.GetComponent<Image>();
                        if (bImg != null)
                            bImg.sprite = (isReady && nameBannerReady != null) ? nameBannerReady : nameBannerNormal;
                    }
                    nameTxt.transform.SetAsLastSibling();
                }
            }
        }
    }

    // =========================================================================================
    // 2. OYUN ÝÇÝ: TAB PANELÝ (5. FOTOÐRAFA BÝREBÝR UYUMLU) & SAÐ ALT HUD (PORTRE GÖRÜNÜR)
    // =========================================================================================
    private void SkinInGameHUDAndModals(UIManager ui)
    {
        if (ui == null) return;

        SkinTabScoreBoardPerfectly(ui);
        SkinBottomRightPlayerHUD(ui);

        SkinModalWindowFrame(ui.pauseMenuModalPanel, settingsPanelWithPlaque);
        SkinModalWindowFrame(ui.confirmLeaveModalPanel, settingsPanelFrameOnly != null ? settingsPanelFrameOnly : settingsPanelWithPlaque);
        SkinModalWindowFrame(ui.gameOverModalPanel, settingsPanelWithPlaque);

        ApplyButtonSprites(ui.pauseResumeButton, btnMedTealNormal, btnMedTealHover, btnMedTealPressed, new Vector2(240f, 56f), 17.5f);
        ApplyButtonSprites(ui.pauseSettingsButton, btnMedSlateNormal, btnMedSlateHover, btnMedSlatePressed, new Vector2(240f, 56f), 17.5f);
        ApplyButtonSprites(ui.pauseMainMenuButton, btnMedCrimsonNormal, btnMedCrimsonHover, btnMedCrimsonPressed, new Vector2(240f, 56f), 17.5f);

        ApplyButtonSprites(ui.confirmLeaveYesButton, btnMedCrimsonNormal, btnMedCrimsonHover, btnMedCrimsonPressed, new Vector2(195f, 54f), 17.5f);
        ApplyButtonSprites(ui.confirmLeaveNoButton, btnMedTealNormal, btnMedTealHover, btnMedTealPressed, new Vector2(195f, 54f), 17.5f);

        ApplyButtonSprites(ui.playAgainButton, btnMedTealNormal, btnMedTealHover, btnMedTealPressed, new Vector2(215f, 56f), 17.5f);
        ApplyButtonSprites(ui.returnToLobbyButton, btnMedSlateNormal, btnMedSlateHover, btnMedSlatePressed, new Vector2(215f, 56f), 17.5f);
    }

    // 1. ve 5. Fotoðraftaki TAB Panelini Figma Tasarýmýyla (%100 Birebir) Hizalar
    private void SkinTabScoreBoardPerfectly(UIManager ui)
    {
        if (ui == null || ui.tabStatsPanel == null) return;

        // Paneli daha ferah ve büyük yap (1260 x 700)
        RectTransform tabRT = ui.tabStatsPanel.GetComponent<RectTransform>();
        if (tabRT != null) tabRT.sizeDelta = new Vector2(1260f, 700f);

        Image tabBg = ui.tabStatsPanel.GetComponent<Image>();
        if (tabBg != null && scoreBoardFrame != null)
        {
            tabBg.sprite = scoreBoardFrame;
            tabBg.color = Color.white;
        }

        // SOL BÖLÜM: 4 OYUNCU KARTI (5. Fotoðraftaki gibi kartlarýn kendi iç yuvalarý kullanýlýr!)
        Transform leftContainer = ui.tabStatsPanel.transform.Find("LeftPlayersContainer");
        if (leftContainer != null)
        {
            RectTransform leftRT = leftContainer.GetComponent<RectTransform>();
            if (leftRT != null)
            {
                leftRT.anchorMin = new Vector2(0.032f, 0.055f);
                leftRT.anchorMax = new Vector2(0.455f, 0.945f);
                leftRT.offsetMin = Vector2.zero;
                leftRT.offsetMax = Vector2.zero;
            }
        }

        Vector2[] cardMins = {
            new Vector2(0.01f, 0.515f),
            new Vector2(0.51f, 0.515f),
            new Vector2(0.01f, 0.015f),
            new Vector2(0.51f, 0.015f)
        };
        Vector2[] cardMaxs = {
            new Vector2(0.49f, 0.985f),
            new Vector2(0.99f, 0.985f),
            new Vector2(0.49f, 0.485f),
            new Vector2(0.99f, 0.485f)
        };

        if (ui.tabPlayerSlotCards != null)
        {
            for (int i = 0; i < ui.tabPlayerSlotCards.Length; i++)
            {
                GameObject card = ui.tabPlayerSlotCards[i];
                if (card == null) continue;

                RectTransform cRT = card.GetComponent<RectTransform>();
                if (cRT != null && i < 4)
                {
                    cRT.anchorMin = cardMins[i];
                    cRT.anchorMax = cardMaxs[i];
                    cRT.offsetMin = Vector2.zero;
                    cRT.offsetMax = Vector2.zero;
                }

                Image cardImg = card.GetComponent<Image>();
                if (cardImg != null && playerCardNormal != null)
                {
                    cardImg.sprite = (i == 0 && playerCardReady != null) ? playerCardReady : playerCardNormal;
                    cardImg.color = Color.white;
                }

                // ÖNEMLÝ: player_card_normal/ready içinde zaten isim ve kill kutusu çizili!
                // Dýþarýya taþan ikinci TabNameBanner_BG ve TabKillPlaque_BG objelerini kaldýrýyoruz!
                Transform extraNameBg = card.transform.Find("TabNameBanner_BG");
                if (extraNameBg != null) extraNameBg.gameObject.SetActive(false);

                Transform extraKillBg = card.transform.Find("TabKillPlaque_BG");
                if (extraKillBg != null) extraKillBg.gameObject.SetActive(false);

                // 1. Üst Ýsim Yazýsý (Kartýn kendi üst plakasýnýn tam içine oturur, asla yan karta taþmaz!)
                if (ui.tabPlayerNameTexts != null && i < ui.tabPlayerNameTexts.Length && ui.tabPlayerNameTexts[i] != null)
                {
                    TextMeshProUGUI nTxt = ui.tabPlayerNameTexts[i];
                    RectTransform nRT = nTxt.GetComponent<RectTransform>();
                    nRT.anchorMin = new Vector2(0.08f, 0.815f);
                    nRT.anchorMax = new Vector2(0.92f, 0.935f);
                    nRT.offsetMin = Vector2.zero;
                    nRT.offsetMax = Vector2.zero;
                    nTxt.alignment = TextAlignmentOptions.Center;
                    nTxt.enableAutoSizing = true;
                    nTxt.fontSizeMin = 9.5f;
                    nTxt.fontSizeMax = 14f;
                }

                // 2. Orta Karakter Portre Resmi (Kartýn kendi orta çerçevesinin tam içine oturur)
                Transform frameT = card.transform.Find("CharacterPortraitFrame");
                if (frameT != null)
                {
                    RectTransform fRT = frameT.GetComponent<RectTransform>();
                    if (fRT != null)
                    {
                        fRT.anchorMin = new Vector2(0.5f, 0.5f);
                        fRT.anchorMax = new Vector2(0.5f, 0.5f);
                        fRT.pivot = new Vector2(0.5f, 0.5f);
                        fRT.anchoredPosition = new Vector2(0f, 3f);
                        fRT.sizeDelta = new Vector2(132f, 132f);
                    }
                    // Kartýn kendi üzerinde çerçeve olduðu için ikinci çerçeveyi þeffaf yap, sadece içindeki karakter resmi görünsün
                    Image fImg = frameT.GetComponent<Image>();
                    if (fImg != null)
                    {
                        fImg.sprite = (i == 0 && portraitFrameReady != null) ? portraitFrameReady : portraitFrameNormal;
                        fImg.color = Color.white;
                    }

                    Transform pT = frameT.Find("PortraitImage");
                    if (pT != null)
                    {
                        RectTransform pRT = pT.GetComponent<RectTransform>();
                        pRT.anchorMin = Vector2.zero;
                        pRT.anchorMax = Vector2.one;
                        pRT.offsetMin = new Vector2(14f, 14f);
                        pRT.offsetMax = new Vector2(-14f, -14f);
                        pT.SetAsLastSibling();
                    }
                }

                // 3. Alt Kill Sayacý Yazýsý (Kartýn altýndaki kýrmýzý elmasýn saðýndaki kutuya tam oturur)
                if (ui.tabPlayerKillTexts != null && i < ui.tabPlayerKillTexts.Length && ui.tabPlayerKillTexts[i] != null)
                {
                    TextMeshProUGUI kTxt = ui.tabPlayerKillTexts[i];
                    RectTransform kRT = kTxt.GetComponent<RectTransform>();
                    kRT.anchorMin = new Vector2(0.24f, 0.065f);
                    kRT.anchorMax = new Vector2(0.88f, 0.175f);
                    kRT.offsetMin = Vector2.zero;
                    kRT.offsetMax = Vector2.zero;
                    kTxt.alignment = TextAlignmentOptions.Center;
                    kTxt.enableAutoSizing = true;
                    kTxt.fontSizeMin = 8.5f;
                    kTxt.fontSizeMax = 12.5f;
                }
            }
        }

        // SAÐ BÖLÜM: 15 SATIRLIK ÝSTATÝSTÝK TABLETÝ (5. Fotoðraftaki gibi tam yayýlýr ve sað sütuna hizalanýr!)
        Transform rightContainer = ui.tabStatsPanel.transform.Find("RightStatsContainer");
        if (rightContainer != null)
        {
            RectTransform rBoxRT = rightContainer.GetComponent<RectTransform>();
            if (rBoxRT != null)
            {
                rBoxRT.anchorMin = new Vector2(0.482f, 0.055f);
                rBoxRT.anchorMax = new Vector2(0.968f, 0.945f);
                rBoxRT.offsetMin = Vector2.zero;
                rBoxRT.offsetMax = Vector2.zero;
            }

            Image rBg = rightContainer.GetComponent<Image>();
            if (rBg != null && statsTablet15Rows != null)
            {
                rBg.sprite = statsTablet15Rows;
                rBg.color = Color.white;
            }
        }

        // ÝSTATÝSTÝKLER Baþlýðý (Tabletin üst plakasýnýn tam ortasýnda)
        if (ui.tabStatsHeaderTitleText != null)
        {
            RectTransform hRT = ui.tabStatsHeaderTitleText.GetComponent<RectTransform>();
            hRT.anchorMin = new Vector2(0.06f, 0.905f);
            hRT.anchorMax = new Vector2(0.94f, 0.975f);
            hRT.offsetMin = Vector2.zero;
            hRT.offsetMax = Vector2.zero;

            ui.tabStatsHeaderTitleText.alignment = TextAlignmentOptions.Center;
            ui.tabStatsHeaderTitleText.fontSize = 21f;
            ui.tabStatsHeaderTitleText.color = new Color(0.55f, 0.95f, 1f, 1f);

            Transform oldHeaderBg = ui.tabStatsHeaderTitleText.transform.parent.Find("TabStatsHeader_BG");
            if (oldHeaderBg != null) oldHeaderBg.gameObject.SetActive(false);
        }

        // 15 Ýstatistik Satýrý: stats_tablet içindeki 15 taþ satýra milimetrik yayýlýr!
        if (ui.tabPersonalStatsText != null)
        {
            RectTransform sRT = ui.tabPersonalStatsText.GetComponent<RectTransform>();
            sRT.anchorMin = new Vector2(0.042f, 0.022f);
            sRT.anchorMax = new Vector2(0.958f, 0.882f);
            sRT.offsetMin = Vector2.zero;
            sRT.offsetMax = Vector2.zero;

            ui.tabPersonalStatsText.enableAutoSizing = false;
            ui.tabPersonalStatsText.fontSize = 15.8f;
            // 15 satýrýn 535px yüksekliðe tam eþit daðýlmasý için satýr aralýðý:
            ui.tabPersonalStatsText.lineSpacing = 24.5f;
            ui.tabPersonalStatsText.alignment = TextAlignmentOptions.TopLeft;
            ui.tabPersonalStatsText.textWrappingMode = TextWrappingModes.NoWrap;

            // [Lv.X] yazýsýný 5. fotoðraftaki sað sütun kutularýna (<pos=82%>) hizala!
            string rawTxt = ui.tabPersonalStatsText.text;
            if (!string.IsNullOrEmpty(rawTxt) && !rawTxt.Contains("<pos=82%>"))
            {
                string alignedTxt = Regex.Replace(rawTxt, @"\s*(<color=#8FA8BE>\[Lv\.\d+\]</color>)", "<pos=82%>$1");
                ui.tabPersonalStatsText.text = alignedTxt;
                lastFormattedTabText = alignedTxt;
            }
        }
    }

    // 2. Fotoðraftaki Sað Alt Karakter Can Barýnda (HUD) Karakter Portresinin Görünmesini Saðlar!
    private void SkinBottomRightPlayerHUD(UIManager ui)
    {
        if (ui == null || ui.modernPlayerHudRoot == null) return;

        GameObject hud = ui.modernPlayerHudRoot;
        RectTransform hudRT = hud.GetComponent<RectTransform>();
        if (hudRT != null)
        {
            hudRT.sizeDelta = new Vector2(440f, 94f);
        }

        Image outerImg = hud.GetComponent<Image>();
        if (outerImg != null) outerImg.color = new Color(1f, 1f, 1f, 0f);

        Transform innerBg = hud.transform.Find("InnerDarkSlateBg");
        if (innerBg != null)
        {
            RectTransform inRT = innerBg.GetComponent<RectTransform>();
            inRT.offsetMin = Vector2.zero;
            inRT.offsetMax = Vector2.zero;

            Image inImg = innerBg.GetComponent<Image>();
            if (inImg != null && optionRowBar != null)
            {
                inImg.sprite = optionRowBar;
                inImg.color = Color.white;
            }

            // Karakter Portre Çerçevesi:
            // Üstünü kapatan HUDPortrait_StoneRim'i SÝL! Taþ çerçeveyi ARKADAKÝ PortraitFrame'e koy,
            // karakterin yüz resmini (hudPortraitImage) ise ÖNDE ve çerçevenin tam içinde göster!
            Transform portFrame = innerBg.Find("PortraitFrame");
            if (portFrame != null)
            {
                Transform oldBlockingRim = portFrame.Find("HUDPortrait_StoneRim");
                if (oldBlockingRim != null)
                {
                    if (Application.isPlaying) Destroy(oldBlockingRim.gameObject);
                    else DestroyImmediate(oldBlockingRim.gameObject);
                }

                RectTransform pfRT = portFrame.GetComponent<RectTransform>();
                pfRT.anchoredPosition = new Vector2(10f, 0f);
                pfRT.sizeDelta = new Vector2(78f, 78f);

                Image pfImg = portFrame.GetComponent<Image>();
                if (pfImg != null && portraitFrameReady != null)
                {
                    pfImg.sprite = portraitFrameReady;
                    pfImg.color = Color.white;
                }

                if (ui.hudPortraitImage != null)
                {
                    RectTransform piRT = ui.hudPortraitImage.GetComponent<RectTransform>();
                    piRT.anchorMin = Vector2.zero;
                    piRT.anchorMax = Vector2.one;
                    piRT.offsetMin = new Vector2(9f, 9f);
                    piRT.offsetMax = new Vector2(-9f, -9f);
                    ui.hudPortraitImage.color = Color.white;
                    ui.hudPortraitImage.transform.SetAsLastSibling();
                }
            }

            Transform barTrack = innerBg.Find("HealthBarTrack");
            if (barTrack != null)
            {
                RectTransform btRT = barTrack.GetComponent<RectTransform>();
                btRT.anchorMin = new Vector2(0f, 0.14f);
                btRT.anchorMax = new Vector2(1f, 0.54f);
                btRT.offsetMin = new Vector2(96f, 0f);
                btRT.offsetMax = new Vector2(-14f, 0f);

                Image btImg = barTrack.GetComponent<Image>();
                if (btImg != null && sliderTrackEmpty != null)
                {
                    btImg.sprite = sliderTrackEmpty;
                    btImg.color = Color.white;
                }
            }

            if (ui.hudArmorBadgeText != null)
            {
                RectTransform abRT = ui.hudArmorBadgeText.GetComponent<RectTransform>();
                abRT.offsetMin = new Vector2(98f, 0f);
                abRT.offsetMax = new Vector2(-14f, -2f);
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

    private void EnforceInGameLiveStates(UIManager ui)
    {
        if (ui.tabStatsPanel != null && ui.tabStatsPanel.activeSelf)
        {
            SkinTabScoreBoardPerfectly(ui);
        }

        if (ui.inGameSettingsModalPanel != null && ui.inGameSettingsModalPanel.activeSelf)
        {
            SkinSingleSettingsPanel(ui.inGameSettingsModalPanel);
        }

        if (ui.modernPlayerHudRoot != null && ui.modernPlayerHudRoot.activeSelf)
        {
            SkinBottomRightPlayerHUD(ui);
        }
    }

    // =========================================================================================
    // 3. AYARLAR PANELÝ (4. FOTOÐRAF: DAHA BÜYÜK VE FERAH 1020x760 BOYUT!)
    // =========================================================================================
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

        // Ayarlar panelini 1020 x 760 boyutuna büyüt (Hiçbir satýr ve buton sýkýþmasýn!)
        RectTransform rootRT = panelRoot.GetComponent<RectTransform>();
        if (rootRT != null) rootRT.sizeDelta = new Vector2(1020f, 760f);

        Image rootImg = panelRoot.GetComponent<Image>();
        if (rootImg != null && settingsPanelWithPlaque != null)
        {
            rootImg.sprite = settingsPanelWithPlaque;
            rootImg.color = Color.white;
            RemoveLegacyOutline(panelRoot);
        }

        Transform content = panelRoot.transform.Find("ModernSettings_Content");
        if (content == null) return;

        Transform header = content.Find("Header_Title");
        if (header != null)
        {
            RectTransform hRT = header.GetComponent<RectTransform>();
            if (hRT != null) hRT.anchoredPosition = new Vector2(0f, 336f);
            TextMeshProUGUI hTmp = header.GetComponent<TextMeshProUGUI>();
            if (hTmp != null)
            {
                hTmp.fontSize = 27f;
                hTmp.color = new Color(0.95f, 0.98f, 1f, 1f);
            }
        }

        // Satýrlarý ferahça yukarýdan aþaðýya diz
        List<Transform> settingRows = new List<Transform>();
        for (int i = 0; i < content.childCount; i++)
        {
            Transform ch = content.GetChild(i);
            if (ch != null && ch.name.StartsWith("Row_"))
                settingRows.Add(ch);
        }

        float startY = 266f;
        float rowStep = 49.5f;

        for (int i = 0; i < settingRows.Count; i++)
        {
            Transform row = settingRows[i];
            RectTransform rowRT = row.GetComponent<RectTransform>();
            if (rowRT != null)
            {
                rowRT.anchoredPosition = new Vector2(0f, startY - (i * rowStep));
                rowRT.sizeDelta = new Vector2(890f, 45f);
            }

            Image rowBg = row.GetComponent<Image>();
            if (rowBg != null && optionRowBar != null)
            {
                rowBg.sprite = optionRowBar;
                rowBg.color = Color.white;
            }

            Transform lblT = row.Find("Label");
            if (lblT != null)
            {
                RectTransform lRT = lblT.GetComponent<RectTransform>();
                lRT.anchoredPosition = new Vector2(-225f, 0f);
                lRT.sizeDelta = new Vector2(380f, 38f);
                TextMeshProUGUI lTmp = lblT.GetComponent<TextMeshProUGUI>();
                if (lTmp != null) lTmp.fontSize = 18.5f;
            }

            Transform prevB = row.Find("Btn_Prev");
            Transform nextB = row.Find("Btn_Next");
            Transform valT = row.Find("ValueText");

            if (prevB != null && nextB != null)
            {
                prevB.GetComponent<RectTransform>().anchoredPosition = new Vector2(45f, 0f);
                nextB.GetComponent<RectTransform>().anchoredPosition = new Vector2(395f, 0f);
                if (valT != null)
                {
                    RectTransform vRT = valT.GetComponent<RectTransform>();
                    vRT.anchoredPosition = new Vector2(220f, 0f);
                    vRT.sizeDelta = new Vector2(280f, 36f);
                    TextMeshProUGUI vTmp = valT.GetComponent<TextMeshProUGUI>();
                    if (vTmp != null) vTmp.fontSize = 18f;
                }
                ApplyButtonSprites(prevB.GetComponent<Button>(), btnSmallSlateNormal, btnSmallSlateHover, btnSmallSlatePressed, new Vector2(44f, 40f), 18f);
                ApplyButtonSprites(nextB.GetComponent<Button>(), btnSmallSlateNormal, btnSmallSlateHover, btnSmallSlatePressed, new Vector2(44f, 40f), 18f);
            }

            Slider slider = row.GetComponentInChildren<Slider>(true);
            if (slider != null)
            {
                RectTransform sRT = slider.GetComponent<RectTransform>();
                if (sRT != null)
                {
                    sRT.anchoredPosition = new Vector2(180f, 0f);
                    sRT.sizeDelta = new Vector2(290f, 26f);
                }

                if (valT != null)
                {
                    RectTransform vRT = valT.GetComponent<RectTransform>();
                    vRT.anchoredPosition = new Vector2(375f, 0f);
                }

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
                    slider.handleRect.sizeDelta = new Vector2(34f, 42f);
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
        {
            resetT.GetComponent<RectTransform>().anchoredPosition = new Vector2(-155f, -310f);
            ApplyButtonSprites(resetT.GetComponent<Button>(), btnMedSlateNormal, btnMedSlateHover, btnMedSlatePressed, new Vector2(275f, 56f), 16.5f);
        }

        Transform closeT = content.Find("Btn_CloseSettings");
        if (closeT != null)
        {
            closeT.GetComponent<RectTransform>().anchoredPosition = new Vector2(155f, -310f);
            ApplyButtonSprites(closeT.GetComponent<Button>(), btnMedTealNormal, btnMedTealHover, btnMedTealPressed, new Vector2(240f, 56f), 17.5f);
        }
    }

    // =========================================================================================
    // YARDIMCI METODLAR
    // =========================================================================================
    private void ApplyButtonSprites(Button btn, Sprite normalSpr, Sprite hoverSpr, Sprite pressedSpr, Vector2 size, float maxFontSize)
    {
        if (btn == null || normalSpr == null) return;

        RemoveLegacyOutline(btn.gameObject);

        RectTransform rt = btn.GetComponent<RectTransform>();
        if (rt != null && size.x > 0f && size.y > 0f)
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
        SpriteState st = new SpriteState
        {
            highlightedSprite = hoverSpr != null ? hoverSpr : normalSpr,
            pressedSprite = pressedSpr != null ? pressedSpr : normalSpr,
            selectedSprite = hoverSpr != null ? hoverSpr : normalSpr,
            disabledSprite = normalSpr
        };
        btn.spriteState = st;

        TMP_Text txt = btn.GetComponentInChildren<TMP_Text>(true);
        if (txt != null)
        {
            txt.color = new Color(0.96f, 0.98f, 1f, 1f);
            txt.fontStyle = FontStyles.Bold;
            txt.alignment = TextAlignmentOptions.Center;
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 10f;
            txt.fontSizeMax = maxFontSize;

            RectTransform txtRT = txt.GetComponent<RectTransform>();
            if (txtRT != null)
            {
                txtRT.anchorMin = Vector2.zero;
                txtRT.anchorMax = Vector2.one;
                txtRT.offsetMin = new Vector2(12f, 7f);
                txtRT.offsetMax = new Vector2(-12f, -4f);
            }
        }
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

        if (existing != null)
        {
            bannerObj = existing.gameObject;
        }
        else
        {
            bannerObj = new GameObject(bannerName);
            bannerObj.transform.SetParent(parent, false);
            bannerObj.AddComponent<RectTransform>();
            bannerObj.AddComponent<Image>();
        }

        RectTransform textRT = textComp.GetComponent<RectTransform>();
        RectTransform bannerRT = bannerObj.GetComponent<RectTransform>();
        bannerRT.anchorMin = textRT.anchorMin;
        bannerRT.anchorMax = textRT.anchorMax;
        bannerRT.pivot = textRT.pivot;
        bannerRT.anchoredPosition = textRT.anchoredPosition;
        bannerRT.sizeDelta = bannerSize;

        Image img = bannerObj.GetComponent<Image>();
        img.sprite = bannerSprite;
        img.color = Color.white;
        img.raycastTarget = false;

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
                if (Application.isPlaying) Destroy(outlines[i]);
                else DestroyImmediate(outlines[i]);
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
            n.Contains("mainmenu") || txt.Contains("ÇIKIÞ") || txt.Contains("QUIT") ||
            txt.Contains("KAPAT") || txt.Contains("ÝPTAL") || txt.Contains("ANA MENÜ"))
        {
            return "DANGER";
        }

        if (n.Contains("single") || n.Contains("multi") || n.Contains("start") || n.Contains("ready") ||
            n.Contains("confirm") || n.Contains("join") || n.Contains("resume") || n.Contains("playagain") ||
            txt.Contains("OYUNCULU") || txt.Contains("BAÞLAT") || txt.Contains("HAZIR") ||
            txt.Contains("SEÇ") || txt.Contains("ONAYLA") || txt.Contains("KATIL") || txt.Contains("DEVAM"))
        {
            return "PRIMARY";
        }

        return "NEUTRAL";
    }

#if UNITY_EDITOR
    [MenuItem("Tools/ChaosAndChance/3. YENÝ FIGMA UI KÝTÝNÝ SAHNEYE OTOMATÝK KUR VE BAÐLA", false, 12)]
    public static void EditorInstallFigmaUIKit()
    {
        ChaosChanceUIThemeInstaller installer = FindFirstObjectByType<ChaosChanceUIThemeInstaller>();
        if (installer == null)
        {
            GameObject go = new GameObject("ChaosChance_UIThemeInstaller");
            installer = go.AddComponent<ChaosChanceUIThemeInstaller>();
        }

        installer.AutoLoadSpritesFromFolder();
        installer.ApplyCompleteThemeToCurrentScene();

        EditorUtility.SetDirty(installer);
        EditorSceneManager.MarkSceneDirty(installer.gameObject.scene);
        Selection.activeGameObject = installer.gameObject;

        Debug.Log("[ChaosChanceUIThemeInstaller] Portre görünürlüðü, TAB 15 satýr hizalamasý ve geniþ Ayarlar paneli kusursuzca güncellendi!");
    }

    [ContextMenu("1. Klasördeki 48 PNG'yi Otomatik Sprite Yap ve Yükle")]
    public void AutoLoadSpritesFromFolder()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { uiAssetFolderPath });
        if (guids == null || guids.Length == 0)
        {
            guids = AssetDatabase.FindAssets("t:Texture2D");
        }

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.Replace("\\", "/").Contains("UI-UX")) continue;

            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null && (ti.textureType != TextureImporterType.Sprite || ti.textureCompression != TextureImporterCompression.Uncompressed))
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }
        }

        Dictionary<string, Sprite> loaded = new Dictionary<string, Sprite>();
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.Replace("\\", "/").Contains("UI-UX")) continue;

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
        if (GUILayout.Button("1. KLASÖRDEKÝ 48 PNG'YÝ OTOMATÝK BUL VE YÜKLE", GUILayout.Height(36)))
        {
            script.AutoLoadSpritesFromFolder();
        }

        GUI.backgroundColor = new Color(1f, 0.78f, 0.25f);
        if (GUILayout.Button("2. TÜM SAHNEYE YENÝ UI TASARIMLARINI ÞÝMDÝ UYGULA", GUILayout.Height(40)))
        {
            script.ApplyCompleteThemeToCurrentScene();
            EditorSceneManager.MarkSceneDirty(script.gameObject.scene);
        }
        GUI.backgroundColor = Color.white;
    }
}
#endif