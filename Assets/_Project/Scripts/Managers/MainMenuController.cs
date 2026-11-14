#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using static LocalizationManager;

public class MainMenuController : MonoBehaviour
{
    [Header("Sahne Ayarı")]
    public string gameSceneName = "Scene_Deniz";

    [Header("Ana Paneller (Sahnedeki Gerçek Objeler)")]
    public GameObject mainPanel;
    public GameObject lobbyPanel;
    public GameObject settingsPanel;
    public GameObject multiplayerTopBar;

    [Header("Kalıcı Ruh (Meta-Progression) Üst Barı (1. Fotoğraftaki Plaka)")]
    public GameObject soulHeaderPlaqueObj;
    public Image soulHeaderPlaqueImage;
    public TextMeshProUGUI soulHeaderValueText;

    [Header("Çok Oyunculu Alt Panelleri (Sahnedeki Gerçek Objeler)")]
    public GameObject multiplayerChoicePanel;
    public Button createRoomMenuButton;
    public Button findRoomMenuButton;
    public Button closeChoicePanelButton;

    [Header("Oda Kurulum & Lobi İçi Oda Ayarları Paneli")]
    public GameObject roomSetupModalPanel;
    public Button capacity2Button;
    public Button capacity3Button;
    public Button capacity4Button;
    public Button privacyToggleButton;
    public TextMeshProUGUI privacyToggleBtnText;
    public Button confirmRoomSetupButton;
    public Button closeRoomSetupButton;

    [Header("Oda Bul (Kod İle Katılma) Paneli")]
    public GameObject findRoomModalPanel;
    public TMP_InputField joinRoomCodeInput;
    public Button joinByCodeButton;
    public Button closeFindRoomButton;

    [Header("Lobi İçi Oda Kodu & Ayarlar Çubuğu")]
    public GameObject lobbyRoomCodeBar;
    public TextMeshProUGUI roomCodeValueText;
    public Button showHideCodeButton;
    public TextMeshProUGUI showHideCodeButtonText;
    public Button copyCodeButton;
    public TextMeshProUGUI copyCodeButtonText;
    public Button openRoomSettingsInLobbyButton;

    [Header("Ayarlar - Dil Seçici (< DİL >)")]
    public TextMeshProUGUI currentLanguageNameText;

    [Header("İsteğe Bağlı Özel Ruh İkonu (Boşsa Otomatik Ruh Alevi İkonu Üretir)")]
    public Sprite customSoulIconSprite;
    public Image soulHeaderIconImage;
    private static Sprite proceduralSoulFlameSprite;

    [Header("Karakter Veri Listesi")]
    public CharacterData[] availableCharacters;

    [Header("1. Karakter Seçim Izgarası (Küçük Kare Çerçeveler)")]
    public Button[] characterFrameButtons;

    [Header("2. 3D Karakter Ön İnceleme Paneli & Ruh Geliştirme (8. ve 9. Fotoğraf Slider)")]
    public GameObject characterInspectPanel;
    public RawImage preview3DRawImage;
    public TextMeshProUGUI selectedCharacterText;
    public Button confirmCharacterButton;
    public Button upgradeCharacterButton;
    public TextMeshProUGUI upgradeCharacterButtonText;
    public Button closeInspectTopRightButton;
    public Image masterySliderEmptyTrackImage;
    public Image masterySliderFilledSegmentsImage;
    public TextMeshProUGUI masteryTierLabelText;

    [Header("3. Oyuncu Karakter Çerçeveleri, İsimleri ve Yeşil Hazır Çerçeveleri (1-4 Kişi)")]
    public GameObject[] playerSlotContainers;
    public Image[] playerSlotPortraitImages;
    public TextMeshProUGUI[] playerSlotNameTexts;
    [Tooltip("Oyuncu hazır verdiğinde çerçevenin etrafında beliren yeşil dış çerçeve")]
    public GameObject[] playerSlotReadyBorders;
    [Tooltip("Oyuncu hazır verdiğinde çerçevenin altında beliren yeşil HAZIR yazısı")]
    public TextMeshProUGUI[] playerSlotReadyTexts;

    [Header("--- KADRAJ AYARLARI (CANLI TEST) ---")]
    public int editingCharacterIndex = 0;

    [Header("Büyük Panel (3D Vitrin) Ayarları")]
    [Range(0.1f, 1.2f)] public float liveHeightRatio = 0.52f;
    [Range(0.4f, 3.0f)] public float liveDistanceMultiplier = 1.35f;
    [Range(-25f, 25f)] public float liveCameraPitch = 4f;

    [Header("Küçük Kare Fotoğraf (2D Portre) Ayarları")]
    [Range(0.1f, 1.2f)] public float portraitHeightRatio = 0.78f;
    [Range(0.25f, 2.5f)] public float portraitDistanceMultiplier = 0.55f;
    [Range(-25f, 25f)] public float portraitCameraPitch = 6f;

    [Header("Genel Kontroller")]
    public float previewRotateSpeed = 120f;

    [Header("Çok Oyunculu Oda & Lobi UI")]
    public TextMeshProUGUI lobbyStatusText;
    public Button startGameButton;
    public Button readyButton;
    public TextMeshProUGUI readyButtonText;

    [Header("Kapasite Butonu Seçim Vurgusu (İsteğe Bağlı)")]
    public bool tintSelectedCapacityButtons = true;
    public Color selectedCapacityColor = new Color(0.55f, 0.95f, 0.65f, 1f);
    public Color normalCapacityColor = Color.white;

    [Header("Steam Test Modu")]
    public bool testSimulateFriendJoin = true;

    private int previewingCharacterIndex = -1;
    private int confirmedCharacterIndex = -1;
    private int currentPlayersInLobby = 1;
    private bool isLocalPlayerReady = false;
    private bool isRoomCodeVisible = false;
    private float copyFeedbackTimer = 0f;
    private bool isEditingRoomFromInsideLobby = false;

    private GameObject studioRoot;
    private Camera studioCamera;
    private Transform previewSpawnPoint;
    private GameObject current3DPreviewInstance;
    private RenderTexture livePreviewRT;
    private Sprite[] generatedPortraits;

    private Sprite[] defaultEmptySlotSprites;
    private Color[] defaultEmptySlotColors;

    private float currentModelMinY = 0f;
    private float currentModelHeight = 2f;

    private int lastEditingIndex = -1;
    private float lastLiveH, lastLiveD, lastLiveP;
    private float lastPortH, lastPortD, lastPortP;

    public Image upgradeButtonSoulIconImage;
    public TextMeshProUGUI upgradeButtonCostValueText;

    private void Awake()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (GameSessionManager.Instance == null)
        {
            GameObject sessionObj = new GameObject("GameSessionManager");
            sessionObj.AddComponent<GameSessionManager>();
        }

        Setup3DPreviewStudio();

        EnsureFourPlayerSlotFramesExist(false);
        EnsureMultiplayerSubPanelsExist(false);
        EnsureSoulHeaderPlaqueExists();

        CacheDefaultSlotVisuals();
        BindAllUIButtonListeners();
        AutoBindSceneButtons();
    }

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += RefreshAllDynamicTexts;
        MetaProgressionManager.OnSoulsChanged += RefreshSoulHeaderUI;
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= RefreshAllDynamicTexts;
        MetaProgressionManager.OnSoulsChanged -= RefreshSoulHeaderUI;
    }

    private void OnDestroy()
    {
        if (livePreviewRT != null)
        {
            livePreviewRT.Release();
            Destroy(livePreviewRT);
        }
        if (studioRoot != null)
        {
            Destroy(studioRoot);
        }
    }

    private void Start()
    {
        lastEditingIndex = -1;

        GenerateStatic3DPortraitsAndSetupGrid();
        ClearPlayerSlotPortraits();

        if (characterInspectPanel != null)
            characterInspectPanel.SetActive(false);

        if (lobbyStatusText != null)
        {
            lobbyStatusText.text = "";
            lobbyStatusText.gameObject.SetActive(false);
        }

        ShowMainMenu();
        AutoBindSceneButtons();
        RefreshAllDynamicTexts();
        RefreshSoulHeaderUI();
        UIJuiceAnimator.AttachHoverJuiceToAllButtons(gameObject.scene);
    }

    private void Update()
    {
        if (copyFeedbackTimer > 0f)
        {
            copyFeedbackTimer -= Time.unscaledDeltaTime;
            if (copyFeedbackTimer <= 0f)
            {
                UpdateRoomCodeUI();
            }
        }

        if (availableCharacters == null || availableCharacters.Length == 0) return;

        editingCharacterIndex = Mathf.Clamp(editingCharacterIndex, 0, availableCharacters.Length - 1);
        CharacterData activeData = availableCharacters[editingCharacterIndex];

        if (lastEditingIndex != editingCharacterIndex)
        {
            liveHeightRatio = activeData.customLiveHeightRatio;
            liveDistanceMultiplier = activeData.customLiveDistanceMult;
            liveCameraPitch = activeData.customLivePitch;

            portraitHeightRatio = activeData.customPortraitHeightRatio;
            portraitDistanceMultiplier = activeData.customPortraitDistanceMult;
            portraitCameraPitch = activeData.customPortraitPitch;

            lastLiveH = liveHeightRatio; lastLiveD = liveDistanceMultiplier; lastLiveP = liveCameraPitch;
            lastPortH = portraitHeightRatio; lastPortD = portraitDistanceMultiplier; lastPortP = portraitCameraPitch;

            lastEditingIndex = editingCharacterIndex;
        }

        bool liveChanged = false;
        if (Mathf.Abs(lastLiveH - liveHeightRatio) > 0.001f ||
            Mathf.Abs(lastLiveD - liveDistanceMultiplier) > 0.001f ||
            Mathf.Abs(lastLiveP - liveCameraPitch) > 0.001f)
        {
            activeData.customLiveHeightRatio = liveHeightRatio;
            activeData.customLiveDistanceMult = liveDistanceMultiplier;
            activeData.customLivePitch = liveCameraPitch;

            lastLiveH = liveHeightRatio; lastLiveD = liveDistanceMultiplier; lastLiveP = liveCameraPitch;
            liveChanged = true;
        }

        bool portChanged = false;
        if (Mathf.Abs(lastPortH - portraitHeightRatio) > 0.001f ||
            Mathf.Abs(lastPortD - portraitDistanceMultiplier) > 0.001f ||
            Mathf.Abs(lastPortP - portraitCameraPitch) > 0.001f)
        {
            activeData.customPortraitHeightRatio = portraitHeightRatio;
            activeData.customPortraitDistanceMult = portraitDistanceMultiplier;
            activeData.customPortraitPitch = portraitCameraPitch;

            lastPortH = portraitHeightRatio; lastPortD = portraitDistanceMultiplier; lastPortP = portraitCameraPitch;
            portChanged = true;
        }

        if (portChanged)
        {
            GenerateStatic3DPortraitsAndSetupGrid();
            RefreshPlayerSlotFramesAndPortraits();
        }

        if (characterInspectPanel != null && characterInspectPanel.activeSelf && current3DPreviewInstance != null)
        {
            if (liveChanged && previewingCharacterIndex == editingCharacterIndex)
            {
                ApplyLiveCameraTransform(activeData);
            }

            if (Input.GetMouseButton(0))
            {
                float rotX = Input.GetAxis("Mouse X") * previewRotateSpeed * Time.deltaTime;
                current3DPreviewInstance.transform.Rotate(Vector3.up, -rotX, Space.World);
            }
        }
    }

    // =========================================================================================
    // 1. FOTOĞRAFTAKİ KALICI RUH PLAKASI (ANA MENÜ VE LOBİDE ÜSTTE GÖRÜNÜR)
    // =========================================================================================
    public void EnsureSoulHeaderPlaqueExists()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        if (soulHeaderPlaqueObj == null)
        {
            Transform existing = canvas.transform.Find("SoulCurrency_HeaderPlaque");
            if (existing != null) soulHeaderPlaqueObj = existing.gameObject;
        }

        // SADECE sahnede hiç yoksa oluştur ve konumlandır; varsa elinle koyduğun yere DOKUNMA!
        if (soulHeaderPlaqueObj == null)
        {
            soulHeaderPlaqueObj = new GameObject("SoulCurrency_HeaderPlaque", typeof(RectTransform), typeof(Image));
            soulHeaderPlaqueObj.transform.SetParent(canvas.transform, false);
            RectTransform rt = soulHeaderPlaqueObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-32f, -22f);
            rt.sizeDelta = new Vector2(280f, 64f);

            soulHeaderPlaqueImage = soulHeaderPlaqueObj.GetComponent<Image>();
            soulHeaderPlaqueImage.color = Color.white;
            soulHeaderPlaqueImage.preserveAspect = true;
            soulHeaderPlaqueImage.raycastTarget = false;
        }
        else if (soulHeaderPlaqueImage == null)
        {
            soulHeaderPlaqueImage = soulHeaderPlaqueObj.GetComponent<Image>();
        }

        // 1. RUH İKONU: Sahnede zaten varsa RectTransform (Konum/Boyut) ayarlarına ASLA dokunma!
        Transform iconT = soulHeaderPlaqueObj.transform.Find("SoulFlame_Icon");
        if (iconT == null)
        {
            GameObject iconObj = new GameObject("SoulFlame_Icon", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(soulHeaderPlaqueObj.transform, false);
            iconT = iconObj.transform;
            RectTransform icRT = iconT.GetComponent<RectTransform>();
            icRT.anchorMin = new Vector2(0.36f, 0.18f);
            icRT.anchorMax = new Vector2(0.50f, 0.82f);
            icRT.offsetMin = Vector2.zero;
            icRT.offsetMax = Vector2.zero;
        }

        soulHeaderIconImage = iconT.GetComponent<Image>();
        if (soulHeaderIconImage != null)
        {
            if (soulHeaderIconImage.sprite == null)
                soulHeaderIconImage.sprite = customSoulIconSprite != null ? customSoulIconSprite : GetOrCreateProceduralSoulFlameSprite();
            soulHeaderIconImage.preserveAspect = true;
            soulHeaderIconImage.raycastTarget = false;
        }

        // 2. RUH SAYISI YAZISI: Sahnede zaten varsa RectTransform (Konum/Boyut) ayarlarına ASLA dokunma!
        Transform txtT = soulHeaderPlaqueObj.transform.Find("SoulValueText");
        if (txtT == null)
        {
            GameObject txtObj = new GameObject("SoulValueText", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtObj.transform.SetParent(soulHeaderPlaqueObj.transform, false);
            txtT = txtObj.transform;
            RectTransform txtRT = txtT.GetComponent<RectTransform>();
            txtRT.anchorMin = new Vector2(0.51f, 0.18f);
            txtRT.anchorMax = new Vector2(0.82f, 0.82f);
            txtRT.offsetMin = Vector2.zero;
            txtRT.offsetMax = Vector2.zero;
        }

        soulHeaderValueText = txtT.GetComponent<TextMeshProUGUI>();
        if (soulHeaderValueText != null)
        {
            LocalizationManager.EnsureFontSupportForText(soulHeaderValueText);
            soulHeaderValueText.raycastTarget = false;
        }

        ChaosChanceUIThemeInstaller installer = FindFirstObjectByType<ChaosChanceUIThemeInstaller>();
        if (installer != null && installer.headerPlaqueGems != null && soulHeaderPlaqueImage != null && soulHeaderPlaqueImage.sprite == null)
        {
            soulHeaderPlaqueImage.sprite = installer.headerPlaqueGems;
        }

        RefreshSoulHeaderUI();
    }

    public void RefreshSoulHeaderUI()
    {
        if (soulHeaderPlaqueObj == null) EnsureSoulHeaderPlaqueExists();
        if (soulHeaderIconImage != null)
        {
            soulHeaderIconImage.sprite = customSoulIconSprite != null ? customSoulIconSprite : GetOrCreateProceduralSoulFlameSprite();
        }
        if (soulHeaderValueText != null)
        {
            LocalizationManager.EnsureFontSupportForText(soulHeaderValueText);
            // "RUH:" yazısı kaldırıldı, sadece ikonun yanında net rakam yazar!
            soulHeaderValueText.text = MetaProgressionManager.TotalSouls.ToString();
        }
    }

    [ContextMenu("Test İçin +250 Kalıcı Ruh Ekle")]
    public void DebugAdd250Souls()
    {
        MetaProgressionManager.AddPermanentSouls(250);
        RefreshSoulHeaderUI();
        if (previewingCharacterIndex >= 0 && availableCharacters != null && previewingCharacterIndex < availableCharacters.Length)
        {
            UpdateInspectPanelTexts(availableCharacters[previewingCharacterIndex]);
        }
    }

    private static Sprite GetOrCreateProceduralSoulFlameSprite()
    {
        if (proceduralSoulFlameSprite != null) return proceduralSoulFlameSprite;

        int res = 128;
        Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        Color clear = new Color(0f, 0f, 0f, 0f);
        Color blackStroke = new Color(0.04f, 0.05f, 0.08f, 1f);
        Color deepTeal = new Color(0.08f, 0.52f, 0.68f, 1f);
        Color brightTeal = new Color(0.28f, 0.90f, 1.00f, 1f);
        Color whiteCore = new Color(0.92f, 1.00f, 1.00f, 1f);

        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float nx = (x - 63.5f) / 52f;
                float ny = (y - 58.0f) / 52f;

                // Keskin fasetli elmas-alev hibrit geometrisi
                float sway = Mathf.Sin(ny * 2.6f) * 0.08f * Mathf.Clamp01((ny + 0.4f) / 1.4f);
                float ax = Mathf.Abs(nx - sway);

                float maxRadiusAtY;
                if (ny < -0.15f)
                    maxRadiusAtY = Mathf.Lerp(0.0f, 0.58f, Mathf.Clamp01((ny + 0.85f) / 0.70f));
                else
                    maxRadiusAtY = Mathf.Lerp(0.58f, 0.0f, Mathf.Pow(Mathf.Clamp01((ny + 0.15f) / 1.15f), 0.82f));

                // Yan omuz çıkıntıları (Fasetli kristal görünümü)
                float wing = Mathf.Max(0f, 0.22f - Mathf.Abs(ny + 0.05f) * 0.55f);
                float totalWidth = maxRadiusAtY + wing * 0.35f;

                bool inOuterStroke = ny >= -0.92f && ny <= 1.08f && ax <= (totalWidth + 0.10f);
                bool inBody = ny >= -0.82f && ny <= 0.98f && ax <= totalWidth;
                bool inInnerDiamond = Mathf.Abs(nx - sway * 0.5f) * 1.65f + Mathf.Abs(ny + 0.08f) * 1.15f <= 0.42f;

                if (inInnerDiamond)
                {
                    tex.SetPixel(x, y, whiteCore);
                }
                else if (inBody)
                {
                    float facet = (nx - sway > 0f) ? 1.0f : 0.78f;
                    float grad = Mathf.Clamp01(1f - (ax / Mathf.Max(0.01f, totalWidth))) * facet;
                    Color c = Color.Lerp(deepTeal, brightTeal, grad);
                    if (Mathf.Abs(ax - totalWidth * 0.55f) < 0.025f) c = Color.Lerp(c, whiteCore, 0.45f);
                    tex.SetPixel(x, y, c);
                }
                else if (inOuterStroke)
                {
                    tex.SetPixel(x, y, blackStroke);
                }
                else
                {
                    tex.SetPixel(x, y, clear);
                }
            }
        }

        tex.Apply();
        proceduralSoulFlameSprite = Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f));
        return proceduralSoulFlameSprite;
    }

    [ContextMenu("Test İçin +250 Geçici Ruh Ekle (Play'den Çıkınca Sıfırlanır)")]
    public void DebugAdd250TemporarySouls()
    {
        MetaProgressionManager.AddTemporaryDebugSoulsForPlaySession(250);
        RefreshSoulHeaderUI();
        if (previewingCharacterIndex >= 0 && availableCharacters != null && previewingCharacterIndex < availableCharacters.Length)
        {
            UpdateInspectPanelTexts(availableCharacters[previewingCharacterIndex]);
        }
    }

    [ContextMenu("Tüm Kalıcı Ruhları ve Karakter Seviyelerini Sıfırla (0 Yap)")]
    public void DebugResetAllSoulsAndLevels()
    {
        MetaProgressionManager.ResetAllSavedProgressPermanently();
        RefreshSoulHeaderUI();
        if (previewingCharacterIndex >= 0 && availableCharacters != null && previewingCharacterIndex < availableCharacters.Length)
        {
            UpdateInspectPanelTexts(availableCharacters[previewingCharacterIndex]);
        }
        Debug.Log("[MetaProgression] Tüm kalıcı ruhlar ve karakter seviyeleri 0'a sıfırlandı!");
    }

    private void CacheDefaultSlotVisuals()
    {
        if (playerSlotPortraitImages == null) return;
        int len = playerSlotPortraitImages.Length;
        defaultEmptySlotSprites = new Sprite[len];
        defaultEmptySlotColors = new Color[len];

        for (int i = 0; i < len; i++)
        {
            if (playerSlotPortraitImages[i] != null)
            {
                defaultEmptySlotSprites[i] = playerSlotPortraitImages[i].sprite;
                defaultEmptySlotColors[i] = playerSlotPortraitImages[i].color;
            }
        }
    }

    private void BindAllUIButtonListeners()
    {
        BindButton(createRoomMenuButton, OnClickOpenCreateRoomModal);
        BindButton(findRoomMenuButton, OnClickOpenFindRoomModal);
        BindButton(closeChoicePanelButton, OnClickCloseMultiplayerChoicePanel);

        BindButton(capacity2Button, () => SetRoomCapacity(2));
        BindButton(capacity3Button, () => SetRoomCapacity(3));
        BindButton(capacity4Button, () => SetRoomCapacity(4));
        BindButton(privacyToggleButton, ToggleRoomPrivacy);
        BindButton(confirmRoomSetupButton, OnClickConfirmRoomSetup);
        BindButton(closeRoomSetupButton, OnClickCloseRoomSetupModal);

        BindButton(joinByCodeButton, OnClickJoinRoomByCode);
        BindButton(closeFindRoomButton, OnClickCloseFindRoomModal);

        BindButton(showHideCodeButton, OnClickToggleRoomCodeVisibility);
        BindButton(copyCodeButton, OnClickCopyRoomCode);
        BindButton(openRoomSettingsInLobbyButton, OnClickOpenRoomSettingsFromLobby);

        BindButton(upgradeCharacterButton, OnClickUpgradeInspectedCharacter);
        BindButton(closeInspectTopRightButton, OnClickCloseInspectPanel);
    }

    private void BindButton(Button btn, UnityEngine.Events.UnityAction action)
    {
        if (btn == null || action == null) return;
        btn.onClick.RemoveListener(action);
        btn.onClick.AddListener(action);
    }

    [ContextMenu("SAHNEYE GERÇEK UI PANELLERİNİ VE ÇERÇEVELERİ KALICI OLUŞTUR / BAĞLA")]
    public void BuildOrLinkPersistentSceneUI()
    {
        if (settingsPanel != null) GameSettingsManager.BuildOrUpdateSettingsPanelUI(settingsPanel, true, ShowMainMenu);
        EnsureFourPlayerSlotFramesExist(true);
        HideLegacyClutteredLobbyButtons();
        EnsureMultiplayerSubPanelsExist(true);
        EnsureSoulHeaderPlaqueExists();
        AutoBindSceneButtons();
        RefreshAllDynamicTexts();
        ModernizeCharacterInspectPanelLayout();

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            EditorUtility.SetDirty(this);
            EditorSceneManager.MarkSceneDirty(gameObject.scene);
            Debug.Log("[MainMenuController] Tüm gerçek UI Panelleri, Kalıcı Ruh Plakası, 14 Kademeli Slider ve Geliştir Butonu Hiyerarşiye kalıcı olarak eklendi!");
        }
#endif
    }

    private void EnsureFourPlayerSlotFramesExist(bool isEditorSetup)
    {
        if (playerSlotPortraitImages == null || playerSlotPortraitImages.Length == 0 || playerSlotPortraitImages[0] == null)
            return;

        bool allFourExist = playerSlotPortraitImages.Length == 4 &&
                            playerSlotPortraitImages[0] != null &&
                            playerSlotPortraitImages[1] != null &&
                            playerSlotPortraitImages[2] != null &&
                            playerSlotPortraitImages[3] != null;

        if (!allFourExist)
        {
            Image templateImg = playerSlotPortraitImages[0];
            RectTransform templateRT = templateImg.GetComponent<RectTransform>();
            Transform parentTransform = templateImg.transform.parent;

            Image[] newPortraitArray = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                if (i < playerSlotPortraitImages.Length && playerSlotPortraitImages[i] != null)
                {
                    newPortraitArray[i] = playerSlotPortraitImages[i];
                }
                else
                {
                    Transform existingInScene = parentTransform.Find($"PlayerSlotFrame_{i + 1}");
                    if (existingInScene != null && existingInScene.GetComponent<Image>() != null)
                    {
                        newPortraitArray[i] = existingInScene.GetComponent<Image>();
                    }
                    else
                    {
                        GameObject clonedSlot = Instantiate(templateImg.gameObject, parentTransform);
                        clonedSlot.name = $"PlayerSlotFrame_{i + 1}";
                        RectTransform rt = clonedSlot.GetComponent<RectTransform>();
                        float spacing = (templateRT.sizeDelta.x > 10f ? templateRT.sizeDelta.x : 88f) + 18f;
                        rt.anchoredPosition = templateRT.anchoredPosition + new Vector2(i * spacing, 0f);
                        newPortraitArray[i] = clonedSlot.GetComponent<Image>();
                    }
                }
            }
            newPortraitArray[0].gameObject.name = "PlayerSlotFrame_1";
            playerSlotPortraitImages = newPortraitArray;
        }

        if (playerSlotContainers == null || playerSlotContainers.Length != 4)
            playerSlotContainers = new GameObject[4];
        if (playerSlotNameTexts == null || playerSlotNameTexts.Length != 4)
            playerSlotNameTexts = new TextMeshProUGUI[4];
        if (playerSlotReadyBorders == null || playerSlotReadyBorders.Length != 4)
            playerSlotReadyBorders = new GameObject[4];
        if (playerSlotReadyTexts == null || playerSlotReadyTexts.Length != 4)
            playerSlotReadyTexts = new TextMeshProUGUI[4];

        for (int i = 0; i < 4; i++)
        {
            Image slotImg = playerSlotPortraitImages[i];
            if (slotImg == null) continue;

            if (playerSlotContainers[i] == null)
                playerSlotContainers[i] = slotImg.gameObject;

            if (playerSlotNameTexts[i] == null)
            {
                Transform existingLabel = slotImg.transform.Find("SlotPlayerNameText");
                if (existingLabel != null)
                {
                    playerSlotNameTexts[i] = existingLabel.GetComponent<TextMeshProUGUI>();
                }
                else
                {
                    GameObject lblObj = new GameObject("SlotPlayerNameText");
                    lblObj.transform.SetParent(slotImg.transform, false);
                    RectTransform lblRT = lblObj.AddComponent<RectTransform>();
                    lblRT.anchorMin = new Vector2(0.5f, 1f);
                    lblRT.anchorMax = new Vector2(0.5f, 1f);
                    lblRT.pivot = new Vector2(0.5f, 0f);
                    lblRT.anchoredPosition = new Vector2(0f, 6f);
                    lblRT.sizeDelta = new Vector2(140f, 26f);

                    TextMeshProUGUI nameTxt = lblObj.AddComponent<TextMeshProUGUI>();
                    nameTxt.fontSize = 15f;
                    nameTxt.alignment = TextAlignmentOptions.Center;
                    nameTxt.color = new Color(0.15f, 0.15f, 0.15f, 1f);
                    nameTxt.fontStyle = FontStyles.Bold;
                    nameTxt.text = $"Player {i + 1}";
                    playerSlotNameTexts[i] = nameTxt;
                }
            }

            if (playerSlotReadyBorders[i] == null)
            {
                Transform existingBorder = slotImg.transform.Find("SlotReadyGreenBorder");
                if (existingBorder != null)
                {
                    playerSlotReadyBorders[i] = existingBorder.gameObject;
                }
                else
                {
                    GameObject borderObj = new GameObject("SlotReadyGreenBorder");
                    borderObj.transform.SetParent(slotImg.transform, false);
                    RectTransform bRT = borderObj.AddComponent<RectTransform>();
                    bRT.anchorMin = Vector2.zero;
                    bRT.anchorMax = Vector2.one;
                    bRT.offsetMin = new Vector2(-5f, -5f);
                    bRT.offsetMax = new Vector2(5f, 5f);

                    CreateBorderEdge(borderObj.transform, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -4f), Vector2.zero);
                    CreateBorderEdge(borderObj.transform, "Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 4f));
                    CreateBorderEdge(borderObj.transform, "Left", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(4f, 0f));
                    CreateBorderEdge(borderObj.transform, "Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-4f, 0f), Vector2.zero);

                    borderObj.SetActive(false);
                    playerSlotReadyBorders[i] = borderObj;
                }
            }

            if (playerSlotReadyTexts[i] == null)
            {
                Transform existingReadyTxt = slotImg.transform.Find("SlotReadyStatusText");
                if (existingReadyTxt != null)
                {
                    playerSlotReadyTexts[i] = existingReadyTxt.GetComponent<TextMeshProUGUI>();
                }
                else
                {
                    GameObject rdyObj = new GameObject("SlotReadyStatusText");
                    rdyObj.transform.SetParent(slotImg.transform, false);
                    RectTransform rdyRT = rdyObj.AddComponent<RectTransform>();
                    rdyRT.anchorMin = new Vector2(0.5f, 0f);
                    rdyRT.anchorMax = new Vector2(0.5f, 0f);
                    rdyRT.pivot = new Vector2(0.5f, 1f);
                    rdyRT.anchoredPosition = new Vector2(0f, -7f);
                    rdyRT.sizeDelta = new Vector2(140f, 24f);

                    TextMeshProUGUI rdyTxt = rdyObj.AddComponent<TextMeshProUGUI>();
                    rdyTxt.fontSize = 14.5f;
                    rdyTxt.alignment = TextAlignmentOptions.Center;
                    rdyTxt.color = new Color(0.12f, 0.72f, 0.25f, 1f);
                    rdyTxt.fontStyle = FontStyles.Bold;
                    rdyTxt.text = LocalizationManager.Get("LBL_SLOT_READY");
                    rdyObj.SetActive(false);
                    playerSlotReadyTexts[i] = rdyTxt;
                }
            }
        }
    }

    private void CreateBorderEdge(Transform parent, string edgeName, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject edge = new GameObject(edgeName);
        edge.transform.SetParent(parent, false);
        RectTransform rt = edge.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
        Image img = edge.AddComponent<Image>();
        img.color = new Color(0.18f, 0.92f, 0.35f, 1f);
        img.raycastTarget = false;
    }

    private void HideLegacyClutteredLobbyButtons()
    {
        if (lobbyPanel == null) return;

        Button[] lobbyButtons = lobbyPanel.GetComponentsInChildren<Button>(true);
        foreach (Button btn in lobbyButtons)
        {
            if (btn == null) continue;
            if (roomSetupModalPanel != null && btn.transform.IsChildOf(roomSetupModalPanel.transform)) continue;
            if (lobbyRoomCodeBar != null && btn.transform.IsChildOf(lobbyRoomCodeBar.transform)) continue;

            TMP_Text txt = btn.GetComponentInChildren<TMP_Text>(true);
            if (txt == null) continue;

            string clean = txt.text.Trim().ToUpperInvariant();
            if (clean == "2" || clean == "3" || clean == "4" ||
                clean == "2 KİŞİ" || clean == "3 KİŞİ" || clean == "4 KİŞİ" ||
                clean == "GİZLİLİK" || clean == "PRIVACY" || clean == "GİZLİLİK DEĞİŞTİR")
            {
                btn.gameObject.SetActive(false);
            }
        }
    }

    private void AttachLocalizedKey(Component comp, string key)
    {
        if (comp == null || string.IsNullOrEmpty(key)) return;
        TMP_Text tmp = comp is TMP_Text t ? t : comp.GetComponentInChildren<TMP_Text>(true);
        if (tmp == null) return;
        LocalizedText loc = tmp.GetComponent<LocalizedText>();
        if (loc == null) loc = tmp.gameObject.AddComponent<LocalizedText>();
        loc.SetKey(key);
    }

    private void EnsureMultiplayerSubPanelsExist(bool isEditorSetup)
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        if (multiplayerChoicePanel == null)
        {
            Transform existing = canvas.transform.Find("MultiplayerChoice_Panel");
            if (existing != null) multiplayerChoicePanel = existing.gameObject;
        }
        if (multiplayerChoicePanel == null)
        {
            multiplayerChoicePanel = CreateModalWindow(canvas.transform, "MultiplayerChoice_Panel", new Vector2(420f, 310f), "ÇOK OYUNCULU");
            createRoomMenuButton = CreateStyledButton(multiplayerChoicePanel.transform, "Btn_CreateRoom", "ODA KUR", new Vector2(0f, 30f), new Vector2(240f, 44f));
            findRoomMenuButton = CreateStyledButton(multiplayerChoicePanel.transform, "Btn_FindRoom", "ODA BUL", new Vector2(0f, -28f), new Vector2(240f, 44f));
            closeChoicePanelButton = CreateStyledButton(multiplayerChoicePanel.transform, "Btn_CloseChoice", "KAPAT", new Vector2(0f, -95f), new Vector2(180f, 38f));
            multiplayerChoicePanel.SetActive(false);
        }
        else
        {
            if (createRoomMenuButton == null) createRoomMenuButton = FindButtonInChild(multiplayerChoicePanel.transform, "Btn_CreateRoom");
            if (findRoomMenuButton == null) findRoomMenuButton = FindButtonInChild(multiplayerChoicePanel.transform, "Btn_FindRoom");
            if (closeChoicePanelButton == null) closeChoicePanelButton = FindButtonInChild(multiplayerChoicePanel.transform, "Btn_CloseChoice");
        }

        Transform choiceTitle = multiplayerChoicePanel.transform.Find("ModalTitle_Text");
        if (choiceTitle != null) AttachLocalizedKey(choiceTitle, "BTN_MULTIPLAYER");
        AttachLocalizedKey(createRoomMenuButton, "MP_CREATE_ROOM");
        AttachLocalizedKey(findRoomMenuButton, "MP_FIND_ROOM");
        AttachLocalizedKey(closeChoicePanelButton, "BTN_CLOSE_PREVIEW");

        if (roomSetupModalPanel == null)
        {
            Transform existing = canvas.transform.Find("RoomSetup_ModalPanel");
            if (existing != null) roomSetupModalPanel = existing.gameObject;
        }
        if (roomSetupModalPanel == null)
        {
            roomSetupModalPanel = CreateModalWindow(canvas.transform, "RoomSetup_ModalPanel", new Vector2(480f, 360f), "ODA AYARLARI");

            CreateLabel(roomSetupModalPanel.transform, "Lbl_CapacityTitle", "Kişi Sayısı:", new Vector2(0f, 72f), 17f);
            capacity2Button = CreateStyledButton(roomSetupModalPanel.transform, "Btn_Cap2", "2 Kişi", new Vector2(-115f, 32f), new Vector2(100f, 40f));
            capacity3Button = CreateStyledButton(roomSetupModalPanel.transform, "Btn_Cap3", "3 Kişi", new Vector2(0f, 32f), new Vector2(100f, 40f));
            capacity4Button = CreateStyledButton(roomSetupModalPanel.transform, "Btn_Cap4", "4 Kişi", new Vector2(115f, 32f), new Vector2(100f, 40f));

            CreateLabel(roomSetupModalPanel.transform, "Lbl_PrivacyTitle", "Gizlilik:", new Vector2(0f, -22f), 17f);
            privacyToggleButton = CreateStyledButton(roomSetupModalPanel.transform, "Btn_TogglePrivacy", "HERKESE AÇIK", new Vector2(0f, -62f), new Vector2(260f, 42f));
            privacyToggleBtnText = privacyToggleButton.GetComponentInChildren<TextMeshProUGUI>(true);

            confirmRoomSetupButton = CreateStyledButton(roomSetupModalPanel.transform, "Btn_ConfirmRoomSetup", "ONAYLA", new Vector2(-85f, -132f), new Vector2(190f, 42f));
            closeRoomSetupButton = CreateStyledButton(roomSetupModalPanel.transform, "Btn_CloseRoomSetup", "KAPAT", new Vector2(110f, -132f), new Vector2(140f, 42f));

            roomSetupModalPanel.SetActive(false);
        }
        else
        {
            if (capacity2Button == null) capacity2Button = FindButtonInChild(roomSetupModalPanel.transform, "Btn_Cap2");
            if (capacity3Button == null) capacity3Button = FindButtonInChild(roomSetupModalPanel.transform, "Btn_Cap3");
            if (capacity4Button == null) capacity4Button = FindButtonInChild(roomSetupModalPanel.transform, "Btn_Cap4");
            if (privacyToggleButton == null) privacyToggleButton = FindButtonInChild(roomSetupModalPanel.transform, "Btn_TogglePrivacy");
            if (privacyToggleBtnText == null && privacyToggleButton != null)
                privacyToggleBtnText = privacyToggleButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (confirmRoomSetupButton == null) confirmRoomSetupButton = FindButtonInChild(roomSetupModalPanel.transform, "Btn_ConfirmRoomSetup");
            if (closeRoomSetupButton == null) closeRoomSetupButton = FindButtonInChild(roomSetupModalPanel.transform, "Btn_CloseRoomSetup");
        }

        Transform setupTitle = roomSetupModalPanel.transform.Find("ModalTitle_Text");
        if (setupTitle != null) AttachLocalizedKey(setupTitle, "MP_ROOM_SETTINGS");
        Transform capLbl = roomSetupModalPanel.transform.Find("Lbl_CapacityTitle");
        if (capLbl != null) AttachLocalizedKey(capLbl, "MP_CAPACITY_LABEL");
        Transform privLbl = roomSetupModalPanel.transform.Find("Lbl_PrivacyTitle");
        if (privLbl != null) AttachLocalizedKey(privLbl, "MP_PRIVACY_LABEL");
        AttachLocalizedKey(capacity2Button, "BTN_2PLAYERS");
        AttachLocalizedKey(capacity3Button, "BTN_3PLAYERS");
        AttachLocalizedKey(capacity4Button, "BTN_4PLAYERS");
        AttachLocalizedKey(confirmRoomSetupButton, "MP_CONFIRM_CONTINUE");
        AttachLocalizedKey(closeRoomSetupButton, "BTN_CLOSE_PREVIEW");

        if (findRoomModalPanel == null)
        {
            Transform existing = canvas.transform.Find("FindRoom_ModalPanel");
            if (existing != null) findRoomModalPanel = existing.gameObject;
        }
        if (findRoomModalPanel == null)
        {
            findRoomModalPanel = CreateModalWindow(canvas.transform, "FindRoom_ModalPanel", new Vector2(450f, 300f), "ODA BUL");
            CreateLabel(findRoomModalPanel.transform, "Lbl_EnterCodeTitle", "6 Haneli Oda Kodu:", new Vector2(0f, 45f), 16f);

            GameObject inputObj = new GameObject("RoomCode_InputField");
            inputObj.transform.SetParent(findRoomModalPanel.transform, false);
            RectTransform inRT = inputObj.AddComponent<RectTransform>();
            inRT.anchoredPosition = new Vector2(0f, -2f);
            inRT.sizeDelta = new Vector2(240f, 42f);
            Image inBg = inputObj.AddComponent<Image>();
            inBg.color = new Color(0.95f, 0.95f, 0.95f, 1f);

            GameObject textArea = new GameObject("Text");
            textArea.transform.SetParent(inputObj.transform, false);
            RectTransform taRT = textArea.AddComponent<RectTransform>();
            taRT.anchorMin = Vector2.zero; taRT.anchorMax = Vector2.one;
            taRT.offsetMin = new Vector2(10f, 4f); taRT.offsetMax = new Vector2(-10f, -4f);
            TextMeshProUGUI inTxt = textArea.AddComponent<TextMeshProUGUI>();
            inTxt.fontSize = 20f;
            inTxt.color = Color.black;
            inTxt.alignment = TextAlignmentOptions.Center;

            joinRoomCodeInput = inputObj.AddComponent<TMP_InputField>();
            joinRoomCodeInput.textViewport = taRT;
            joinRoomCodeInput.textComponent = inTxt;
            joinRoomCodeInput.characterLimit = 6;

            joinByCodeButton = CreateStyledButton(findRoomModalPanel.transform, "Btn_JoinByCode", "ODAYA KATIL", new Vector2(-80f, -80f), new Vector2(165f, 42f));
            closeFindRoomButton = CreateStyledButton(findRoomModalPanel.transform, "Btn_CloseFindRoom", "GERİ DÖN", new Vector2(95f, -80f), new Vector2(145f, 42f));
            findRoomModalPanel.SetActive(false);
        }
        else
        {
            if (joinRoomCodeInput == null) joinRoomCodeInput = findRoomModalPanel.GetComponentInChildren<TMP_InputField>(true);
            if (joinByCodeButton == null) joinByCodeButton = FindButtonInChild(findRoomModalPanel.transform, "Btn_JoinByCode");
            if (closeFindRoomButton == null) closeFindRoomButton = FindButtonInChild(findRoomModalPanel.transform, "Btn_CloseFindRoom");
        }

        Transform findTitle = findRoomModalPanel.transform.Find("ModalTitle_Text");
        if (findTitle != null) AttachLocalizedKey(findTitle, "MP_FIND_ROOM");
        Transform enterCodeLbl = findRoomModalPanel.transform.Find("Lbl_EnterCodeTitle");
        if (enterCodeLbl != null) AttachLocalizedKey(enterCodeLbl, "MP_ENTER_CODE_LABEL");
        AttachLocalizedKey(joinByCodeButton, "MP_JOIN_ROOM");
        AttachLocalizedKey(closeFindRoomButton, "BTN_BACK");

        if (lobbyPanel != null)
        {
            if (lobbyRoomCodeBar == null)
            {
                Transform existing = lobbyPanel.transform.Find("Lobby_RoomCodeAndSettingsBar");
                if (existing != null) lobbyRoomCodeBar = existing.gameObject;
            }
            if (lobbyRoomCodeBar == null)
            {
                lobbyRoomCodeBar = new GameObject("Lobby_RoomCodeAndSettingsBar");
                lobbyRoomCodeBar.transform.SetParent(lobbyPanel.transform, false);
                RectTransform barRT = lobbyRoomCodeBar.AddComponent<RectTransform>();
                barRT.anchorMin = new Vector2(0f, 1f);
                barRT.anchorMax = new Vector2(0f, 1f);
                barRT.pivot = new Vector2(0f, 1f);
                barRT.anchoredPosition = new Vector2(45f, -35f);
                barRT.sizeDelta = new Vector2(540f, 110f);

                GameObject codeLblObj = new GameObject("RoomCodeText");
                codeLblObj.transform.SetParent(lobbyRoomCodeBar.transform, false);
                RectTransform codeRT = codeLblObj.AddComponent<RectTransform>();
                codeRT.anchoredPosition = new Vector2(-155f, 22f);
                codeRT.sizeDelta = new Vector2(210f, 36f);
                roomCodeValueText = codeLblObj.AddComponent<TextMeshProUGUI>();
                roomCodeValueText.fontSize = 18f;
                roomCodeValueText.color = new Color(0.15f, 0.15f, 0.15f, 1f);
                roomCodeValueText.fontStyle = FontStyles.Bold;
                roomCodeValueText.alignment = TextAlignmentOptions.Left;

                showHideCodeButton = CreateStyledButton(lobbyRoomCodeBar.transform, "Btn_ShowRoomCode", "Kodu Göster", new Vector2(15f, 22f), new Vector2(125f, 32f));
                showHideCodeButtonText = showHideCodeButton.GetComponentInChildren<TextMeshProUGUI>(true);

                copyCodeButton = CreateStyledButton(lobbyRoomCodeBar.transform, "Btn_CopyRoomCode", "Kopyala", new Vector2(145f, 22f), new Vector2(110f, 32f));
                copyCodeButtonText = copyCodeButton.GetComponentInChildren<TextMeshProUGUI>(true);

                openRoomSettingsInLobbyButton = CreateStyledButton(lobbyRoomCodeBar.transform, "Btn_OpenLobbySettings", "ODA AYARLARI", new Vector2(-45f, -24f), new Vector2(260f, 34f));
            }
            else
            {
                if (roomCodeValueText == null)
                {
                    Transform t = lobbyRoomCodeBar.transform.Find("RoomCodeText");
                    if (t != null) roomCodeValueText = t.GetComponent<TextMeshProUGUI>();
                }
                if (showHideCodeButton == null) showHideCodeButton = FindButtonInChild(lobbyRoomCodeBar.transform, "Btn_ShowRoomCode");
                if (showHideCodeButtonText == null && showHideCodeButton != null)
                    showHideCodeButtonText = showHideCodeButton.GetComponentInChildren<TextMeshProUGUI>(true);

                if (copyCodeButton == null) copyCodeButton = FindButtonInChild(lobbyRoomCodeBar.transform, "Btn_CopyRoomCode");
                if (copyCodeButtonText == null && copyCodeButton != null)
                    copyCodeButtonText = copyCodeButton.GetComponentInChildren<TextMeshProUGUI>(true);

                if (openRoomSettingsInLobbyButton == null) openRoomSettingsInLobbyButton = FindButtonInChild(lobbyRoomCodeBar.transform, "Btn_OpenLobbySettings");
            }

            AttachLocalizedKey(openRoomSettingsInLobbyButton, "MP_LOBBY_SETTINGS_BTN");
        }
    }

    private Button FindButtonInChild(Transform parent, string childName)
    {
        if (parent == null) return null;
        Transform t = parent.Find(childName);
        return t != null ? t.GetComponent<Button>() : null;
    }

    private GameObject CreateModalWindow(Transform parent, string objName, Vector2 size, string title)
    {
        GameObject modal = new GameObject(objName);
        modal.transform.SetParent(parent, false);
        RectTransform rt = modal.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;

        Image bg = modal.AddComponent<Image>();
        bg.color = new Color(0.16f, 0.19f, 0.24f, 0.97f);

        TextMeshProUGUI titleTxt = CreateLabel(modal.transform, "ModalTitle_Text", title, new Vector2(0f, (size.y * 0.5f) - 34f), 22f);
        titleTxt.color = new Color(1f, 0.88f, 0.35f, 1f);
        titleTxt.fontStyle = FontStyles.Bold;
        return modal;
    }

    private TextMeshProUGUI CreateLabel(Transform parent, string objName, string text, Vector2 anchoredPos, float fontSize)
    {
        GameObject lblObj = new GameObject(objName);
        lblObj.transform.SetParent(parent, false);
        RectTransform rt = lblObj.AddComponent<RectTransform>();
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(400f, 32f);

        TextMeshProUGUI tmp = lblObj.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        return tmp;
    }

    private Button CreateStyledButton(Transform parent, string name, string label, Vector2 pos, Vector2 size)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent, false);
        RectTransform rt = btnObj.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = btnObj.AddComponent<Image>();
        img.color = Color.white;

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = img;

        GameObject txtObj = new GameObject("Text (TMP)");
        txtObj.transform.SetParent(btnObj.transform, false);
        RectTransform txtRT = txtObj.AddComponent<RectTransform>();
        txtRT.anchorMin = Vector2.zero;
        txtRT.anchorMax = Vector2.one;
        txtRT.offsetMin = Vector2.zero;
        txtRT.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 15.5f;
        tmp.color = new Color(0.12f, 0.12f, 0.12f, 1f);
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;

        return btn;
    }

    private void Setup3DPreviewStudio()
    {
        studioRoot = new GameObject("3D_CharacterPreviewStudio");
        studioRoot.transform.position = new Vector3(500f, -500f, 500f);

        previewSpawnPoint = new GameObject("PreviewSpawnPoint").transform;
        previewSpawnPoint.SetParent(studioRoot.transform, false);
        previewSpawnPoint.localPosition = Vector3.zero;
        previewSpawnPoint.localRotation = Quaternion.identity;

        GameObject camObj = new GameObject("StudioPreviewCamera");
        camObj.transform.SetParent(studioRoot.transform, false);

        studioCamera = camObj.AddComponent<Camera>();
        studioCamera.clearFlags = CameraClearFlags.SolidColor;
        studioCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
        studioCamera.fieldOfView = 40f;
        studioCamera.nearClipPlane = 0.05f;
        studioCamera.farClipPlane = 25f;
        studioCamera.cullingMask = ~0;
        studioCamera.enabled = false;

        GameObject lightObj = new GameObject("StudioKeyLight");
        lightObj.transform.SetParent(studioRoot.transform, false);
        lightObj.transform.localPosition = new Vector3(1.5f, 3.5f, 3.5f);
        lightObj.transform.localEulerAngles = new Vector3(25f, -155f, 0f);
        Light studioLight = lightObj.AddComponent<Light>();
        studioLight.type = LightType.Directional;
        studioLight.intensity = 1.35f;
        studioLight.color = new Color(1f, 0.98f, 0.95f, 1f);
        studioLight.shadows = LightShadows.None;

        livePreviewRT = new RenderTexture(1024, 1024, 24, RenderTextureFormat.ARGB32);
        livePreviewRT.antiAliasing = 4;
        livePreviewRT.Create();

        studioCamera.targetTexture = livePreviewRT;

        if (preview3DRawImage != null)
        {
            preview3DRawImage.texture = livePreviewRT;
            preview3DRawImage.color = Color.white;
        }
    }

    private void MeasureCharacterHeight(GameObject modelObj, out float minY, out float height)
    {
        Renderer[] renderers = modelObj.GetComponentsInChildren<Renderer>(true);
        bool foundMesh = false;
        Bounds bounds = new Bounds(modelObj.transform.position, Vector3.zero);

        if (renderers != null)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || r is ParticleSystemRenderer || r is TrailRenderer) continue;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;

                if (!foundMesh)
                {
                    bounds = r.bounds;
                    foundMesh = true;
                }
                else
                {
                    bounds.Encapsulate(r.bounds);
                }
            }
        }

        if (!foundMesh)
        {
            minY = 0f;
            height = 2f;
            return;
        }

        minY = bounds.min.y - previewSpawnPoint.position.y;
        height = Mathf.Clamp(bounds.size.y, 0.8f, 3.5f);
    }

    private void ApplyLiveCameraTransform(CharacterData data)
    {
        if (studioCamera == null || data == null) return;

        float targetY = currentModelMinY + (currentModelHeight * data.customLiveHeightRatio);
        float distance = currentModelHeight * data.customLiveDistanceMult;

        studioCamera.transform.localPosition = new Vector3(0f, targetY, distance);
        studioCamera.transform.localEulerAngles = new Vector3(data.customLivePitch, 180f, 0f);
    }

    public void GenerateStatic3DPortraitsAndSetupGrid()
    {
        if (availableCharacters == null) return;

        bool wasLiveActive = current3DPreviewInstance != null && current3DPreviewInstance.activeSelf;
        if (wasLiveActive) current3DPreviewInstance.SetActive(false);

        generatedPortraits = new Sprite[availableCharacters.Length];

        for (int i = 0; i < availableCharacters.Length; i++)
        {
            CharacterData data = availableCharacters[i];
            if (data == null) continue;

            if (data.characterIcon != null)
            {
                generatedPortraits[i] = data.characterIcon;
            }
            else if (data.characterPrefab != null)
            {
                generatedPortraits[i] = CaptureStatic3DPortrait(data);
            }

            if (characterFrameButtons != null && i < characterFrameButtons.Length && characterFrameButtons[i] != null)
            {
                int capturedIndex = i;
                Button btn = characterFrameButtons[i];

                Image iconImage = FindPortraitImageOnButton(btn);
                if (iconImage != null && generatedPortraits[i] != null)
                {
                    iconImage.sprite = generatedPortraits[i];
                    iconImage.preserveAspect = true;
                    iconImage.color = Color.white;
                }

                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => OnClickCharacterFrame(capturedIndex));
            }
        }

        if (wasLiveActive)
        {
            current3DPreviewInstance.SetActive(true);
            if (previewingCharacterIndex >= 0 && previewingCharacterIndex < availableCharacters.Length)
            {
                ApplyLiveCameraTransform(availableCharacters[previewingCharacterIndex]);
            }
        }
    }

    private Sprite CaptureStatic3DPortrait(CharacterData data)
    {
        GameObject tempModel = Instantiate(data.characterPrefab, previewSpawnPoint);
        tempModel.transform.localPosition = data.previewPositionOffset;
        tempModel.transform.localRotation = Quaternion.identity;
        tempModel.transform.localScale = Vector3.one * data.previewScale;

        StripGameplayComponentsForPreview(tempModel);

        Animator anim = tempModel.GetComponentInChildren<Animator>();
        if (anim != null)
        {
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            anim.SetBool("IsGrounded", true);
            anim.Update(0.1f);
        }

        MeasureCharacterHeight(tempModel, out float modelMinY, out float modelHeight);
        float targetY = modelMinY + (modelHeight * data.customPortraitHeightRatio);
        float distance = modelHeight * data.customPortraitDistanceMult;

        Color prevBg = studioCamera.backgroundColor;
        studioCamera.backgroundColor = new Color(0.14f, 0.17f, 0.23f, 1f);

        RenderTexture tempRT = RenderTexture.GetTemporary(512, 512, 24, RenderTextureFormat.ARGB32);
        studioCamera.transform.localPosition = new Vector3(0f, targetY, distance);
        studioCamera.transform.localEulerAngles = new Vector3(data.customPortraitPitch, 180f, 0f);
        studioCamera.targetTexture = tempRT;

        studioCamera.Render();

        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = tempRT;

        Texture2D snapshot = new Texture2D(512, 512, TextureFormat.RGB24, false);
        snapshot.ReadPixels(new Rect(0, 0, 512, 512), 0, 0);
        snapshot.Apply();

        RenderTexture.active = previous;

        studioCamera.targetTexture = livePreviewRT;
        studioCamera.backgroundColor = prevBg;
        RenderTexture.ReleaseTemporary(tempRT);

        DestroyImmediate(tempModel);

        return Sprite.Create(snapshot, new Rect(0, 0, snapshot.width, snapshot.height), new Vector2(0.5f, 0.5f));
    }

    private Image FindPortraitImageOnButton(Button btn)
    {
        Image[] images = btn.GetComponentsInChildren<Image>(true);
        foreach (Image img in images)
        {
            if (img.gameObject != btn.gameObject)
                return img;
        }
        return btn.GetComponent<Image>();
    }

    private void StripGameplayComponentsForPreview(GameObject modelObj)
    {
        modelObj.tag = "Untagged";

        ParticleSystem[] particles = modelObj.GetComponentsInChildren<ParticleSystem>(true);
        foreach (var ps in particles)
        {
            if (ps != null) ps.gameObject.SetActive(false);
        }

        TrailRenderer[] trails = modelObj.GetComponentsInChildren<TrailRenderer>(true);
        foreach (var tr in trails)
        {
            if (tr != null) tr.enabled = false;
        }

        SkinnedMeshRenderer[] skinnedMeshes = modelObj.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        foreach (var smr in skinnedMeshes)
        {
            if (smr != null) smr.updateWhenOffscreen = true;
        }

        MonoBehaviour[] scripts = modelObj.GetComponentsInChildren<MonoBehaviour>(true);
        foreach (MonoBehaviour script in scripts)
        {
            if (script == null) continue;
            if (script is PlayerMovement || script is PlayerStats || script is Weapon || script is PassiveAuraSkill || script is ShooterCameraSync)
            {
                script.enabled = false;
            }
        }

        CharacterController cc = modelObj.GetComponentInChildren<CharacterController>();
        if (cc != null) cc.enabled = false;

        Rigidbody[] rbs = modelObj.GetComponentsInChildren<Rigidbody>(true);
        foreach (Rigidbody rb in rbs)
        {
            rb.useGravity = false;
            rb.isKinematic = true;
        }
    }

    public void OnClickCharacterFrame(int index)
    {
        if (isLocalPlayerReady) return;
        if (availableCharacters == null || index < 0 || index >= availableCharacters.Length) return;

        previewingCharacterIndex = index;
        editingCharacterIndex = index;

        CharacterData chosen = availableCharacters[previewingCharacterIndex];

        if (characterInspectPanel != null)
        {
            ModernizeCharacterInspectPanelLayout();
            characterInspectPanel.SetActive(true);
            UIJuiceAnimator.AnimatePanelOpen(characterInspectPanel);
        }

        SpawnLive3DPreviewModel(chosen);
        UpdateInspectPanelTexts(chosen);
        RefreshSoulHeaderUI();
    }

    // =========================================================================================
    // KARAKTER İNCELEME PANELİ:
    // - SAĞ ÜSTTE KIRMIZI 'X' KAPAT BUTONU (2., 3., 4. Fotoğraf)
    // - ALTTA SOLDA 'SEÇ', SAĞDA 'GELİŞTİR (X RUH)' BUTONU (5., 6., 7. Fotoğraf)
    // - 14 KADEMELİ SLIDER BAR (8. ve 9. Fotoğraf)
    // =========================================================================================
    [ContextMenu("Karakter İnceleme Panelini Şimdi Modernize Et")]
    public void ModernizeCharacterInspectPanelLayout()
    {
        if (characterInspectPanel == null) return;

        ChaosChanceUIThemeInstaller installer = FindFirstObjectByType<ChaosChanceUIThemeInstaller>();
        if (installer != null && installer.soulCurrencyIcon != null && customSoulIconSprite == null)
        {
            customSoulIconSprite = installer.soulCurrencyIcon;
        }

        // Sahnedeki mevcut objelerin yerini, boyutunu veya scale'ini ASLA ezmez; sadece eksik referans varsa bağlar!
        Transform rightInfoBox = characterInspectPanel.transform.Find("Modern_StatsInfoBox");
        if (rightInfoBox != null)
        {
            if (masteryTierLabelText == null)
                masteryTierLabelText = rightInfoBox.Find("MasterySlider_Container/MasteryTier_Label")?.GetComponent<TextMeshProUGUI>();
            if (masterySliderEmptyTrackImage == null)
                masterySliderEmptyTrackImage = rightInfoBox.Find("MasterySlider_Container/SliderTrack_Empty_Bg")?.GetComponent<Image>();
            if (masterySliderFilledSegmentsImage == null)
                masterySliderFilledSegmentsImage = rightInfoBox.Find("MasterySlider_Container/SliderTrack_Empty_Bg/SliderTrack_Filled_Segments")?.GetComponent<Image>();
        }

        if (upgradeCharacterButton == null)
        {
            Transform existingUpg = characterInspectPanel.transform.Find("Btn_UpgradeCharacter_Souls");
            if (existingUpg != null) upgradeCharacterButton = existingUpg.GetComponent<Button>();
        }

        if (upgradeCharacterButton != null)
        {
            if (upgradeCharacterButtonText == null)
                upgradeCharacterButtonText = upgradeCharacterButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (upgradeButtonSoulIconImage == null)
                upgradeButtonSoulIconImage = upgradeCharacterButton.transform.Find("UpgradeSoul_Icon")?.GetComponent<Image>();
            if (upgradeButtonCostValueText == null)
                upgradeButtonCostValueText = upgradeCharacterButton.transform.Find("UpgradeSoul_CostText")?.GetComponent<TextMeshProUGUI>();

            // "GELİŞTİR" yazısının sağdaki Ruh İkonuna (R harfine) binmesini engelleyen güvenli alan ayarı:
            // (Sadece yazı kutusu tam genişlikte [0,0] kalmışsa sola çeker; senin elinle yaptığın özel ayarı bozmaz!)
            if (upgradeCharacterButtonText != null)
            {
                RectTransform txtRT = upgradeCharacterButtonText.GetComponent<RectTransform>();
                if (txtRT != null && txtRT.offsetMax.x > -45f)
                {
                    txtRT.anchorMin = new Vector2(0f, 0f);
                    txtRT.anchorMax = new Vector2(1f, 1f);
                    txtRT.offsetMin = new Vector2(14f, 4f);
                    txtRT.offsetMax = new Vector2(-72f, -4f); // Sağdaki Ruh ikonu ve sayı için 72px boşluk bırakır, GELİŞTİR sola kayar!
                    upgradeCharacterButtonText.alignment = TextAlignmentOptions.Center;
                }
            }

            BindButton(upgradeCharacterButton, OnClickUpgradeInspectedCharacter);
        }

        if (closeInspectTopRightButton != null)
        {
            BindButton(closeInspectTopRightButton, OnClickCloseInspectPanel);
        }
    }

    public void OnClickUpgradeInspectedCharacter()
    {
        if (availableCharacters == null || previewingCharacterIndex < 0 || previewingCharacterIndex >= availableCharacters.Length)
            return;

        CharacterData chosen = availableCharacters[previewingCharacterIndex];
        if (chosen == null) return;

        if (MetaProgressionManager.TryUpgradeCharacter(chosen))
        {
            AudioManager.PlayStorePurchase();
            UpdateInspectPanelTexts(chosen);
            RefreshSoulHeaderUI();
        }
        else
        {
            AudioManager.PlayUIHover();
        }
    }

    public void SelectCharacter(int index) => OnClickCharacterFrame(index);

    private void SpawnLive3DPreviewModel(CharacterData data)
    {
        ClearLive3DPreviewModel();

        if (data == null || data.characterPrefab == null) return;

        current3DPreviewInstance = Instantiate(data.characterPrefab, previewSpawnPoint);
        current3DPreviewInstance.transform.localPosition = data.previewPositionOffset;
        current3DPreviewInstance.transform.localRotation = Quaternion.identity;
        current3DPreviewInstance.transform.localScale = Vector3.one * data.previewScale;

        StripGameplayComponentsForPreview(current3DPreviewInstance);

        Animator anim = current3DPreviewInstance.GetComponentInChildren<Animator>();
        if (anim != null)
        {
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            anim.SetFloat("InputX", 0f);
            anim.SetFloat("InputY", 0f);
            anim.SetBool("IsGrounded", true);
            anim.Update(0.05f);
        }

        MeasureCharacterHeight(current3DPreviewInstance, out currentModelMinY, out currentModelHeight);
        ApplyLiveCameraTransform(data);

        if (studioCamera != null) studioCamera.enabled = true;
        if (preview3DRawImage != null)
        {
            preview3DRawImage.texture = livePreviewRT;
            preview3DRawImage.enabled = true;
        }
    }

    private void ClearLive3DPreviewModel()
    {
        if (current3DPreviewInstance != null)
        {
            Destroy(current3DPreviewInstance);
            current3DPreviewInstance = null;
        }
        if (studioCamera != null) studioCamera.enabled = false;
    }

    private void UpdateInspectPanelTexts(CharacterData chosen)
    {
        if (selectedCharacterText == null || chosen == null) return;

        LocalizationManager.EnsureFontSupportForText(selectedCharacterText);

        MetaProgressionManager.GetUpgradedCharacterStats(
            chosen,
            out int masteryLvl,
            out float baseHp,
            out float baseSpd,
            out float baseJmp,
            out float baseDmg,
            out float upgHp,
            out float upgSpeed,
            out float upgJump,
            out float upgDmgMult,
            out float bonusArmor,
            out float bonusCrit
        );

        string charTitle = LocalizationManager.ToUpperLocalized(chosen.GetLocalizedName());
        string charDesc = chosen.GetLocalizedDescription();
        string passiveLine = chosen.GetPassiveAbilitySummary();

        string hpBonusTag = masteryLvl > 0 ? $" <color=#6BFF8E>(+{Mathf.RoundToInt(upgHp - baseHp)})</color>" : "";
        string spdBonusTag = masteryLvl > 0 ? $" <color=#6BFF8E>(+{(upgSpeed - baseSpd):0.0#})</color>" : "";
        string jmpBonusTag = masteryLvl > 0 ? $" <color=#6BFF8E>(+{(upgJump - baseJmp):0.0#})</color>" : "";
        string dmgBonusTag = masteryLvl > 0 ? $" <color=#6BFF8E>(+{(upgDmgMult - baseDmg):0.00})</color>" : "";

        System.Text.StringBuilder sb = new System.Text.StringBuilder(512);
        sb.AppendLine($"<size=132%><b><color=#48E5FF>{charTitle}</color></b></size>");
        sb.AppendLine($"<size=90%><color=#D0DCE8>{charDesc}</color></size>");
        sb.AppendLine("<color=#2A3F5A>--------------------------------</color>");
        sb.AppendLine($"<b><color=#6BFF8E>• {LocalizationManager.Get("TAB_STAT_MAXHP")}:</color></b> <color=#FFFFFF>{upgHp:0}</color>{hpBonusTag}");
        sb.AppendLine($"<b><color=#7CE8FF>• {LocalizationManager.Get("TAB_STAT_MOVE_SPEED")}:</color></b> <color=#FFFFFF>{upgSpeed:0.0#}</color>{spdBonusTag}");
        sb.AppendLine($"<b><color=#7CE8FF>• {LocalizationManager.Get("STORE_PRI_JUMP", upgJump.ToString("0.0#"))}</color></b>{jmpBonusTag}");
        sb.AppendLine($"<b><color=#FFE047>• {LocalizationManager.Get("TAB_STAT_DMG_MULT")}:</color></b> <color=#FFFFFF>x{upgDmgMult:0.00}</color>{dmgBonusTag}");

        if (masteryLvl > 0)
        {
            sb.AppendLine($"<b><color=#55B8FF>• +{bonusArmor:0} {LocalizationManager.Get("TAB_STAT_ARMOR_UNIT")} & +%{bonusCrit:0} {LocalizationManager.Get("TAB_STAT_CRIT_CHANCE")}</color></b>");
        }

        if (!string.IsNullOrEmpty(passiveLine))
        {
            sb.AppendLine("<color=#2A3F5A>--------------------------------</color>");
            sb.AppendLine($"<size=93%><b><color=#FFD700>{passiveLine}</color></b></size>");
        }

        selectedCharacterText.text = sb.ToString();

        if (masteryTierLabelText != null)
        {
            LocalizationManager.EnsureFontSupportForText(masteryTierLabelText);
            masteryTierLabelText.text = LocalizationManager.Get("CHAR_MASTERY_TIER", masteryLvl, MetaProgressionManager.MAX_CHARACTER_MASTERY_LEVEL);
        }

        if (masterySliderFilledSegmentsImage != null)
        {
            masterySliderFilledSegmentsImage.fillAmount = MetaProgressionManager.GetSegmentedBarFillAmount(masteryLvl);
        }

        if (upgradeCharacterButton != null && upgradeCharacterButtonText != null)
        {
            LocalizationManager.EnsureFontSupportForText(upgradeCharacterButtonText);
            bool isMax = masteryLvl >= MetaProgressionManager.MAX_CHARACTER_MASTERY_LEVEL;
            RectTransform txtRT = upgradeCharacterButtonText.GetComponent<RectTransform>();

            if (isMax)
            {
                if (txtRT != null)
                {
                    txtRT.offsetMin = new Vector2(10f, 4f);
                    txtRT.offsetMax = new Vector2(-10f, -4f);
                }
                upgradeCharacterButtonText.text = LocalizationManager.Get("BTN_UPGRADE_MAX");
                upgradeCharacterButtonText.color = new Color(0.45f, 1f, 0.65f, 1f);
                upgradeCharacterButton.interactable = false;

                if (upgradeButtonSoulIconImage != null) upgradeButtonSoulIconImage.gameObject.SetActive(false);
                if (upgradeButtonCostValueText != null) upgradeButtonCostValueText.gameObject.SetActive(false);
            }
            else
            {
                // Yazının sağdaki ruh ikonuna binmemesi için sağdan -72px boşluk bırakarak sola yaslar!
                if (txtRT != null && txtRT.offsetMax.x > -45f)
                {
                    txtRT.offsetMin = new Vector2(14f, 4f);
                    txtRT.offsetMax = new Vector2(-72f, -4f);
                }

                int nextCost = MetaProgressionManager.GetUpgradeCostForNextLevel(chosen);
                bool canAfford = MetaProgressionManager.TotalSouls >= nextCost;

                string rawUpgradeLabel = LocalizationManager.Get("BTN_UPGRADE_CHAR", nextCost);
                int parenIdx = rawUpgradeLabel.IndexOf('(');
                string cleanActionWord = parenIdx > 0 ? rawUpgradeLabel.Substring(0, parenIdx).Trim() : "GELİŞTİR";

                upgradeCharacterButtonText.text = cleanActionWord;
                upgradeCharacterButtonText.color = canAfford ? Color.white : new Color(0.82f, 0.82f, 0.85f, 0.9f);

                if (upgradeButtonSoulIconImage != null)
                {
                    upgradeButtonSoulIconImage.gameObject.SetActive(true);
                    if (upgradeButtonSoulIconImage.sprite == null)
                        upgradeButtonSoulIconImage.sprite = customSoulIconSprite != null ? customSoulIconSprite : GetOrCreateProceduralSoulFlameSprite();
                }

                if (upgradeButtonCostValueText != null)
                {
                    upgradeButtonCostValueText.gameObject.SetActive(true);
                    upgradeButtonCostValueText.text = nextCost.ToString();
                    upgradeButtonCostValueText.color = canAfford ? new Color(0.48f, 0.96f, 1f, 1f) : new Color(1f, 0.48f, 0.48f, 1f);
                }

                upgradeCharacterButton.interactable = canAfford;
            }
        }
    }

    public void OnClickConfirmCharacter()
    {
        if (isLocalPlayerReady) return;
        if (previewingCharacterIndex < 0 || previewingCharacterIndex >= availableCharacters.Length) return;

        confirmedCharacterIndex = previewingCharacterIndex;
        CharacterData confirmedData = availableCharacters[confirmedCharacterIndex];

        int localSlot = GameSessionManager.Instance != null ? GameSessionManager.Instance.localPlayerSlotIndex : 0;
        if (GameSessionManager.Instance != null)
            GameSessionManager.Instance.SetPlayerCharacter(localSlot, confirmedData);

        OnClickCloseInspectPanel();
        UpdateLobbyUI();
    }

    public void OnClickCloseInspectPanel()
    {
        if (characterInspectPanel != null) characterInspectPanel.SetActive(false);
        ClearLive3DPreviewModel();
        previewingCharacterIndex = -1;
    }

    private void RefreshPlayerSlotFramesAndPortraits()
    {
        if (playerSlotPortraitImages == null) return;

        int activeFrameCount = GameSessionManager.Instance != null && GameSessionManager.Instance.isMultiplayer
            ? Mathf.Clamp(GameSessionManager.Instance.maxPlayers, 2, 4)
            : 1;

        int localSlot = GameSessionManager.Instance != null ? GameSessionManager.Instance.localPlayerSlotIndex : 0;

        for (int i = 0; i < playerSlotPortraitImages.Length; i++)
        {
            bool shouldShowSlot = (i < activeFrameCount);
            if (playerSlotContainers != null && i < playerSlotContainers.Length && playerSlotContainers[i] != null)
            {
                playerSlotContainers[i].SetActive(shouldShowSlot);
            }
            else if (playerSlotPortraitImages[i] != null)
            {
                playerSlotPortraitImages[i].gameObject.SetActive(shouldShowSlot);
            }

            if (!shouldShowSlot) continue;

            bool isJoined = (i < currentPlayersInLobby) ||
                            (GameSessionManager.Instance != null && GameSessionManager.Instance.lobbySlotConnected[i]);

            if (playerSlotNameTexts != null && i < playerSlotNameTexts.Length && playerSlotNameTexts[i] != null)
            {
                string dispName = isJoined && GameSessionManager.Instance != null
                    ? GameSessionManager.Instance.GetPlayerName(i)
                    : $"Player {i + 1}";

                playerSlotNameTexts[i].text = dispName;
                Color baseCol = playerSlotNameTexts[i].color;
                baseCol.a = isJoined ? 1f : 0.55f;
                playerSlotNameTexts[i].color = baseCol;
            }

            Image slotImg = playerSlotPortraitImages[i];
            if (slotImg == null) continue;

            CharacterData slotChar = GameSessionManager.Instance != null
                ? GameSessionManager.Instance.lobbyPlayerCharacters[i]
                : null;

            if (i == localSlot && slotChar == null && confirmedCharacterIndex >= 0 && confirmedCharacterIndex < availableCharacters.Length)
            {
                slotChar = availableCharacters[confirmedCharacterIndex];
            }

            Sprite portraitSprite = FindPortraitSpriteForCharacter(slotChar);
            if (portraitSprite != null && isJoined)
            {
                slotImg.sprite = portraitSprite;
                slotImg.preserveAspect = true;
                slotImg.color = Color.white;
            }
            else
            {
                Sprite defaultSpr = (defaultEmptySlotSprites != null && i < defaultEmptySlotSprites.Length) ? defaultEmptySlotSprites[i] : null;
                Color defaultCol = (defaultEmptySlotColors != null && i < defaultEmptySlotColors.Length) ? defaultEmptySlotColors[i] : new Color(1f, 1f, 1f, 0.25f);

                slotImg.sprite = defaultSpr;
                slotImg.color = defaultSpr != null ? defaultCol : new Color(defaultCol.r, defaultCol.g, defaultCol.b, 0.25f);
            }

            bool isSlotReady = isJoined && slotChar != null &&
                               GameSessionManager.Instance != null &&
                               GameSessionManager.Instance.GetPlayerReady(i);

            if (playerSlotReadyBorders != null && i < playerSlotReadyBorders.Length && playerSlotReadyBorders[i] != null)
            {
                playerSlotReadyBorders[i].SetActive(isSlotReady);
            }

            if (playerSlotReadyTexts != null && i < playerSlotReadyTexts.Length && playerSlotReadyTexts[i] != null)
            {
                playerSlotReadyTexts[i].gameObject.SetActive(isSlotReady);
                if (isSlotReady)
                {
                    LocalizationManager.EnsureFontSupportForText(playerSlotReadyTexts[i]);
                    playerSlotReadyTexts[i].text = LocalizationManager.Get("LBL_SLOT_READY");
                }
            }
        }
    }

    private Sprite FindPortraitSpriteForCharacter(CharacterData data)
    {
        if (data == null || availableCharacters == null || generatedPortraits == null) return null;
        for (int i = 0; i < availableCharacters.Length; i++)
        {
            if (availableCharacters[i] == data && i < generatedPortraits.Length)
                return generatedPortraits[i];
        }
        return data.characterIcon;
    }

    private void ClearPlayerSlotPortraits()
    {
        if (GameSessionManager.Instance != null)
        {
            for (int i = 0; i < 4; i++)
            {
                GameSessionManager.Instance.lobbyPlayerCharacters[i] = null;
                GameSessionManager.Instance.lobbyPlayerReady[i] = false;
            }
        }
        RefreshPlayerSlotFramesAndPortraits();
    }

    private static string NormalizeButtonTextForMatch(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "";
        string singleLine = raw.Replace("\r", " ").Replace("\n", " ").Replace("\t", " ");
        while (singleLine.Contains("  "))
            singleLine = singleLine.Replace("  ", " ");
        return singleLine.Trim().ToUpper(new System.Globalization.CultureInfo("tr-TR"));
    }

    private void AutoBindSceneButtons()
    {
        AttachLocalizedKey(startGameButton, "BTN_START_GAME");
        AttachLocalizedKey(confirmCharacterButton, "BTN_CONFIRM_CHAR");
        AttachLocalizedKey(createRoomMenuButton, "MP_CREATE_ROOM");
        AttachLocalizedKey(findRoomMenuButton, "MP_FIND_ROOM");
        AttachLocalizedKey(closeChoicePanelButton, "BTN_CLOSE_PREVIEW");
        AttachLocalizedKey(capacity2Button, "BTN_2PLAYERS");
        AttachLocalizedKey(capacity3Button, "BTN_3PLAYERS");
        AttachLocalizedKey(capacity4Button, "BTN_4PLAYERS");
        AttachLocalizedKey(confirmRoomSetupButton, "MP_CONFIRM_CONTINUE");
        AttachLocalizedKey(closeRoomSetupButton, "BTN_CLOSE_PREVIEW");
        AttachLocalizedKey(joinByCodeButton, "MP_JOIN_ROOM");
        AttachLocalizedKey(closeFindRoomButton, "BTN_BACK");
        AttachLocalizedKey(openRoomSettingsInLobbyButton, "MP_LOBBY_SETTINGS_BTN");

        Dictionary<string, string> textToKeyMap = new Dictionary<string, string>()
        {
            { "TEK OYUNCULU", "BTN_SINGLEPLAYER" },
            { "SINGLEPLAYER", "BTN_SINGLEPLAYER" },
            { "EINZELSPIELER", "BTN_SINGLEPLAYER" },
            { "ÇOK OYUNCULU", "BTN_MULTIPLAYER" },
            { "MULTIPLAYER", "BTN_MULTIPLAYER" },
            { "MEHRSPIELER", "BTN_MULTIPLAYER" },
            { "AYARLAR", "BTN_SETTINGS" },
            { "SETTINGS", "BTN_SETTINGS" },
            { "EINSTELLUNGEN", "BTN_SETTINGS" },
            { "DİL", "LBL_LANGUAGE" },
            { "DİLİ", "LBL_LANGUAGE" },
            { "DİL:", "LBL_LANGUAGE" },
            { "LANGUAGE", "LBL_LANGUAGE" },
            { "SPRACHE", "LBL_LANGUAGE" },
            { "ÇIKIŞ", "BTN_QUIT" },
            { "QUIT", "BTN_QUIT" },
            { "BEENDEN", "BTN_QUIT" },
            { "+ ARKADAŞ DAVET ET", "BTN_INVITE" },
            { "ARKADAŞ DAVET ET", "BTN_INVITE" },
            { "+ INVITE FRIEND", "BTN_INVITE" },
            { "+ FREUND EINLADEN", "BTN_INVITE" },
            { "HIZLI SEÇ", "BTN_CHAR_FAST" },
            { "TANK SEÇ", "BTN_CHAR_TANK" },
            { "SEÇ", "BTN_CONFIRM_CHAR" },
            { "SELECT", "BTN_CONFIRM_CHAR" },
            { "WÄHLEN", "BTN_CONFIRM_CHAR" },
            { "KAPAT", "BTN_CLOSE_PREVIEW" },
            { "CLOSE", "BTN_CLOSE_PREVIEW" },
            { "SCHLIESSEN", "BTN_CLOSE_PREVIEW" },
            { "OYUNU BAŞLAT", "BTN_START_GAME" },
            { "START GAME", "BTN_START_GAME" },
            { "SPIEL STARTEN", "BTN_START_GAME" },
            { "GERİ DÖN", "BTN_BACK" },
            { "BACK", "BTN_BACK" },
            { "ZURÜCK", "BTN_BACK" },
            { "ODA KUR", "MP_CREATE_ROOM" },
            { "CREATE ROOM", "MP_CREATE_ROOM" },
            { "RAUM ERSTELLEN", "MP_CREATE_ROOM" },
            { "ODA BUL", "MP_FIND_ROOM" },
            { "FIND ROOM", "MP_FIND_ROOM" },
            { "RAUM SUCHEN", "MP_FIND_ROOM" },
            { "ODA AYARLARI", "MP_ROOM_SETTINGS" },
            { "ROOM SETTINGS", "MP_ROOM_SETTINGS" },
            { "ODA AYARLARI (KİŞİ / GİZLİLİK)", "MP_LOBBY_SETTINGS_BTN" },
            { "KİŞİ SAYISI (ODA KAPASİTESİ):", "MP_CAPACITY_LABEL" },
            { "KİŞİ SAYISI:", "MP_CAPACITY_LABEL" },
            { "PLAYER COUNT:", "MP_CAPACITY_LABEL" },
            { "ODA GİZLİLİĞİ (TIKLA DEĞİŞTİR):", "MP_PRIVACY_LABEL" },
            { "GİZLİLİK:", "MP_PRIVACY_LABEL" },
            { "PRIVACY:", "MP_PRIVACY_LABEL" },
            { "ONAYLA / DEVAM ET", "MP_CONFIRM_CONTINUE" },
            { "ONAYLA", "MP_CONFIRM_CONTINUE" },
            { "CONFIRM", "MP_CONFIRM_CONTINUE" },
            { "ARKADAŞININ 6 HANELİ ODA KODUNU GİR:", "MP_ENTER_CODE_LABEL" },
            { "6 HANELİ ODA KODU:", "MP_ENTER_CODE_LABEL" },
            { "6-DIGIT ROOM CODE:", "MP_ENTER_CODE_LABEL" },
            { "ODAYA KATIL", "MP_JOIN_ROOM" },
            { "JOIN ROOM", "MP_JOIN_ROOM" },
            { "2 KİŞİ", "BTN_2PLAYERS" },
            { "3 KİŞİ", "BTN_3PLAYERS" },
            { "4 KİŞİ", "BTN_4PLAYERS" }
        };

        TMP_Text[] allTexts = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (TMP_Text tmp in allTexts)
        {
            if (tmp == null) continue;
            if (tmp == selectedCharacterText || tmp == lobbyStatusText ||
                tmp == readyButtonText || tmp == currentLanguageNameText ||
                tmp == privacyToggleBtnText || tmp == roomCodeValueText ||
                tmp == showHideCodeButtonText || tmp == copyCodeButtonText ||
                tmp == soulHeaderValueText || tmp == upgradeCharacterButtonText ||
                tmp == masteryTierLabelText)
                continue;

            if (closeInspectTopRightButton != null && tmp.transform.IsChildOf(closeInspectTopRightButton.transform))
                continue;

            if (tmp.gameObject.name == "SlotPlayerNameText" || tmp.gameObject.name == "SlotReadyStatusText")
                continue;

            LocalizedText loc = tmp.GetComponent<LocalizedText>();
            if (loc != null && !string.IsNullOrEmpty(loc.translationKey))
            {
                loc.UpdateText();
                continue;
            }

            string normalized = NormalizeButtonTextForMatch(tmp.text);
            if (textToKeyMap.TryGetValue(normalized, out string matchedKey))
            {
                if (loc == null) loc = tmp.gameObject.AddComponent<LocalizedText>();
                loc.SetKey(matchedKey);
                continue;
            }

            string parentName = tmp.transform.parent != null ? tmp.transform.parent.name.ToLowerInvariant() : "";
            string selfName = tmp.gameObject.name.ToLowerInvariant();
            string combinedName = selfName + " " + parentName;

            if (combinedName.Contains("singleplayer") || combinedName.Contains("tekoyuncu"))
                AttachLocalizedKey(tmp, "BTN_SINGLEPLAYER");
            else if (combinedName.Contains("multiplayer") || combinedName.Contains("cokoyuncu"))
                AttachLocalizedKey(tmp, "BTN_MULTIPLAYER");
            else if (combinedName.Contains("settings") || combinedName.Contains("ayarlar"))
                AttachLocalizedKey(tmp, "BTN_SETTINGS");
            else if (combinedName.Contains("quit") || combinedName.Contains("exit") || combinedName.Contains("cikis"))
                AttachLocalizedKey(tmp, "BTN_QUIT");
            else if (combinedName.Contains("back") || combinedName.Contains("geridon"))
                AttachLocalizedKey(tmp, "BTN_BACK");
            else if (combinedName.Contains("confirmchar") || combinedName.Contains("selectchar"))
                AttachLocalizedKey(tmp, "BTN_CONFIRM_CHAR");
            else if (combinedName.Contains("startgame") || combinedName.Contains("oyunubaslat"))
                AttachLocalizedKey(tmp, "BTN_START_GAME");
            else if (combinedName.Contains("invite") || combinedName.Contains("davet"))
                AttachLocalizedKey(tmp, "BTN_INVITE");
        }
    }

    private void RefreshAllDynamicTexts()
    {
        EnsureMultiplayerSubPanelsExist(false);
        AutoBindSceneButtons();
        RefreshSoulHeaderUI();

        if (availableCharacters != null && previewingCharacterIndex >= 0 && previewingCharacterIndex < availableCharacters.Length)
        {
            UpdateInspectPanelTexts(availableCharacters[previewingCharacterIndex]);
        }

        UpdatePrivacyButtonLabel();
        UpdateRoomCodeUI();
        UpdateLobbyUI();
        UpdateLanguageSelectorUI();
    }

    private void UpdateLanguageSelectorUI()
    {
        if (currentLanguageNameText != null)
        {
            LocalizationManager.EnsureFontSupportForText(currentLanguageNameText);
            currentLanguageNameText.text = LocalizationManager.Get("LANG_NAME");
        }
    }

    public void OnClickOpenSettings()
    {
        OnClickCloseInspectPanel();
        CloseAllMultiplayerModals();
        if (mainPanel != null) mainPanel.SetActive(false);
        if (lobbyPanel != null) lobbyPanel.SetActive(false);
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(true);
            GameSettingsManager.BuildOrUpdateSettingsPanelUI(settingsPanel, true, ShowMainMenu);
        }
        AutoBindSceneButtons();
        UpdateLanguageSelectorUI();
    }

    public void OnClickNextLanguage() => LocalizationManager.NextLanguage();
    public void OnClickPreviousLanguage() => LocalizationManager.PreviousLanguage();
    public void OnClickToggleLanguage() => LocalizationManager.NextLanguage();
    public void OnClickSetLanguage(string langCode) => LocalizationManager.SetLanguage(langCode);

    public void ShowMainMenu()
    {
        OnClickCloseInspectPanel();
        CloseAllMultiplayerModals();
        if (mainPanel != null) mainPanel.SetActive(true);
        if (lobbyPanel != null) lobbyPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        RefreshSoulHeaderUI();
    }

    private void CloseAllMultiplayerModals()
    {
        if (multiplayerChoicePanel != null) multiplayerChoicePanel.SetActive(false);
        if (roomSetupModalPanel != null) roomSetupModalPanel.SetActive(false);
        if (findRoomModalPanel != null) findRoomModalPanel.SetActive(false);
    }

    public void OnClickSingleplayer()
    {
        CloseAllMultiplayerModals();
        if (GameSessionManager.Instance != null) GameSessionManager.Instance.ConfigureSingleplayer();
        if (NetworkManager.Instance != null) NetworkManager.Instance.isRoomHost = true;

        currentPlayersInLobby = 1;
        isLocalPlayerReady = false;

        ResetLobbySelectionState();

        if (mainPanel != null) mainPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (lobbyPanel != null) lobbyPanel.SetActive(true);
        if (multiplayerTopBar != null) multiplayerTopBar.SetActive(false);
        if (lobbyRoomCodeBar != null) lobbyRoomCodeBar.SetActive(false);

        UpdateLobbyUI();
        RefreshSoulHeaderUI();
    }

    public void OnClickMultiplayer()
    {
        OnClickCloseInspectPanel();
        if (roomSetupModalPanel != null) roomSetupModalPanel.SetActive(false);
        if (findRoomModalPanel != null) findRoomModalPanel.SetActive(false);

        if (multiplayerChoicePanel != null)
        {
            multiplayerChoicePanel.SetActive(true);
        }
        RefreshAllDynamicTexts();
    }

    public void OnClickCloseMultiplayerChoicePanel()
    {
        if (multiplayerChoicePanel != null)
            multiplayerChoicePanel.SetActive(false);
    }

    public void OnClickOpenCreateRoomModal()
    {
        isEditingRoomFromInsideLobby = false;
        if (multiplayerChoicePanel != null) multiplayerChoicePanel.SetActive(false);

        if (GameSessionManager.Instance != null) GameSessionManager.Instance.ConfigureMultiplayer(2, LobbyPrivacy.Public, true);
        isRoomCodeVisible = false;

        UpdateRoomSetupModalVisuals();
        if (roomSetupModalPanel != null) roomSetupModalPanel.SetActive(true);
        RefreshAllDynamicTexts();
    }

    public void OnClickOpenRoomSettingsFromLobby()
    {
        isEditingRoomFromInsideLobby = true;
        UpdateRoomSetupModalVisuals();
        if (roomSetupModalPanel != null) roomSetupModalPanel.SetActive(true);
        RefreshAllDynamicTexts();
    }

    public void OnClickConfirmRoomSetup()
    {
        if (roomSetupModalPanel != null) roomSetupModalPanel.SetActive(false);
        CloseAllMultiplayerModals();

        if (!isEditingRoomFromInsideLobby)
        {
            currentPlayersInLobby = 1;
            isLocalPlayerReady = false;
            ResetLobbySelectionState();

            if (mainPanel != null) mainPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (lobbyPanel != null) lobbyPanel.SetActive(true);
        }

        if (multiplayerTopBar != null) multiplayerTopBar.SetActive(true);
        if (lobbyRoomCodeBar != null) lobbyRoomCodeBar.SetActive(true);

        if (GameSessionManager.Instance != null && NetworkManager.Instance != null)
        {
            if (!isEditingRoomFromInsideLobby || string.IsNullOrEmpty(NetworkManager.Instance.currentRoomCode))
            {
                NetworkManager.Instance.StartHostRoom(
                    GameSessionManager.Instance.roomCode,
                    GameSessionManager.Instance.maxPlayers,
                    GameSessionManager.Instance.privacy,
                    (success) => {
                        if (success) Debug.Log("[LOBİ] Photon Bulut Odası başarıyla açıldı!");
                    }
                );
            }
            else
            {
                NetworkManager.Instance.UpdateRoomSettingsInLobby(
                    GameSessionManager.Instance.maxPlayers,
                    GameSessionManager.Instance.privacy
                );
            }
        }

        UpdateRoomCodeUI();
        UpdateLobbyUI();
    }

    public void OnClickCloseRoomSetupModal()
    {
        if (roomSetupModalPanel != null) roomSetupModalPanel.SetActive(false);
        if (!isEditingRoomFromInsideLobby && multiplayerChoicePanel != null)
        {
            multiplayerChoicePanel.SetActive(true);
        }
    }

    public void OnClickOpenFindRoomModal()
    {
        if (multiplayerChoicePanel != null) multiplayerChoicePanel.SetActive(false);
        if (joinRoomCodeInput != null) joinRoomCodeInput.text = "";
        if (findRoomModalPanel != null) findRoomModalPanel.SetActive(true);
        RefreshAllDynamicTexts();
    }

    public void OnClickCloseFindRoomModal()
    {
        if (findRoomModalPanel != null) findRoomModalPanel.SetActive(false);
        if (multiplayerChoicePanel != null) multiplayerChoicePanel.SetActive(true);
    }

    public void OnClickJoinRoomByCode()
    {
        string enteredCode = joinRoomCodeInput != null ? joinRoomCodeInput.text.Trim().ToUpperInvariant() : "";
        if (string.IsNullOrEmpty(enteredCode) && GameSessionManager.Instance != null)
            enteredCode = GameSessionManager.Instance.GenerateNewRoomCode();

        if (GameSessionManager.Instance != null)
        {
            GameSessionManager.Instance.ConfigureMultiplayer(4, LobbyPrivacy.Public, false);
            GameSessionManager.Instance.roomCode = enteredCode;
        }

        CloseAllMultiplayerModals();
        currentPlayersInLobby = 2;
        isLocalPlayerReady = false;
        isRoomCodeVisible = false;
        ResetLobbySelectionState();

        if (mainPanel != null) mainPanel.SetActive(false);
        if (lobbyPanel != null) lobbyPanel.SetActive(true);
        if (multiplayerTopBar != null) multiplayerTopBar.SetActive(true);
        if (lobbyRoomCodeBar != null) lobbyRoomCodeBar.SetActive(true);

        if (NetworkManager.Instance != null)
        {
            NetworkManager.Instance.JoinRoomByCodeOrRandom(enteredCode, (ok) =>
            {
                UpdateLobbyUI();
            });
        }

        UpdateRoomCodeUI();
        UpdateLobbyUI();
    }

    private void ResetLobbySelectionState()
    {
        OnClickCloseInspectPanel();
        confirmedCharacterIndex = -1;
        isLocalPlayerReady = false;
        if (GameSessionManager.Instance != null) GameSessionManager.Instance.selectedCharacter = null;
        ClearPlayerSlotPortraits();
    }

    public void OnClickQuit() => Application.Quit();

    public void SetRoomCapacity(int capacity)
    {
        if (GameSessionManager.Instance == null) return;
        GameSessionManager.Instance.ConfigureMultiplayer(capacity, GameSessionManager.Instance.privacy, false);

        if (currentPlayersInLobby > capacity)
        {
            for (int i = capacity; i < 4; i++)
            {
                GameSessionManager.Instance.lobbySlotConnected[i] = false;
                GameSessionManager.Instance.lobbyPlayerCharacters[i] = null;
                GameSessionManager.Instance.lobbyPlayerReady[i] = false;
            }
            currentPlayersInLobby = capacity;
        }

        UpdateRoomSetupModalVisuals();
        UpdateLobbyUI();
    }

    public void SetRoomCapacity2() => SetRoomCapacity(2);
    public void SetRoomCapacity3() => SetRoomCapacity(3);
    public void SetRoomCapacity4() => SetRoomCapacity(4);

    public void ToggleRoomPrivacy()
    {
        if (GameSessionManager.Instance == null) return;
        LobbyPrivacy newPrivacy = (GameSessionManager.Instance.privacy == LobbyPrivacy.Public)
            ? LobbyPrivacy.FriendsOnly
            : LobbyPrivacy.Public;

        GameSessionManager.Instance.ConfigureMultiplayer(GameSessionManager.Instance.maxPlayers, newPrivacy, false);
        UpdateRoomSetupModalVisuals();
        UpdateLobbyUI();
    }

    private void UpdateRoomSetupModalVisuals()
    {
        UpdatePrivacyButtonLabel();

        if (!tintSelectedCapacityButtons) return;

        int currentCap = GameSessionManager.Instance != null ? GameSessionManager.Instance.maxPlayers : 2;
        Button[] capBtns = { capacity2Button, capacity3Button, capacity4Button };

        for (int i = 0; i < capBtns.Length; i++)
        {
            if (capBtns[i] == null) continue;
            int btnCap = i + 2;
            Image img = capBtns[i].GetComponent<Image>();
            if (img != null)
            {
                img.color = (btnCap == currentCap) ? selectedCapacityColor : normalCapacityColor;
            }
        }
    }

    private void UpdatePrivacyButtonLabel()
    {
        if (privacyToggleBtnText == null) return;
        LocalizationManager.EnsureFontSupportForText(privacyToggleBtnText);

        bool isPublic = (GameSessionManager.Instance == null || GameSessionManager.Instance.privacy == LobbyPrivacy.Public);
        string raw = isPublic
            ? LocalizationManager.Get("PRIVACY_PUBLIC")
            : LocalizationManager.Get("PRIVACY_FRIENDS");
        privacyToggleBtnText.text = LocalizationManager.ToUpperLocalized(raw);
    }

    public void OnClickToggleRoomCodeVisibility()
    {
        isRoomCodeVisible = !isRoomCodeVisible;
        UpdateRoomCodeUI();
    }

    public void OnClickCopyRoomCode()
    {
        if (GameSessionManager.Instance == null) return;
        if (string.IsNullOrEmpty(GameSessionManager.Instance.roomCode))
            GameSessionManager.Instance.GenerateNewRoomCode();

        GUIUtility.systemCopyBuffer = GameSessionManager.Instance.roomCode;
        copyFeedbackTimer = 1.5f;

        if (copyCodeButtonText != null)
        {
            LocalizationManager.EnsureFontSupportForText(copyCodeButtonText);
            copyCodeButtonText.text = LocalizationManager.Get("MP_COPIED");
        }
    }

    private void UpdateRoomCodeUI()
    {
        string realCode = "******";
        if (GameSessionManager.Instance != null)
        {
            realCode = GameSessionManager.Instance.roomCode;
            if (string.IsNullOrEmpty(realCode))
                realCode = GameSessionManager.Instance.GenerateNewRoomCode();
        }

        if (roomCodeValueText != null)
        {
            LocalizationManager.EnsureFontSupportForText(roomCodeValueText);
            string displayed = isRoomCodeVisible ? realCode : "******";
            roomCodeValueText.text = LocalizationManager.Get("MP_ROOM_CODE_PREFIX", displayed);
        }

        if (showHideCodeButtonText != null)
        {
            LocalizationManager.EnsureFontSupportForText(showHideCodeButtonText);
            showHideCodeButtonText.text = isRoomCodeVisible
                ? LocalizationManager.Get("MP_HIDE_CODE")
                : LocalizationManager.Get("MP_SHOW_CODE");
        }

        if (copyCodeButtonText != null && copyFeedbackTimer <= 0f)
        {
            LocalizationManager.EnsureFontSupportForText(copyCodeButtonText);
            copyCodeButtonText.text = LocalizationManager.Get("MP_COPY");
        }
    }

    public void OnClickInviteFriend()
    {
        if (GameSessionManager.Instance == null) return;
        int max = GameSessionManager.Instance.maxPlayers;
        if (currentPlayersInLobby >= max) return;
        if (testSimulateFriendJoin) OnPlayerJoinedLobby();
    }

    public void OnPlayerJoinedLobby(string joinedSteamName = "")
    {
        if (GameSessionManager.Instance == null) return;
        int max = GameSessionManager.Instance.maxPlayers;
        if (currentPlayersInLobby < max)
        {
            int newSlotIndex = currentPlayersInLobby;
            currentPlayersInLobby++;

            string resolvedSteamName = !string.IsNullOrWhiteSpace(joinedSteamName)
                ? joinedSteamName
                : $"SteamPlayer_{newSlotIndex + 1}";

            GameSessionManager.Instance.SetPlayerName(newSlotIndex, resolvedSteamName);

            if (availableCharacters != null && availableCharacters.Length > 0)
            {
                CharacterData autoChar = availableCharacters[newSlotIndex % availableCharacters.Length];
                GameSessionManager.Instance.SetPlayerCharacter(newSlotIndex, autoChar);
            }

            GameSessionManager.Instance.SetPlayerReady(newSlotIndex, true, false);

            UpdateLobbyUI();
        }
    }

    public void OnPlayerLeftLobby()
    {
        if (GameSessionManager.Instance == null) return;
        if (currentPlayersInLobby > 1)
        {
            currentPlayersInLobby--;
            GameSessionManager.Instance.SetPlayerCharacter(currentPlayersInLobby, null);
            GameSessionManager.Instance.SetPlayerReady(currentPlayersInLobby, false, false);
            GameSessionManager.Instance.lobbySlotConnected[currentPlayersInLobby] = false;
            UpdateLobbyUI();
        }
    }

    public void SyncConnectedPlayerCountFromNetwork(int connectedCount)
    {
        if (GameSessionManager.Instance == null) return;
        int connectedSlots = 0;
        for (int i = 0; i < GameSessionManager.Instance.maxPlayers; i++)
        {
            if (GameSessionManager.Instance.lobbySlotConnected[i])
                connectedSlots++;
        }

        int resolvedCount = Mathf.Max(connectedCount, connectedSlots);
        currentPlayersInLobby = Mathf.Clamp(resolvedCount, 1, GameSessionManager.Instance.maxPlayers);
        UpdateLobbyUI();
    }

    public void ApplyRemoteLobbyCharacterAndRefresh(int slotIndex, string characterName)
    {
        if (availableCharacters != null && !string.IsNullOrEmpty(characterName) && GameSessionManager.Instance != null)
        {
            foreach (var c in availableCharacters)
            {
                if (c != null && c.characterName == characterName)
                {
                    GameSessionManager.Instance.SetPlayerCharacter(slotIndex, c);
                    break;
                }
            }
        }
        UpdateLobbyUI();
    }

    public void OnClickToggleReady()
    {
        if (GameSessionManager.Instance == null) return;
        int localSlot = GameSessionManager.Instance.localPlayerSlotIndex;
        CharacterData myChar = GameSessionManager.Instance.lobbyPlayerCharacters[localSlot];

        if (myChar == null && confirmedCharacterIndex < 0 && !isLocalPlayerReady) return;

        isLocalPlayerReady = !isLocalPlayerReady;
        GameSessionManager.Instance.SetPlayerReady(localSlot, isLocalPlayerReady, true);

        if (isLocalPlayerReady) OnClickCloseInspectPanel();
        UpdateLobbyUI();
    }

    private bool AreAllPlayersReadyAndRoomFull()
    {
        if (GameSessionManager.Instance == null) return false;
        int max = GameSessionManager.Instance.maxPlayers;
        if (currentPlayersInLobby < max) return false;

        for (int i = 0; i < max; i++)
        {
            if (GameSessionManager.Instance.lobbyPlayerCharacters[i] == null) return false;
            if (!GameSessionManager.Instance.GetPlayerReady(i)) return false;
        }
        return true;
    }

    public void OnClickStartGame()
    {
        if (GameSessionManager.Instance == null) return;
        int localSlot = GameSessionManager.Instance.localPlayerSlotIndex;
        CharacterData myChar = GameSessionManager.Instance.lobbyPlayerCharacters[localSlot];

        if (myChar == null && GameSessionManager.Instance.selectedCharacter == null) return;

        if (GameSessionManager.Instance.isMultiplayer)
        {
            bool isHost = NetworkManager.Instance == null || NetworkManager.Instance.isRoomHost;
            if (!isHost) return;
            if (!AreAllPlayersReadyAndRoomFull()) return;
            if (NetworkManager.Instance != null)
            {
                NetworkManager.Instance.BroadcastStartGameScene(gameSceneName);
            }
        }

        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);

        OnClickCloseInspectPanel();
        SceneManager.LoadScene(gameSceneName);
    }

    private void UpdateLobbyUI()
    {
        if (lobbyStatusText != null)
        {
            lobbyStatusText.text = "";
            lobbyStatusText.gameObject.SetActive(false);
        }

        if (readyButtonText != null)
        {
            LocalizationManager.EnsureFontSupportForText(readyButtonText);
            readyButtonText.text = isLocalPlayerReady
                ? LocalizationManager.Get("BTN_READY_CANCEL")
                : LocalizationManager.Get("BTN_READY");
        }

        if (GameSessionManager.Instance == null) return;

        int localSlot = GameSessionManager.Instance.localPlayerSlotIndex;
        CharacterData localChar = GameSessionManager.Instance.lobbyPlayerCharacters[localSlot];
        bool hasSelectedCharacter = (localChar != null || (confirmedCharacterIndex >= 0 && GameSessionManager.Instance.selectedCharacter != null));

        isLocalPlayerReady = GameSessionManager.Instance.GetPlayerReady(localSlot);

        if (readyButtonText != null)
        {
            readyButtonText.text = isLocalPlayerReady
                ? LocalizationManager.Get("BTN_READY_CANCEL")
                : LocalizationManager.Get("BTN_READY");
        }

        if (characterFrameButtons != null)
        {
            foreach (Button btn in characterFrameButtons)
            {
                if (btn != null) btn.interactable = !isLocalPlayerReady;
            }
        }

        if (readyButton != null) readyButton.interactable = hasSelectedCharacter;

        if (lobbyRoomCodeBar != null)
        {
            bool isHost = NetworkManager.Instance == null || NetworkManager.Instance.isRoomHost;
            lobbyRoomCodeBar.SetActive(GameSessionManager.Instance.isMultiplayer);
            if (openRoomSettingsInLobbyButton != null)
                openRoomSettingsInLobbyButton.gameObject.SetActive(isHost);

            if (GameSessionManager.Instance.isMultiplayer)
                UpdateRoomCodeUI();
        }

        RefreshPlayerSlotFramesAndPortraits();

        if (startGameButton != null)
        {
            if (!GameSessionManager.Instance.isMultiplayer)
            {
                startGameButton.gameObject.SetActive(true);
                startGameButton.interactable = hasSelectedCharacter;
            }
            else
            {
                bool isHost = NetworkManager.Instance == null || NetworkManager.Instance.isRoomHost;
                startGameButton.gameObject.SetActive(isHost);
                if (isHost)
                {
                    startGameButton.interactable = AreAllPlayersReadyAndRoomFull();
                }
            }
        }
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(MainMenuController))]
public class MainMenuControllerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        MainMenuController ctrl = (MainMenuController)target;
        EditorGUILayout.Space(15);
        GUI.backgroundColor = new Color(0.2f, 0.85f, 0.35f);
        if (GUILayout.Button("SAHNEYE GERÇEK UI PANELLERİNİ & ÇERÇEVELERİ KALICI OLUŞTUR / BAĞLA", GUILayout.Height(40)))
        {
            ctrl.BuildOrLinkPersistentSceneUI();
        }
        GUI.backgroundColor = Color.white;
    }
}
#endif