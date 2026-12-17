#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static LocalizationManager;

public class UIManager : MonoBehaviour
{
    [Header("Kişisel Mağaza Altını & Ortak Kasa (Jackpot)")]
    public TextMeshProUGUI personalGoldText;
    public TextMeshProUGUI sharedGoldText;

    [Header("Modern RPG Can Barı (Portre + Ghost Bar) & Aktif Buff İkonları")]
    public GameObject modernPlayerHudRoot;
    public Image hudPortraitImage;
    public Image hudGhostHealthFill;
    public Image hudMainHealthFill;
    public TextMeshProUGUI hudHealthValueText;
    public TextMeshProUGUI hudArmorBadgeText;
    public RectTransform hudBuffIconsContainer;

    private float ghostHealthDisplayRatio = 1f;
    private float ghostHealthHoldTimer = 0f;
    private float lastRecordedPlayerHp = -1f;

    private Sprite defaultMainHealthSprite;
    private Color defaultMainHealthColor = Color.white;
    private bool defaultMainHealthCaptured = false;
    private static bool isLocalPlayerPoisoned = false;
    private class BuffIconSlotUI
    {
        public GameObject rootObj;
        public Image iconImg;
        public Image borderImg;
        public TextMeshProUGUI levelText;
    }

    private readonly Dictionary<StoreUpgradeType, BuffIconSlotUI> activeBuffSlots = new Dictionary<StoreUpgradeType, BuffIconSlotUI>();
    private static readonly Dictionary<StoreUpgradeType, Sprite> proceduralBuffIcons = new Dictionary<StoreUpgradeType, Sprite>();
    private BuffIconSlotUI poisonDebuffSlot;
    private BuffIconSlotUI damageDebuffSlot;
    private static readonly StoreUpgradeType[] TrackedStoreUpgrades = new StoreUpgradeType[]
    {
        StoreUpgradeType.BonusProjectileCount,
        StoreUpgradeType.DamageMultiplier,
        StoreUpgradeType.AttackSpeedMultiplier,
        StoreUpgradeType.CriticalDamage,
        StoreUpgradeType.GoldMagnetRange,
        StoreUpgradeType.Armor,
        StoreUpgradeType.MaxHealthAndHeal,
        StoreUpgradeType.LifeSteal,
        StoreUpgradeType.MoveSpeed,
        StoreUpgradeType.ProjectileSize,
        StoreUpgradeType.JumpForce,
        StoreUpgradeType.Luck
    };

    [Header("Kişisel Can Göstergesi")]
    public Slider healthBar;
    public TextMeshProUGUI healthText;

    [Header("Oyun Sayacı")]
    public TextMeshProUGUI timerText;

    [Header("Üst Ekran Boss Can Barı (Sahnedeki Gerçek Objeler)")]
    public GameObject bossHealthBarContainer;
    public Slider bossHealthSlider;
    public TextMeshProUGUI bossNameText;
    public TextMeshProUGUI bossHealthValueText;

    [Header("TAB Modern Skor ve İstatistik Paneli (Sahnedeki Gerçek Objeler)")]
    public bool holdTabToShow = true;
    public GameObject tabStatsPanel;
    public Button tabCloseButton;

    [Header("TAB Sol Bölüm: 4 Gerçek Oyuncu Kartı (İsim + 2B Karakter Görseli + Kill)")]
    public GameObject[] tabPlayerSlotCards = new GameObject[4];
    public TextMeshProUGUI[] tabPlayerNameTexts = new TextMeshProUGUI[4];
    public Image[] tabPlayerPortraitImages = new Image[4];
    public TextMeshProUGUI[] tabPlayerKillTexts = new TextMeshProUGUI[4];

    [Header("TAB Sağ Bölüm: İstatistikler Başlığı ve Listesi")]
    public TextMeshProUGUI tabStatsHeaderTitleText;
    public TextMeshProUGUI tabPersonalStatsText;
    [HideInInspector] public TextMeshProUGUI tabPlayersScoreText;

    [Header("Jackpot Ekran Bildirimi")]
    public GameObject jackpotRewardPanel;
    public TextMeshProUGUI jackpotRewardText;
    private static float jackpotRewardTimer = 0f;
    private static UIManager uiInstance;

    private PlayerStats localPlayer;
    private bool isTabPanelOpen = false;
    private float nextTabRefreshTime = 0f;
    private int lastDisplayedBossWave = -1;
    private string lastDisplayedBossLang = "";
    private bool topRightGoldLayoutFixed = false;
    private readonly StringBuilder sbRight = new StringBuilder(1024);

    private static readonly Dictionary<string, Sprite> cachedPortraitSprites = new Dictionary<string, Sprite>();


    [Header("Co-op Canlandırma (Revive), Knockdown Sayaç Barı ve Spectator UI")]
    public float reviveInteractDistance = 3.2f;
    public GameObject reviveHudContainer;
    public TextMeshProUGUI revivePromptText;
    public Slider reviveProgressBar;
    public Image reviveBarFillImage;
    public TextMeshProUGUI reviveTimerText;
    public TextMeshProUGUI spectatorInfoText;

    [Header("Jackpot Ekran İçi Etkileşim ([E] Kolu Çek) ve Ödül Bildirimi UI")]
    public GameObject jackpotInteractPromptPanel;
    public TextMeshProUGUI jackpotInteractPromptText;
    public GameObject jackpotRewardBannerPanel;
    public TextMeshProUGUI jackpotRewardBannerText;
    private float jackpotRewardBannerTimer = 0f;
    private static UIManager instanceRef;

    [Header("Game Over (Oyun Sonu) Gerçek Paneli")]
    public GameObject gameOverModalPanel;
    public TextMeshProUGUI gameOverTitleText;
    public TextMeshProUGUI gameOverSummaryText;
    public Button playAgainButton;
    public Button returnToLobbyButton;

    private PlayerStats currentReviveTarget;
    private bool wasSendingRevivePacket = false;
    private bool isGameOverShown = false;

    [Header("ESC Oyun İçi Duraklatma (Pause), Onay Kutusu, Ayarlar ve Crosshair")]
    public GameObject pauseMenuModalPanel;
    public Button pauseResumeButton;
    public Button pauseSettingsButton;
    public Button pauseMainMenuButton;

    public GameObject confirmLeaveModalPanel;
    public Button confirmLeaveYesButton;
    public Button confirmLeaveNoButton;

    public GameObject inGameSettingsModalPanel;


    [Header("Sağ Üst Altınım & Ortak Kasa İkonları")]
    public Sprite personalGoldIconSprite;
    public Sprite sharedVaultIconSprite;
    public Image personalGoldHudIconImage;
    public Image sharedVaultHudIconImage;
    private GameObject personalGoldRowObj;
    private GameObject sharedVaultRowObj;

    [Header("Manuel Nişan Ekran Ortası Crosshair (Gerçek UI Objesi)")]
    public RectTransform crosshairRoot;
    public RectTransform[] crosshairTicks = new RectTransform[4];

    public static bool IsGamePausedOrModalOpen { get; private set; } = false;
    private bool isPauseMenuOpen = false;
    private static float crosshairRecoilBloom = 0f;

    [Header("Can Azaldığında Kalp Atışı Ekran Kızarması (Gerçek UI Objesi)")]
    public Image lowHealthVignetteImage;
    [Range(0.15f, 0.60f)] public float lowHealthThresholdRatio = 0.35f;
    private static Sprite cachedVignetteSprite;
    private static float damageTakenFlashAlpha = 0f;

    [Header("Boss Göstergeleri")]
    private static float bossGhostHealthDisplayRatio = 1f;
    private static float bossGhostHealthHoldTimer = 0f;
    private static float lastRecordedBossHp = -1f;


    [Header("Kombo / Katliam Sayacı (Kill Streak UI)")]
    public GameObject killStreakContainer;
    public TextMeshProUGUI killStreakTitleText;
    public Slider killStreakTimerBar;
    public Image killStreakBarFill;
    private float killStreakPunchScale = 1f;


    public static void SetLocalPlayerPoisoned(bool poisoned)
    {
        isLocalPlayerPoisoned = poisoned;
    }
    public static void NotifyManualShotFired()
    {
        crosshairRecoilBloom = 1f;
    }

    private void Awake()
    {
        instanceRef = this;
        uiInstance = this;
        IsGamePausedOrModalOpen = false;
        Time.timeScale = 1f;
        GameSettingsManager.Init();

        MetaProgressionManager.ResetMatchTracking();
        EnsureTopRightGoldFitsScreen();
        EnsureBossHealthBarExists();
        EnsureTabPanelExists();
        EnsureReviveAndGameOverUIExists();
        EnsurePauseSettingsAndCrosshairUIExists();
        EnsureJackpotUIExists();
        EnsureJackpotRewardUIExists();
        EnsureKillStreakUIExists();
        EnsureModernPlayerHudAndBuffsExists();

        if (tabCloseButton != null)
        {
            tabCloseButton.onClick.RemoveListener(CloseTabPanel);
            tabCloseButton.onClick.AddListener(CloseTabPanel);
        }
    }

    public static void TriggerDamageTakenFlash()
    {
        damageTakenFlashAlpha = 0.55f;
    }

    private void Start()
    {
        EnsureTopRightGoldFitsScreen();
        CleanupStrayPlaceholderTexts();
        FindLocalPlayer();
        EnsureBossHealthBarExists();
        EnsureTabPanelExists();
        EnsurePauseSettingsAndCrosshairUIExists();
        UIJuiceAnimator.AttachHoverJuiceToAllButtons(gameObject.scene);
        GameSettingsManager.ApplyAllSettings();

        if (bossHealthBarContainer != null)
            bossHealthBarContainer.SetActive(false);

        if (tabStatsPanel != null)
            tabStatsPanel.SetActive(false);

        if (pauseMenuModalPanel != null)
            pauseMenuModalPanel.SetActive(false);
        if (confirmLeaveModalPanel != null)
            confirmLeaveModalPanel.SetActive(false);
        if (inGameSettingsModalPanel != null)
            inGameSettingsModalPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
        IsGamePausedOrModalOpen = false;
    }

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += OnLanguageChangedRefresh;
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= OnLanguageChangedRefresh;
    }

    private void OnLanguageChangedRefresh()
    {
        RefreshCurrencyHUD();
        RefreshBossHealthBarHUD();
        RefreshTabPanelTexts();
    }

    private Canvas ResolveMainHudCanvas()
    {
        Canvas c = GetComponentInParent<Canvas>();
        if (c != null) return c.rootCanvas;

        if (personalGoldText != null && personalGoldText.canvas != null) return personalGoldText.canvas.rootCanvas;
        if (sharedGoldText != null && sharedGoldText.canvas != null) return sharedGoldText.canvas.rootCanvas;
        if (modernPlayerHudRoot != null)
        {
            c = modernPlayerHudRoot.GetComponentInParent<Canvas>();
            if (c != null) return c.rootCanvas;
        }
        if (timerText != null && timerText.canvas != null) return timerText.canvas.rootCanvas;

        Canvas[] allCanvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        foreach (Canvas candidate in allCanvases)
        {
            if (candidate != null && candidate.isRootCanvas && candidate.renderMode == RenderMode.ScreenSpaceOverlay)
                return candidate;
        }

        return FindFirstObjectByType<Canvas>();
    }

    private void EnsureTopRightGoldFitsScreen()
    {
        if (sharedGoldText == null && personalGoldText == null) return;

        ChaosChanceUIThemeInstaller installer = FindFirstObjectByType<ChaosChanceUIThemeInstaller>();
        if (installer != null)
        {
            if (personalGoldIconSprite == null && installer.personalGoldIcon != null)
                personalGoldIconSprite = installer.personalGoldIcon;
            if (sharedVaultIconSprite == null && installer.sharedVaultIcon != null)
                sharedVaultIconSprite = installer.sharedVaultIcon;
        }

        Canvas canvas = ResolveMainHudCanvas();
        if (canvas == null) return;

        Transform currencyRoot = canvas.transform.Find("TopRight_IconCurrencyHUD");
        if (currencyRoot == null)
        {
            GameObject rootObj = new GameObject("TopRight_IconCurrencyHUD", typeof(RectTransform));
            rootObj.transform.SetParent(canvas.transform, false);
            RectTransform rRT = rootObj.GetComponent<RectTransform>();
            rRT.anchorMin = new Vector2(1f, 1f);
            rRT.anchorMax = new Vector2(1f, 1f);
            rRT.pivot = new Vector2(1f, 1f);
            rRT.anchoredPosition = new Vector2(-24f, -18f);
            rRT.sizeDelta = new Vector2(260f, 104f);
            currencyRoot = rRT;

            personalGoldRowObj = CreateCurrencyIconRow(currencyRoot, "Row_PersonalGold", new Vector2(0f, -4f), new Color(1f, 0.88f, 0.28f, 1f), out personalGoldHudIconImage, out TextMeshProUGUI pValTxt);
            if (personalGoldText != null && personalGoldText != pValTxt) personalGoldText.gameObject.SetActive(false);
            personalGoldText = pValTxt;

            sharedVaultRowObj = CreateCurrencyIconRow(currencyRoot, "Row_SharedVaultGold", new Vector2(0f, -54f), new Color(0.48f, 0.94f, 1f, 1f), out sharedVaultHudIconImage, out TextMeshProUGUI sValTxt);
            if (sharedGoldText != null && sharedGoldText != sValTxt) sharedGoldText.gameObject.SetActive(false);
            sharedGoldText = sValTxt;
        }
        else
        {
            if (personalGoldRowObj == null) personalGoldRowObj = currencyRoot.Find("Row_PersonalGold")?.gameObject;
            if (sharedVaultRowObj == null) sharedVaultRowObj = currencyRoot.Find("Row_SharedVaultGold")?.gameObject;

            TextMeshProUGUI pVal = personalGoldRowObj != null ? personalGoldRowObj.transform.Find("CurrencyValueText")?.GetComponent<TextMeshProUGUI>() : null;
            TextMeshProUGUI sVal = sharedVaultRowObj != null ? sharedVaultRowObj.transform.Find("CurrencyValueText")?.GetComponent<TextMeshProUGUI>() : null;

            if (personalGoldRowObj != null)
            {
                personalGoldHudIconImage = personalGoldRowObj.transform.Find("CurrencyIcon")?.GetComponent<Image>();
                if (pVal != null)
                {
                    if (personalGoldText != null && personalGoldText != pVal && personalGoldText != sVal)
                        personalGoldText.gameObject.SetActive(false);
                    personalGoldText = pVal;
                    personalGoldText.gameObject.SetActive(true);
                }
            }
            if (sharedVaultRowObj != null)
            {
                sharedVaultHudIconImage = sharedVaultRowObj.transform.Find("CurrencyIcon")?.GetComponent<Image>();
                if (sVal != null)
                {
                    if (sharedGoldText != null && sharedGoldText != sVal && sharedGoldText != pVal)
                        sharedGoldText.gameObject.SetActive(false);
                    sharedGoldText = sVal;
                    sharedGoldText.gameObject.SetActive(true);
                }
            }
        }

        if (personalGoldHudIconImage != null)
        {
            personalGoldHudIconImage.sprite = personalGoldIconSprite != null ? personalGoldIconSprite : GetOrCreateProceduralBuffSprite(StoreUpgradeType.Luck);
            personalGoldHudIconImage.color = personalGoldIconSprite != null ? Color.white : new Color(1f, 0.85f, 0.2f, 1f);
        }
        if (sharedVaultHudIconImage != null)
        {
            sharedVaultHudIconImage.sprite = sharedVaultIconSprite != null ? sharedVaultIconSprite : GetOrCreateProceduralBuffSprite(StoreUpgradeType.Armor);
            sharedVaultHudIconImage.color = sharedVaultIconSprite != null ? Color.white : new Color(0.35f, 0.9f, 1f, 1f);
        }

        topRightGoldLayoutFixed = true;
    }

    private GameObject CreateCurrencyIconRow(Transform parent, string rowName, Vector2 anchoredPos, Color textColor, out Image iconImg, out TextMeshProUGUI valueTmp)
    {
        GameObject rowObj = new GameObject(rowName, typeof(RectTransform));
        rowObj.transform.SetParent(parent, false);
        RectTransform rt = rowObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(240f, 46f);

        GameObject icObj = new GameObject("CurrencyIcon", typeof(RectTransform), typeof(Image));
        icObj.transform.SetParent(rowObj.transform, false);
        RectTransform icRT = icObj.GetComponent<RectTransform>();
        icRT.anchorMin = new Vector2(1f, 0.5f);
        icRT.anchorMax = new Vector2(1f, 0.5f);
        icRT.pivot = new Vector2(1f, 0.5f);
        icRT.anchoredPosition = new Vector2(-118f, 0f);
        icRT.sizeDelta = new Vector2(44f, 44f);
        iconImg = icObj.GetComponent<Image>();
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        GameObject txtObj = new GameObject("CurrencyValueText", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(rowObj.transform, false);
        RectTransform txtRT = txtObj.GetComponent<RectTransform>();
        txtRT.anchorMin = new Vector2(1f, 0f);
        txtRT.anchorMax = new Vector2(1f, 1f);
        txtRT.pivot = new Vector2(1f, 0.5f);
        txtRT.anchoredPosition = new Vector2(0f, 0f);
        txtRT.sizeDelta = new Vector2(110f, 44f);

        // HATA BURADAYDI: AddComponent yerine GetComponent kullanıyoruz (Çünkü yukarıda zaten typeof ile eklendi!)
        valueTmp = txtObj.GetComponent<TextMeshProUGUI>();
        if (valueTmp == null) valueTmp = txtObj.AddComponent<TextMeshProUGUI>();

        LocalizationManager.EnsureFontSupportForText(valueTmp);
        valueTmp.fontSize = 26f;
        valueTmp.fontStyle = FontStyles.Bold;
        valueTmp.alignment = TextAlignmentOptions.MidlineLeft;
        valueTmp.color = textColor;
        valueTmp.textWrappingMode = TextWrappingModes.NoWrap;
        valueTmp.raycastTarget = false;

        return rowObj;
    }

    public void CloseTabPanel()
    {
        isTabPanelOpen = false;
        if (tabStatsPanel != null)
            tabStatsPanel.SetActive(false);
    }

    private void CleanupStrayPlaceholderTexts()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        TextMeshProUGUI[] allTexts = canvas.GetComponentsInChildren<TextMeshProUGUI>(true);
        foreach (TextMeshProUGUI t in allTexts)
        {
            if (t == null || t == sharedGoldText || t == personalGoldText ||
                t == healthText || t == timerText || t == bossNameText || t == bossHealthValueText)
                continue;

            if (t.text != null && t.text.Trim() == "New Text")
            {
                if (MarketSafeZone.ActiveZones.Count > 0 && MarketSafeZone.ActiveZones[0].safeZoneTimerText == null)
                {
                    MarketSafeZone.ActiveZones[0].safeZoneTimerText = t;
                }
                t.text = "";
                t.gameObject.SetActive(false);
            }
        }
    }

    private void FindLocalPlayer()
    {
        if (GameManager.Instance != null && PlayerStats.ActivePlayers.Count > 1)
        {
            int activeSlot = GameManager.Instance.activeLocalPlayerSlot;
            for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
            {
                PlayerStats p = PlayerStats.ActivePlayers[i];
                if (p != null && p.playerSlotIndex == activeSlot && p.isLocalPlayer)
                {
                    localPlayer = p;
                    return;
                }
            }
        }

        for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
        {
            PlayerStats p = PlayerStats.ActivePlayers[i];
            if (p != null && p.isLocalPlayer)
            {
                localPlayer = p;
                return;
            }
        }

        if (PlayerStats.ActivePlayers.Count > 0)
        {
            localPlayer = PlayerStats.ActivePlayers[0];
        }
    }

    private void Update()
    {
        if (localPlayer == null || !localPlayer.isLocalPlayer)
        {
            FindLocalPlayer();
        }

        HandleEscapePauseMenuAndCrosshair();

        RefreshCurrencyHUD();
        RefreshBossHealthBarHUD();
        UpdateKillStreakHUD();

        if (localPlayer != null && healthBar != null)
        {
            healthBar.maxValue = localPlayer.maxHealth;
            healthBar.value = localPlayer.currentHealth;

            if (healthText != null)
            {
                healthText.text = Mathf.CeilToInt(localPlayer.currentHealth).ToString() + " / " + Mathf.CeilToInt(localPlayer.maxHealth).ToString();
            }
        }

        UpdateModernPlayerHudAndBuffs();

        if (GameManager.Instance != null && timerText != null)
        {
            int minutes = Mathf.FloorToInt(GameManager.Instance.survivalTime / 60f);
            int seconds = Mathf.FloorToInt(GameManager.Instance.survivalTime % 60f);
            timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
        }

        if (!isPauseMenuOpen)
        {
            HandleTabPanelInputAndRefresh();
            HandleCoopReviveAndSpectatorLogic();
        }

        // JACKPOT UI TIMER KONTROLÜ
        if (jackpotRewardTimer > 0f)
        {
            jackpotRewardTimer -= Time.unscaledDeltaTime;
            if (jackpotRewardTimer <= 0f && jackpotRewardPanel != null)
            {
                jackpotRewardPanel.SetActive(false);
            }
        }

        CheckAndHandleGameOverState();
        UpdateLowHealthHeartbeatVignette();

        if (jackpotRewardBannerTimer > 0f)
        {
            jackpotRewardBannerTimer -= Time.unscaledDeltaTime;
            if (jackpotRewardBannerTimer <= 0f && jackpotRewardBannerPanel != null)
            {
                jackpotRewardBannerPanel.SetActive(false);
            }
        }
    }
    private void LateUpdate()
    {
        if (hudMainHealthFill == null || localPlayer == null) return;

        MushroomEffectHandler fx = localPlayer.GetComponent<MushroomEffectHandler>();
        bool poisoned = isLocalPlayerPoisoned || (fx != null && fx.IsPoisoned);

        if (poisoned)
        {
            hudMainHealthFill.sprite = ChaosChanceUIThemeInstaller.GetOrCreateBeveledBarFillSprite();
            hudMainHealthFill.color = new Color(0.12f, 0.52f, 0.18f, 1f); // Koyu zehir yeşili
        }
    }
    private void HandleEscapePauseMenuAndCrosshair()
    {
        if (!isGameOverShown && Input.GetKeyDown(KeyCode.Escape))
        {
            if (inGameSettingsModalPanel != null && inGameSettingsModalPanel.activeSelf)
            {
                CloseInGameSettingsToPauseMenu();
            }
            else if (confirmLeaveModalPanel != null && confirmLeaveModalPanel.activeSelf)
            {
                OnClickCancelLeaveToMainMenu();
            }
            else
            {
                SetPauseMenuOpen(!isPauseMenuOpen);
            }
        }

        IsGamePausedOrModalOpen = isPauseMenuOpen || isGameOverShown;

        if (crosshairRoot != null)
        {
            bool shouldShowCrosshair = GameSettingsManager.IsManualAim &&
                                       !IsGamePausedOrModalOpen &&
                                       !isTabPanelOpen &&
                                       localPlayer != null &&
                                       !localPlayer.IsIncapacitated &&
                                       !localPlayer.isInSafeZone;

            if (crosshairRoot.gameObject.activeSelf != shouldShowCrosshair)
                crosshairRoot.gameObject.SetActive(shouldShowCrosshair);

            if (shouldShowCrosshair)
            {
                // SENİN SAHNEDE AYARLADIĞIN KONUM VE SCALE DEĞERİNE ASLA DOKUNMAZ!
                // Sadece ateş edildiğinde iç çentiklerin (ticks) geri tepme açılmasını (bloom) uygular.
                crosshairRecoilBloom = Mathf.MoveTowards(crosshairRecoilBloom, 0f, Time.unscaledDeltaTime * 5.5f);
                float spread = 9f + (crosshairRecoilBloom * 7f);

                if (crosshairTicks != null && crosshairTicks.Length == 4)
                {
                    if (crosshairTicks[0] != null) crosshairTicks[0].anchoredPosition = new Vector2(0f, spread);
                    if (crosshairTicks[1] != null) crosshairTicks[1].anchoredPosition = new Vector2(0f, -spread);
                    if (crosshairTicks[2] != null) crosshairTicks[2].anchoredPosition = new Vector2(-spread, 0f);
                    if (crosshairTicks[3] != null) crosshairTicks[3].anchoredPosition = new Vector2(spread, 0f);
                }
            }
        }
    }

    public void SetPauseMenuOpen(bool open)
    {
        EnsurePauseSettingsAndCrosshairUIExists();
        isPauseMenuOpen = open;
        IsGamePausedOrModalOpen = isPauseMenuOpen || isGameOverShown;

        if (isPauseMenuOpen)
        {
            CloseTabPanel();
            if (pauseMenuModalPanel != null) pauseMenuModalPanel.SetActive(true);
            if (confirmLeaveModalPanel != null) confirmLeaveModalPanel.SetActive(false);
            if (inGameSettingsModalPanel != null) inGameSettingsModalPanel.SetActive(false);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            // Tek oyunculuda zamanı durdur, Online Co-op'ta arka planda devam ettir
            bool isMultiplayer = GameSessionManager.Instance != null && GameSessionManager.Instance.isMultiplayer;
            Time.timeScale = isMultiplayer ? 1f : 0f;
        }
        else
        {
            if (pauseMenuModalPanel != null) pauseMenuModalPanel.SetActive(false);
            if (confirmLeaveModalPanel != null) confirmLeaveModalPanel.SetActive(false);
            if (inGameSettingsModalPanel != null) inGameSettingsModalPanel.SetActive(false);

            Time.timeScale = 1f;
            if (!isGameOverShown)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
    }

    public void OnClickResumeGame() => SetPauseMenuOpen(false);

    public void OnClickOpenInGameSettings()
    {
        EnsurePauseSettingsAndCrosshairUIExists();
        if (pauseMenuModalPanel != null) pauseMenuModalPanel.SetActive(false);
        if (confirmLeaveModalPanel != null) confirmLeaveModalPanel.SetActive(false);
        if (inGameSettingsModalPanel != null)
        {
            inGameSettingsModalPanel.SetActive(true);
            // Oyun içi ayarlarda DİL SEÇENEĞİ YOK (includeLanguageRow = false)
            GameSettingsManager.BuildOrUpdateSettingsPanelUI(inGameSettingsModalPanel, false, CloseInGameSettingsToPauseMenu);
        }
    }

    public void CloseInGameSettingsToPauseMenu()
    {
        if (inGameSettingsModalPanel != null) inGameSettingsModalPanel.SetActive(false);
        if (pauseMenuModalPanel != null) pauseMenuModalPanel.SetActive(true);
    }

    public void OnClickAskLeaveToMainMenu()
    {
        EnsurePauseSettingsAndCrosshairUIExists();
        if (confirmLeaveModalPanel != null)
            confirmLeaveModalPanel.SetActive(true);
    }

    public void OnClickCancelLeaveToMainMenu()
    {
        if (confirmLeaveModalPanel != null)
            confirmLeaveModalPanel.SetActive(false);
    }

    public void OnClickConfirmLeaveToMainMenu()
    {
        Time.timeScale = 1f;
        IsGamePausedOrModalOpen = false;
        OnClickReturnToLobby();
    }

    private void EnsureBossHealthBarExists()
    {
        // 1. Her zaman gerçek 2B Ekran (HUD) Canvas'ını bul (Jackpot'un 3D WorldCanvas'ını asla seçme!)
        Canvas canvas = null;
        if (modernPlayerHudRoot != null) canvas = modernPlayerHudRoot.GetComponentInParent<Canvas>();
        if (canvas == null && timerText != null) canvas = timerText.canvas;
        if (canvas == null && personalGoldText != null) canvas = personalGoldText.canvas;
        if (canvas == null) canvas = GetComponentInParent<Canvas>();

        if (canvas == null || canvas.renderMode == RenderMode.WorldSpace)
        {
            Canvas[] allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allCanvases.Length; i++)
            {
                Canvas c = allCanvases[i];
                if (c != null && c.isRootCanvas && c.renderMode != RenderMode.WorldSpace && !c.name.Contains("Jackpot"))
                {
                    canvas = c;
                    break;
                }
            }
        }

        if (canvas == null) return;

        // Zaten doğru HUD Canvas altında ve yeni yapıda kuruluysa dokunma
        if (bossHealthBarContainer != null &&
            bossHealthBarContainer.transform.parent == canvas.transform &&
            bossHealthBarContainer.transform.Find("InnerDarkSlateBg/HealthBarTrack/MainHealthFill") != null &&
            bossHealthBarContainer.transform.Find("PortraitFrame/PortraitMask/PortraitImage") != null &&
            bossHealthBarContainer.transform.Find("PortraitFrame/FrameRimOverlay") == null)
        {
            return;
        }

        // Sahnede eskiden kalma veya yanlış Canvas'a gitmiş BossHealthBar_Container objelerini temizle
        if (bossHealthBarContainer != null)
        {
            bossHealthBarContainer.name = "Old_BossBar_Destroyed";
            bossHealthBarContainer.SetActive(false);
            if (Application.isPlaying) Destroy(bossHealthBarContainer);
            else DestroyImmediate(bossHealthBarContainer);
            bossHealthBarContainer = null;
        }

        for (int i = canvas.transform.childCount - 1; i >= 0; i--)
        {
            Transform ch = canvas.transform.GetChild(i);
            if (ch != null && ch.name == "BossHealthBar_Container")
            {
                ch.name = "Old_BossBar_Destroyed";
                ch.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(ch.gameObject);
                else DestroyImmediate(ch.gameObject);
            }
        }

        ChaosChanceUIThemeInstaller theme = FindFirstObjectByType<ChaosChanceUIThemeInstaller>();

        Sprite plaqueSpr = theme != null ? theme.optionRowBar : null;
        Sprite frameSpr = theme != null ? (theme.portraitFrameNormal != null ? theme.portraitFrameNormal : theme.portraitFrameReady) : null;
        Sprite trackSpr = theme != null ? (theme.customHealthBarTrack != null ? theme.customHealthBarTrack : theme.sliderTrackEmpty) : null;
        Sprite fillSpr = theme != null ? theme.customHealthBarFill : null;

        if (modernPlayerHudRoot != null)
        {
            if (plaqueSpr == null) plaqueSpr = modernPlayerHudRoot.transform.Find("InnerDarkSlateBg")?.GetComponent<Image>()?.sprite;
            if (frameSpr == null) frameSpr = modernPlayerHudRoot.transform.Find("InnerDarkSlateBg/PortraitFrame")?.GetComponent<Image>()?.sprite;
            if (trackSpr == null) trackSpr = modernPlayerHudRoot.transform.Find("InnerDarkSlateBg/HealthBarTrack")?.GetComponent<Image>()?.sprite;
            if (fillSpr == null && hudMainHealthFill != null) fillSpr = hudMainHealthFill.sprite;
        }

        bossHealthBarContainer = new GameObject("BossHealthBar_Container", typeof(RectTransform));
        bossHealthBarContainer.transform.SetParent(canvas.transform, false);

        RectTransform rootRT = bossHealthBarContainer.GetComponent<RectTransform>();
        rootRT.localScale = Vector3.one;
        rootRT.localRotation = Quaternion.identity;
        rootRT.anchorMin = new Vector2(0.5f, 1f);
        rootRT.anchorMax = new Vector2(0.5f, 1f);
        rootRT.pivot = new Vector2(0.5f, 1f);
        rootRT.anchoredPosition3D = new Vector3(0f, -22f, 0f);
        rootRT.sizeDelta = new Vector2(420f, 82f);

        // 1. ARKA PLAN TAŞ PLAKA
        GameObject innerBgObj = new GameObject("InnerDarkSlateBg", typeof(RectTransform), typeof(Image));
        innerBgObj.transform.SetParent(bossHealthBarContainer.transform, false);
        RectTransform innerRT = innerBgObj.GetComponent<RectTransform>();
        innerRT.anchorMin = new Vector2(0f, 0.08f);
        innerRT.anchorMax = new Vector2(1f, 0.92f);
        innerRT.offsetMin = new Vector2(26f, 0f);
        innerRT.offsetMax = Vector2.zero;

        Image innerBg = innerBgObj.GetComponent<Image>();
        innerBg.raycastTarget = false;
        if (plaqueSpr != null)
        {
            innerBg.sprite = plaqueSpr;
            innerBg.color = Color.white;
        }
        else innerBg.color = new Color(0.07f, 0.09f, 0.14f, 0.96f);

        // 2. CAN BARI YUVASI
        GameObject barTrackObj = new GameObject("HealthBarTrack", typeof(RectTransform), typeof(Image));
        barTrackObj.transform.SetParent(innerBgObj.transform, false);
        RectTransform btRT = barTrackObj.GetComponent<RectTransform>();
        btRT.anchorMin = new Vector2(0f, 0.20f);
        btRT.anchorMax = new Vector2(1f, 0.80f);
        btRT.offsetMin = new Vector2(58f, 0f);
        btRT.offsetMax = new Vector2(-14f, 0f);

        Image btBg = barTrackObj.GetComponent<Image>();
        btBg.raycastTarget = false;
        if (trackSpr != null)
        {
            btBg.sprite = trackSpr;
            btBg.color = Color.white;
        }
        else btBg.color = new Color(0.04f, 0.05f, 0.08f, 1f);

        // 3. BEYAZ HAYALET BAR
        GameObject ghostObj = new GameObject("GhostDamageFill", typeof(RectTransform), typeof(Image));
        ghostObj.transform.SetParent(barTrackObj.transform, false);
        RectTransform ghRT = ghostObj.GetComponent<RectTransform>();
        ghRT.anchorMin = Vector2.zero;
        ghRT.anchorMax = Vector2.one;
        ghRT.offsetMin = new Vector2(3f, 3f);
        ghRT.offsetMax = new Vector2(-3f, -3f);

        Image ghostFill = ghostObj.GetComponent<Image>();
        ghostFill.sprite = ChaosChanceUIThemeInstaller.GetOrCreateBeveledBarFillSprite();
        ghostFill.type = Image.Type.Filled;
        ghostFill.fillMethod = Image.FillMethod.Horizontal;
        ghostFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        ghostFill.color = new Color(1f, 1f, 1f, 0.96f);
        ghostFill.raycastTarget = false;

        // 4. ANA KIRMIZI CAN BARI
        GameObject mainFillObj = new GameObject("MainHealthFill", typeof(RectTransform), typeof(Image));
        mainFillObj.transform.SetParent(barTrackObj.transform, false);
        RectTransform mfRT = mainFillObj.GetComponent<RectTransform>();
        mfRT.anchorMin = Vector2.zero;
        mfRT.anchorMax = Vector2.one;
        mfRT.offsetMin = new Vector2(3f, 3f);
        mfRT.offsetMax = new Vector2(-3f, -3f);

        Image mainFill = mainFillObj.GetComponent<Image>();
        mainFill.sprite = fillSpr != null ? fillSpr : ChaosChanceUIThemeInstaller.GetOrCreateBeveledBarFillSprite();
        mainFill.type = Image.Type.Filled;
        mainFill.fillMethod = Image.FillMethod.Horizontal;
        mainFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        mainFill.color = fillSpr != null ? Color.white : new Color(0.92f, 0.18f, 0.22f, 1f);
        mainFill.raycastTarget = false;

        // 5. CAN DEĞERİ YAZISI
        GameObject valObj = new GameObject("BossHealthValueText", typeof(RectTransform), typeof(TextMeshProUGUI));
        valObj.transform.SetParent(barTrackObj.transform, false);
        RectTransform vRT = valObj.GetComponent<RectTransform>();
        vRT.anchorMin = Vector2.zero;
        vRT.anchorMax = Vector2.one;
        vRT.offsetMin = Vector2.zero;
        vRT.offsetMax = Vector2.zero;

        bossHealthValueText = valObj.GetComponent<TextMeshProUGUI>();
        LocalizationManager.EnsureFontSupportForText(bossHealthValueText);
        bossHealthValueText.fontSize = 16.5f;
        bossHealthValueText.fontStyle = FontStyles.Bold;
        bossHealthValueText.alignment = TextAlignmentOptions.Center;
        bossHealthValueText.color = Color.white;
        bossHealthValueText.raycastTarget = false;

        // 6. SOL PORTRE ÇERÇEVESİ
        GameObject portFrameObj = new GameObject("PortraitFrame", typeof(RectTransform), typeof(Image));
        portFrameObj.transform.SetParent(bossHealthBarContainer.transform, false);
        RectTransform pfRT = portFrameObj.GetComponent<RectTransform>();
        pfRT.anchorMin = new Vector2(0f, 0.5f);
        pfRT.anchorMax = new Vector2(0f, 0.5f);
        pfRT.pivot = new Vector2(0f, 0.5f);
        pfRT.anchoredPosition = new Vector2(0f, 0f);
        pfRT.sizeDelta = new Vector2(78f, 78f);

        Image pfBg = portFrameObj.GetComponent<Image>();
        pfBg.raycastTarget = false;
        if (frameSpr != null)
        {
            pfBg.sprite = frameSpr;
            pfBg.color = Color.white;
        }
        else pfBg.color = new Color(0.12f, 0.16f, 0.23f, 1f);

        GameObject maskObj = new GameObject("PortraitMask", typeof(RectTransform), typeof(RectMask2D));
        maskObj.transform.SetParent(portFrameObj.transform, false);
        RectTransform mRT = maskObj.GetComponent<RectTransform>();
        mRT.anchorMin = new Vector2(0.195f, 0.195f);
        mRT.anchorMax = new Vector2(0.805f, 0.805f);
        mRT.offsetMin = Vector2.zero;
        mRT.offsetMax = Vector2.zero;

        GameObject portImgObj = new GameObject("PortraitImage", typeof(RectTransform), typeof(Image));
        portImgObj.transform.SetParent(maskObj.transform, false);
        RectTransform piRT = portImgObj.GetComponent<RectTransform>();
        piRT.anchorMin = Vector2.zero;
        piRT.anchorMax = Vector2.one;
        piRT.offsetMin = Vector2.zero;
        piRT.offsetMax = Vector2.zero;

        Image pImg = portImgObj.GetComponent<Image>();
        pImg.preserveAspect = true;
        pImg.color = Color.white;
        pImg.raycastTarget = false;

        bossHealthBarContainer.SetActive(false);
    }

    private void RefreshCurrencyHUD()
    {
        if (!topRightGoldLayoutFixed || personalGoldRowObj == null)
            EnsureTopRightGoldFitsScreen();

        int myPersonalGold = localPlayer != null ? localPlayer.personalGold : 0;

        if (personalGoldHudIconImage != null && personalGoldIconSprite != null)
            personalGoldHudIconImage.sprite = personalGoldIconSprite;

        if (personalGoldText != null)
        {
            LocalizationManager.EnsureFontSupportForText(personalGoldText);
            personalGoldText.text = myPersonalGold.ToString();
        }

        // Hem Singleplayer hem Multiplayer'da Ortak Kasa satırını (İkon + Sayı) her zaman göster!
        if (sharedVaultRowObj != null && !sharedVaultRowObj.activeSelf)
        {
            sharedVaultRowObj.SetActive(true);
        }

        if (sharedGoldText != null)
        {
            if (sharedVaultHudIconImage != null && sharedVaultIconSprite != null)
                sharedVaultHudIconImage.sprite = sharedVaultIconSprite;

            int jackpotSharedGold = GameManager.Instance != null ? GameManager.Instance.sharedGold : 0;
            LocalizationManager.EnsureFontSupportForText(sharedGoldText);
            sharedGoldText.text = jackpotSharedGold.ToString();
        }
    }

    private void HandleTabPanelInputAndRefresh()
    {
        if (holdTabToShow)
        {
            isTabPanelOpen = Input.GetKey(KeyCode.Tab);
        }
        else if (Input.GetKeyDown(KeyCode.Tab))
        {
            isTabPanelOpen = !isTabPanelOpen;
        }

        if (tabStatsPanel == null)
            EnsureTabPanelExists();

        if (tabStatsPanel != null && tabStatsPanel.activeSelf != isTabPanelOpen)
        {
            tabStatsPanel.SetActive(isTabPanelOpen);
            if (isTabPanelOpen) RefreshTabPanelTexts();
        }

        if (isTabPanelOpen && Time.unscaledTime >= nextTabRefreshTime)
        {
            RefreshTabPanelTexts();
            nextTabRefreshTime = Time.unscaledTime + 0.15f;
        }
    }

    private void RefreshTabPanelTexts()
    {
        if (!isTabPanelOpen && (tabStatsPanel == null || !tabStatsPanel.activeSelf)) return;

        RefreshLeftPlayerCards();

        if (tabStatsHeaderTitleText != null)
        {
            LocalizationManager.EnsureFontSupportForText(tabStatsHeaderTitleText);
            tabStatsHeaderTitleText.text = LocalizationManager.Get("TAB_STATS_TITLE");
        }

        if (tabPersonalStatsText != null && localPlayer != null)
        {
            LocalizationManager.EnsureFontSupportForText(tabPersonalStatsText);

            Weapon w = localPlayer.GetComponentInChildren<Weapon>(true);
            int baseProj = w != null ? w.baseProjectileCount : 1;
            int totalProjCount = baseProj + localPlayer.bonusProjectileCount;

            float baseSpd = Mathf.Max(1f, localPlayer.baseMoveSpeedRef);
            float moveSpeedMult = localPlayer.moveSpeed / baseSpd;

            float baseJmp = Mathf.Max(1f, localPlayer.baseJumpForceRef);
            float jumpMult = localPlayer.jumpForce / baseJmp;

            float armorMitigationPct = localPlayer.CalculateMitigation() * 100f;
            float atkSpeedPct = localPlayer.attackSpeedMultiplier * 100f;
            float projSizePct = localPlayer.projectileSizeMultiplier * 100f;
            float goldGainPct = localPlayer.goldGainMultiplier * 100f;
            float eliteDmgPct = localPlayer.eliteDamageMultiplier * 100f;
            float magnetMeters = 5.5f + localPlayer.bonusGoldMagnetRange;
            float critChancePct = localPlayer.critChance;
            float critDmgPct = localPlayer.critDamageMultiplier * 100f;
            float currentFireCd = w != null ? w.GetCurrentFireCooldown() : 2f;

            int lvHealth = GetPlayerSkillLevel(localPlayer, StoreUpgradeType.MaxHealthAndHeal);
            int lvProjCount = GetPlayerSkillLevel(localPlayer, StoreUpgradeType.BonusProjectileCount);
            int lvDamage = GetPlayerSkillLevel(localPlayer, StoreUpgradeType.DamageMultiplier);
            int lvAtkSpeed = GetPlayerSkillLevel(localPlayer, StoreUpgradeType.AttackSpeedMultiplier);
            int lvArmor = GetPlayerSkillLevel(localPlayer, StoreUpgradeType.Armor);
            int lvLifeSteal = GetPlayerSkillLevel(localPlayer, StoreUpgradeType.LifeSteal);
            int lvMoveSpeed = GetPlayerSkillLevel(localPlayer, StoreUpgradeType.MoveSpeed);
            int lvProjSize = GetPlayerSkillLevel(localPlayer, StoreUpgradeType.ProjectileSize);
            int lvJump = GetPlayerSkillLevel(localPlayer, StoreUpgradeType.JumpForce);
            int lvLuck = GetPlayerSkillLevel(localPlayer, StoreUpgradeType.Luck);
            int lvMagnet = GetPlayerSkillLevel(localPlayer, StoreUpgradeType.GoldMagnetRange);
            int lvCritDmg = GetPlayerSkillLevel(localPlayer, StoreUpgradeType.CriticalDamage);

            float healBonusVal = lvProjCount > 0 ? (30f + (lvProjCount - 1) * 15f) : 0f;

            sbRight.Clear();
            if (tabStatsHeaderTitleText == null)
            {
                sbRight.AppendLine($"<size=118%><b><color=#7CE8FF>{LocalizationManager.Get("TAB_STATS_TITLE")}</color></b></size>");
                sbRight.AppendLine("<color=#445566>------------------------------------------------------------</color>");
            }

            sbRight.AppendLine($"• <b>{LocalizationManager.Get("TAB_STAT_MAXHP")}:</b> <color=#6BFF8E>{Mathf.CeilToInt(localPlayer.currentHealth)} / {Mathf.CeilToInt(localPlayer.maxHealth)}</color>  <color=#8FA8BE>[Lv.{lvHealth}]</color>");
            sbRight.AppendLine($"• <b>{LocalizationManager.Get("TAB_STAT_HEAL_ON_BUY")}:</b> <color=#6BFF8E>+{healBonusVal:0}</color>  <color=#8FA8BE>[Lv.{lvProjCount}]</color>");
            sbRight.AppendLine($"• <b>{LocalizationManager.Get("TAB_STAT_LIFESTEAL")}:</b> <color=#6BFF8E>%{localPlayer.lifeStealPercent:0.#}</color>  <color=#8FA8BE>[Lv.{lvLifeSteal}]</color>");
            sbRight.AppendLine($"• <b>{LocalizationManager.Get("TAB_STAT_ARMOR")}:</b> <color=#6BFF8E>%{armorMitigationPct:0.#}</color> <size=85%>({localPlayer.armor:0} {LocalizationManager.Get("TAB_STAT_ARMOR_UNIT")})</size>  <color=#8FA8BE>[Lv.{lvArmor}]</color>");
            sbRight.AppendLine($"• <b>{LocalizationManager.Get("TAB_STAT_DMG_MULT")}:</b> <color=#FFE047>x{localPlayer.damageMultiplier:0.00}</color>  <color=#8FA8BE>[Lv.{lvDamage}]</color>");
            sbRight.AppendLine($"• <b>{LocalizationManager.Get("TAB_STAT_CRIT_CHANCE")}:</b> <color=#FFE047>%{critChancePct:0.#}</color>  <color=#8FA8BE>[Lv.{lvMagnet}]</color>");
            sbRight.AppendLine($"• <b>{LocalizationManager.Get("TAB_STAT_CRIT_DMG")}:</b> <color=#FFE047>%{critDmgPct:0}</color> | <color=#7CE8FF>{currentFireCd:0.00}s</color>  <color=#8FA8BE>[Lv.{lvCritDmg}]</color>");
            sbRight.AppendLine($"• <b>{LocalizationManager.Get("TAB_STAT_ATK_SPEED")}:</b> <color=#FFE047>%{atkSpeedPct:0}</color>  <color=#8FA8BE>[Lv.{lvAtkSpeed}]</color>");
            sbRight.AppendLine($"• <b>{LocalizationManager.Get("TAB_STAT_PROJ_COUNT")}:</b> <color=#FFE047>{totalProjCount}</color>  <color=#8FA8BE>[Lv.{lvProjCount}]</color>");
            sbRight.AppendLine($"• <b>{LocalizationManager.Get("TAB_STAT_MOVE_SPEED")}:</b> <color=#7CE8FF>x{moveSpeedMult:0.00}</color>  <color=#8FA8BE>[Lv.{lvMoveSpeed}]</color>");
            sbRight.AppendLine($"• <b>{LocalizationManager.Get("TAB_STAT_PROJ_SIZE_SPD")}:</b> <color=#7CE8FF>%{projSizePct:0}</color> | <color=#7CE8FF>x{localPlayer.projectileSpeedMultiplier:0.00}</color>  <color=#8FA8BE>[Lv.{lvProjSize}]</color>");
            sbRight.AppendLine($"• <b>{LocalizationManager.Get("TAB_STAT_JUMP_RICOCHET")}:</b> <color=#7CE8FF>x{jumpMult:0.00}</color> | <color=#6BFF8E>{localPlayer.GetTotalRicochetBounces()} {LocalizationManager.Get("TAB_STAT_BOUNCE_UNIT")}</color>  <color=#8FA8BE>[Lv.{lvJump}]</color>");
            sbRight.AppendLine($"• <b>{LocalizationManager.Get("TAB_STAT_LUCK_AIRJUMP")}:</b> <color=#FFE047>%{localPlayer.luck:0}</color> | <color=#6BFF8E>+{localPlayer.bonusAirJumps}</color>  <color=#8FA8BE>[Lv.{lvLuck}]</color>");
            sbRight.AppendLine($"• <b>{LocalizationManager.Get("TAB_STAT_MAGNET")}:</b> <color=#FFE047>{magnetMeters:0.0} m</color>  <color=#8FA8BE>[Lv.{lvMagnet}]</color>");
            sbRight.AppendLine($"• <b>{LocalizationManager.Get("TAB_STAT_GOLD_ELITE")}:</b> <color=#6BFF8E>%{goldGainPct:0}</color> | <color=#FFB84D>%{eliteDmgPct:0}</color>");

            tabPersonalStatsText.text = sbRight.ToString();
        }
    }

    private void RefreshLeftPlayerCards()
    {
        if (tabPlayerSlotCards == null || tabPlayerSlotCards.Length < 4) return;

        List<PlayerStats> orderedPlayers = new List<PlayerStats>();
        if (localPlayer != null) orderedPlayers.Add(localPlayer);

        for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
        {
            PlayerStats p = PlayerStats.ActivePlayers[i];
            if (p != null && p != localPlayer && !orderedPlayers.Contains(p))
            {
                orderedPlayers.Add(p);
            }
        }

        for (int i = 0; i < 4; i++)
        {
            if (tabPlayerSlotCards[i] == null) continue;

            bool hasPlayer = i < orderedPlayers.Count && orderedPlayers[i] != null;
            tabPlayerSlotCards[i].SetActive(hasPlayer);
            if (!hasPlayer) continue;

            PlayerStats p = orderedPlayers[i];
            string pName = !string.IsNullOrEmpty(p.playerDisplayName) ? p.playerDisplayName : $"Player {p.playerSlotIndex + 1}";
            string youBadge = (p == localPlayer) ? $" <color=#6BFF8E>{LocalizationManager.Get("TAB_YOU_BADGE")}</color>" : "";
            string deadBadge = p.isDead ? $" <color=#FF5555>{LocalizationManager.Get("TAB_DEAD_BADGE")}</color>" : "";

            if (tabPlayerNameTexts != null && i < tabPlayerNameTexts.Length && tabPlayerNameTexts[i] != null)
            {
                LocalizationManager.EnsureFontSupportForText(tabPlayerNameTexts[i]);
                tabPlayerNameTexts[i].text = $"<b>{pName}</b>{youBadge}{deadBadge}";
            }

            if (tabPlayerPortraitImages != null && i < tabPlayerPortraitImages.Length && tabPlayerPortraitImages[i] != null)
            {
                Sprite portrait = GetOrGenerateCharacterPortrait(p);
                if (portrait != null)
                {
                    tabPlayerPortraitImages[i].sprite = portrait;
                    tabPlayerPortraitImages[i].preserveAspect = true;
                    tabPlayerPortraitImages[i].color = Color.white;
                }
            }

            if (tabPlayerKillTexts != null && i < tabPlayerKillTexts.Length && tabPlayerKillTexts[i] != null)
            {
                LocalizationManager.EnsureFontSupportForText(tabPlayerKillTexts[i]);
                tabPlayerKillTexts[i].text = LocalizationManager.Get("TAB_KILLS_LABEL", p.killCount);
            }
        }
    }

    // =========================================================================================
    // 3. SADECE YÜZÜ (HEAD CLOSE-UP) ALAN ÖZEL PORTRE KAMERASI VE TEMİZ ZIRH YAZISI
    // =========================================================================================
    private Sprite GetOrGenerateCharacterPortrait(PlayerStats player, bool onlyFaceCloseUp = false)
    {
        if (player == null) return null;

        CharacterData data = player.assignedCharacterData;
        if (!onlyFaceCloseUp && data != null && data.characterIcon != null)
            return data.characterIcon;

        string baseKey = data != null ? data.name : player.gameObject.name.Replace("(Clone)", "").Trim();
        string key = onlyFaceCloseUp ? $"{baseKey}_HEAD_PORTRAIT_V2" : baseKey;

        if (cachedPortraitSprites.TryGetValue(key, out Sprite cached) && cached != null)
            return cached;

        GameObject sourcePrefab = (data != null && data.characterPrefab != null) ? data.characterPrefab : player.gameObject;
        Sprite generated = CaptureRuntimePortraitSnapshot(sourcePrefab, data, onlyFaceCloseUp);
        if (generated != null)
        {
            cachedPortraitSprites[key] = generated;
        }
        return generated;
    }

    private Sprite CaptureRuntimePortraitSnapshot(GameObject sourceObj, CharacterData data, bool onlyFaceCloseUp = false)
    {
        if (sourceObj == null) return null;

        Enemy bossComp = sourceObj.GetComponentInChildren<Enemy>();

        GameObject studio = new GameObject("Temp_TabPortraitStudio");
        studio.transform.position = new Vector3(900f, -900f, 900f);

        GameObject clone = Instantiate(sourceObj, studio.transform);
        clone.transform.localPosition = onlyFaceCloseUp ? Vector3.zero : (data != null ? data.previewPositionOffset : Vector3.zero);
        float yawOffset = (bossComp != null && data == null) ? bossComp.bossPortraitYawOffset : 0f;
        clone.transform.localRotation = Quaternion.Euler(0f, yawOffset, 0f);
        clone.transform.localScale = Vector3.one * (data != null ? data.previewScale : 1f);
        clone.SetActive(true);

        foreach (var ps in clone.GetComponentsInChildren<ParticleSystem>(true))
            if (ps != null) ps.gameObject.SetActive(false);
        foreach (var tr in clone.GetComponentsInChildren<TrailRenderer>(true))
            if (tr != null) tr.enabled = false;

        MonoBehaviour[] scripts = clone.GetComponentsInChildren<MonoBehaviour>(true);
        foreach (MonoBehaviour s in scripts)
        {
            if (s != null) s.enabled = false;
        }
        CharacterController cc = clone.GetComponentInChildren<CharacterController>();
        if (cc != null) cc.enabled = false;

        Animator anim = clone.GetComponentInChildren<Animator>();
        if (anim != null)
        {
            if (anim.transform != clone.transform)
            {
                anim.transform.localPosition = Vector3.zero;
                anim.transform.localRotation = Quaternion.identity;
            }
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            anim.speed = 0f;
            anim.Play(0, 0, 0f);
            anim.Update(0.02f);
        }

        Renderer[] renderers = clone.GetComponentsInChildren<Renderer>(true);
        bool foundMesh = false;
        Bounds b = new Bounds(clone.transform.position, Vector3.zero);

        if (renderers != null)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || r is ParticleSystemRenderer || r is TrailRenderer) continue;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;

                if (!foundMesh) { b = r.bounds; foundMesh = true; }
                else b.Encapsulate(r.bounds);
            }
        }

        if (foundMesh && b.size.y > 0.1f && onlyFaceCloseUp && data == null)
        {
            float normalizeFactor = 2.0f / b.size.y;
            clone.transform.localScale *= normalizeFactor;
            Physics.SyncTransforms();

            foundMesh = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || r is ParticleSystemRenderer || r is TrailRenderer) continue;
                if (!foundMesh) { b = r.bounds; foundMesh = true; }
                else b.Encapsulate(r.bounds);
            }
        }

        float minY = foundMesh ? (b.min.y - studio.transform.position.y) : 0f;
        float height = foundMesh ? Mathf.Clamp(b.size.y, 0.8f, 4.0f) : 2f;

        GameObject lightObj = new GameObject("PortraitLight");
        lightObj.transform.SetParent(studio.transform, false);
        lightObj.transform.localEulerAngles = new Vector3(18f, -165f, 0f);
        Light l = lightObj.AddComponent<Light>();
        l.type = LightType.Directional;
        l.intensity = 1.45f;

        GameObject camObj = new GameObject("PortraitCam");
        camObj.transform.SetParent(studio.transform, false);

        if (onlyFaceCloseUp && data == null && bossComp != null)
        {
            Vector3 boundsCenterLocal = foundMesh ? (b.center - studio.transform.position) : Vector3.zero;
            float targetY = minY + (height * bossComp.bossPortraitHeightRatio);
            float dist = height * bossComp.bossPortraitDistanceMult;

            camObj.transform.localPosition = new Vector3(boundsCenterLocal.x, targetY, boundsCenterLocal.z + dist);
            camObj.transform.localEulerAngles = new Vector3(bossComp.bossPortraitPitch, 180f, 0f);
        }
        else if (onlyFaceCloseUp)
        {
            Transform headBone = (anim != null && anim.isHuman) ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
            Transform neckBone = (anim != null && anim.isHuman) ? anim.GetBoneTransform(HumanBodyBones.Neck) : null;

            Vector3 headLocalToStudio;
            if (headBone != null)
            {
                Vector3 worldFocus = neckBone != null ? Vector3.Lerp(neckBone.position, headBone.position, 0.72f) : headBone.position;
                headLocalToStudio = worldFocus - studio.transform.position;
                headLocalToStudio.y += height * 0.045f;
            }
            else
            {
                Vector3 boundsCenterLocal = b.center - studio.transform.position;
                headLocalToStudio = new Vector3(boundsCenterLocal.x, minY + (height * 0.82f), boundsCenterLocal.z);
            }

            float frontMostLocalZ = foundMesh ? (b.max.z - studio.transform.position.z) : headLocalToStudio.z;
            float safeBaseZ = Mathf.Max(headLocalToStudio.z, frontMostLocalZ * 0.65f);
            float cameraDistanceFromHead = Mathf.Clamp(height * 0.42f, 0.72f, 1.05f);

            camObj.transform.localPosition = new Vector3(
                headLocalToStudio.x,
                headLocalToStudio.y + 0.03f,
                safeBaseZ + cameraDistanceFromHead
            );
            camObj.transform.localEulerAngles = new Vector3(4f, 180f, 0f);
        }
        else
        {
            float hRatio = data != null ? data.customPortraitHeightRatio : 0.78f;
            float dMult = data != null ? data.customPortraitDistanceMult : 0.55f;
            float pitch = data != null ? data.customPortraitPitch : 6f;

            camObj.transform.localPosition = new Vector3(0f, minY + (height * hRatio), height * dMult);
            camObj.transform.localEulerAngles = new Vector3(pitch, 180f, 0f);
        }

        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.10f, 0.14f, 1f);
        cam.fieldOfView = onlyFaceCloseUp ? 38f : 40f;
        cam.nearClipPlane = 0.03f;
        cam.farClipPlane = 25f;

        RenderTexture rt = RenderTexture.GetTemporary(256, 256, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(256, 256, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 256, 256), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;

        cam.targetTexture = null;
        RenderTexture.ReleaseTemporary(rt);
        DestroyImmediate(studio);

        // Stüdyo klonu silindiğinde gerçek Boss'un listede kalmasını garantiye al
        if (bossComp != null && bossComp.isBoss && !Enemy.ActiveBosses.Contains(bossComp))
        {
            Enemy.ActiveBosses.Add(bossComp);
        }

        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
    }

    private int GetPlayerSkillLevel(PlayerStats player, StoreUpgradeType type)
    {
        if (player == null) return 0;

        int directLvl = player.GetUpgradeTypeLevel(type);
        if (directLvl > 0) return directLvl;

        switch (type)
        {
            case StoreUpgradeType.BonusProjectileCount:
                return Mathf.Max(0, player.bonusProjectileCount);
            case StoreUpgradeType.DamageMultiplier:
                return Mathf.Max(0, Mathf.RoundToInt((player.damageMultiplier - 1f) / 0.25f));
            case StoreUpgradeType.AttackSpeedMultiplier:
                return Mathf.Max(0, Mathf.RoundToInt((player.attackSpeedMultiplier - 1f) / 0.25f));
            case StoreUpgradeType.LifeSteal:
                return Mathf.Max(0, Mathf.RoundToInt(player.lifeStealPercent / 5f));
            case StoreUpgradeType.Luck:
                return Mathf.Max(0, Mathf.RoundToInt(player.luck / 10f));
            case StoreUpgradeType.JumpForce:
                return Mathf.Max(0, player.ricochetUpgradeCount);
            case StoreUpgradeType.GoldMagnetRange:
                return Mathf.Max(0, Mathf.RoundToInt(player.bonusGoldMagnetRange / 3f));
            case StoreUpgradeType.CriticalDamage:
                return Mathf.Max(0, Mathf.RoundToInt((player.critDamageMultiplier - 1.5f) / 0.35f));
            case StoreUpgradeType.Armor:
                return Mathf.Max(0, Mathf.RoundToInt((player.eliteDamageMultiplier - 1f) / 0.25f));
            case StoreUpgradeType.ProjectileSize:
                return Mathf.Max(0, Mathf.RoundToInt((player.projectileSizeMultiplier - 1f) / 0.25f));
            case StoreUpgradeType.MaxHealthAndHeal:
                float baseHp = player.assignedCharacterData != null ? player.assignedCharacterData.baseMaxHealth : 100f;
                return Mathf.Max(0, Mathf.RoundToInt((player.maxHealth - baseHp) / 40f));
            case StoreUpgradeType.MoveSpeed:
                return Mathf.Max(0, Mathf.RoundToInt(player.enemyDamageIncreaseBonus / 0.15f));
        }
        return 0;
    }

    // =========================================================================================
    // 1. EDİTÖRDEKİ TÜM "NONE" ALANLARI SAHNEDE GERÇEK GAMEOBJECT OLARAK OLUŞTURAN METOD
    // =========================================================================================
    [ContextMenu("SAHNEYE MODERN 'TAB' PANELİNİ VE BOSS BARINI KALICI OLUŞTUR / BAĞLA")]
    public void BuildOrLinkPersistentTabPanel()
    {
        EnsureTopRightGoldFitsScreen();
        EnsureBossHealthBarExists();
        EnsureTabPanelExists();
        EnsureReviveAndGameOverUIExists();
        EnsurePauseSettingsAndCrosshairUIExists();
        EnsureLowHealthVignetteExists();
        EnsureJackpotUIExists();
        EnsureJackpotRewardUIExists();
        EnsureKillStreakUIExists();
        EnsureModernPlayerHudAndBuffsExists();

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            if (tabStatsPanel != null) tabStatsPanel.SetActive(false);
            if (pauseMenuModalPanel != null) pauseMenuModalPanel.SetActive(false);
            if (confirmLeaveModalPanel != null) confirmLeaveModalPanel.SetActive(false);
            if (inGameSettingsModalPanel != null) inGameSettingsModalPanel.SetActive(false);
            if (jackpotInteractPromptPanel != null) jackpotInteractPromptPanel.SetActive(false);
            if (jackpotRewardBannerPanel != null) jackpotRewardBannerPanel.SetActive(false);
            if (jackpotRewardPanel != null) jackpotRewardPanel.SetActive(false);
            if (killStreakContainer != null) killStreakContainer.SetActive(false);

            EditorUtility.SetDirty(this);
            EditorSceneManager.MarkSceneDirty(gameObject.scene);
            Debug.Log("[UIManager] Inspector'daki TÜM 'None' alanlar (Modern RPG Can Barı, 12 Buff İkon Objesi, Jackpot Panelleri, Kill Streak, Pause ve TAB Paneli) sahnede gerçek GameObject olarak oluşturuldu ve bağlandı!");
        }
#endif
    }

    private void EnsurePauseSettingsAndCrosshairUIExists()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        // 1. EKRAN ORTASI MODERN CROSSHAIR (GERÇEK UI OBJESİ)
        if (crosshairRoot == null)
        {
            Transform existingCross = canvas.transform.Find("Crosshair_HUD");
            if (existingCross != null) crosshairRoot = existingCross.GetComponent<RectTransform>();
        }
        if (crosshairRoot == null)
        {
            GameObject crossObj = new GameObject("Crosshair_HUD");
            crossObj.transform.SetParent(canvas.transform, false);
            crosshairRoot = crossObj.AddComponent<RectTransform>();
            crosshairRoot.anchorMin = new Vector2(0.5f, 0.5f);
            crosshairRoot.anchorMax = new Vector2(0.5f, 0.5f);
            crosshairRoot.pivot = new Vector2(0.5f, 0.5f);
            crosshairRoot.anchoredPosition = Vector2.zero;
            crosshairRoot.sizeDelta = new Vector2(64f, 64f);

            // Merkez Nokta
            GameObject centerDot = new GameObject("CenterDot");
            centerDot.transform.SetParent(crosshairRoot, false);
            RectTransform dotRT = centerDot.AddComponent<RectTransform>();
            dotRT.anchoredPosition = Vector2.zero;
            dotRT.sizeDelta = new Vector2(4f, 4f);
            Image dotImg = centerDot.AddComponent<Image>();
            dotImg.color = new Color(0.35f, 1f, 0.95f, 0.95f);
            dotImg.raycastTarget = false;

            // 4 Yön Çizgisi (Üst, Alt, Sol, Sağ)
            string[] tickNames = { "Tick_Top", "Tick_Bottom", "Tick_Left", "Tick_Right" };
            Vector2[] tickSizes = { new Vector2(2.5f, 9f), new Vector2(2.5f, 9f), new Vector2(9f, 2.5f), new Vector2(9f, 2.5f) };
            Vector2[] tickPos = { new Vector2(0f, 10f), new Vector2(0f, -10f), new Vector2(-10f, 0f), new Vector2(10f, 0f) };

            crosshairTicks = new RectTransform[4];
            for (int i = 0; i < 4; i++)
            {
                GameObject tObj = new GameObject(tickNames[i]);
                tObj.transform.SetParent(crosshairRoot, false);
                RectTransform tRT = tObj.AddComponent<RectTransform>();
                tRT.anchoredPosition = tickPos[i];
                tRT.sizeDelta = tickSizes[i];
                Image tImg = tObj.AddComponent<Image>();
                tImg.color = new Color(1f, 1f, 1f, 0.92f);
                tImg.raycastTarget = false;
                crosshairTicks[i] = tRT;
            }
            crosshairRoot.gameObject.SetActive(false);
        }
        else if (crosshairTicks == null || crosshairTicks.Length != 4 || crosshairTicks[0] == null)
        {
            crosshairTicks = new RectTransform[4];
            string[] tickNames = { "Tick_Top", "Tick_Bottom", "Tick_Left", "Tick_Right" };
            for (int i = 0; i < 4; i++)
            {
                Transform t = crosshairRoot.Find(tickNames[i]);
                if (t != null) crosshairTicks[i] = t.GetComponent<RectTransform>();
            }
        }

        // 2. ESC DURAKLATMA (PAUSE) MENÜSÜ PANELİ
        if (pauseMenuModalPanel == null)
        {
            Transform existingPause = canvas.transform.Find("PauseMenu_ModalPanel");
            if (existingPause != null) pauseMenuModalPanel = existingPause.gameObject;
        }
        if (pauseMenuModalPanel == null)
        {
            pauseMenuModalPanel = new GameObject("PauseMenu_ModalPanel");
            pauseMenuModalPanel.transform.SetParent(canvas.transform, false);
            RectTransform pRT = pauseMenuModalPanel.AddComponent<RectTransform>();
            pRT.anchorMin = new Vector2(0.5f, 0.5f);
            pRT.anchorMax = new Vector2(0.5f, 0.5f);
            pRT.pivot = new Vector2(0.5f, 0.5f);
            pRT.anchoredPosition = Vector2.zero;
            pRT.sizeDelta = new Vector2(440f, 340f);

            Image pBg = pauseMenuModalPanel.AddComponent<Image>();
            pBg.color = new Color(0.07f, 0.10f, 0.15f, 0.96f);

            GameObject titleObj = new GameObject("PauseTitleText");
            titleObj.transform.SetParent(pauseMenuModalPanel.transform, false);
            RectTransform tRT = titleObj.AddComponent<RectTransform>();
            tRT.anchoredPosition = new Vector2(0f, 115f);
            tRT.sizeDelta = new Vector2(380f, 40f);
            TextMeshProUGUI titleTmp = titleObj.AddComponent<TextMeshProUGUI>();
            titleTmp.fontSize = 25f;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.color = new Color(0.48f, 0.91f, 1f, 1f);
            LocalizedText titleLoc = titleObj.AddComponent<LocalizedText>();
            titleLoc.SetKey("PAUSE_TITLE");

            pauseResumeButton = CreateGameOverButton(pauseMenuModalPanel.transform, "Btn_Resume", "BTN_RESUME", new Vector2(0f, 35f));
            pauseSettingsButton = CreateGameOverButton(pauseMenuModalPanel.transform, "Btn_PauseSettings", "BTN_SETTINGS", new Vector2(0f, -28f));
            pauseMainMenuButton = CreateGameOverButton(pauseMenuModalPanel.transform, "Btn_PauseMainMenu", "BTN_MAIN_MENU", new Vector2(0f, -91f));

            pauseMenuModalPanel.SetActive(false);
        }
        else
        {
            if (pauseResumeButton == null) pauseResumeButton = pauseMenuModalPanel.transform.Find("Btn_Resume")?.GetComponent<Button>();
            if (pauseSettingsButton == null) pauseSettingsButton = pauseMenuModalPanel.transform.Find("Btn_PauseSettings")?.GetComponent<Button>();
            if (pauseMainMenuButton == null) pauseMainMenuButton = pauseMenuModalPanel.transform.Find("Btn_PauseMainMenu")?.GetComponent<Button>();
        }

        if (pauseResumeButton != null)
        {
            pauseResumeButton.onClick.RemoveListener(OnClickResumeGame);
            pauseResumeButton.onClick.AddListener(OnClickResumeGame);
        }
        if (pauseSettingsButton != null)
        {
            pauseSettingsButton.onClick.RemoveListener(OnClickOpenInGameSettings);
            pauseSettingsButton.onClick.AddListener(OnClickOpenInGameSettings);
        }
        if (pauseMainMenuButton != null)
        {
            pauseMainMenuButton.onClick.RemoveListener(OnClickAskLeaveToMainMenu);
            pauseMainMenuButton.onClick.AddListener(OnClickAskLeaveToMainMenu);
        }

        // 3. "ANA MENÜYE DÖNMEK İSTEDİĞİNE EMİN MİSİN?" ONAY POPUP'I (EVET / HAYIR)
        if (confirmLeaveModalPanel == null)
        {
            Transform existingConfirm = canvas.transform.Find("ConfirmLeave_ModalPanel");
            if (existingConfirm != null) confirmLeaveModalPanel = existingConfirm.gameObject;
        }
        if (confirmLeaveModalPanel == null)
        {
            confirmLeaveModalPanel = new GameObject("ConfirmLeave_ModalPanel");
            confirmLeaveModalPanel.transform.SetParent(canvas.transform, false);
            RectTransform cRT = confirmLeaveModalPanel.AddComponent<RectTransform>();
            cRT.anchorMin = new Vector2(0.5f, 0.5f);
            cRT.anchorMax = new Vector2(0.5f, 0.5f);
            cRT.pivot = new Vector2(0.5f, 0.5f);
            cRT.anchoredPosition = Vector2.zero;
            cRT.sizeDelta = new Vector2(480f, 250f);

            Image cBg = confirmLeaveModalPanel.AddComponent<Image>();
            cBg.color = new Color(0.09f, 0.11f, 0.17f, 0.98f);

            GameObject cTitleObj = new GameObject("ConfirmTitleText");
            cTitleObj.transform.SetParent(confirmLeaveModalPanel.transform, false);
            RectTransform ctRT = cTitleObj.AddComponent<RectTransform>();
            ctRT.anchoredPosition = new Vector2(0f, 72f);
            ctRT.sizeDelta = new Vector2(440f, 36f);
            TextMeshProUGUI ctTmp = cTitleObj.AddComponent<TextMeshProUGUI>();
            ctTmp.fontSize = 21f;
            ctTmp.fontStyle = FontStyles.Bold;
            ctTmp.alignment = TextAlignmentOptions.Center;
            ctTmp.color = new Color(1f, 0.85f, 0.32f, 1f);
            cTitleObj.AddComponent<LocalizedText>().SetKey("CONFIRM_LEAVE_TITLE");

            GameObject cDescObj = new GameObject("ConfirmDescText");
            cDescObj.transform.SetParent(confirmLeaveModalPanel.transform, false);
            RectTransform cdRT = cDescObj.AddComponent<RectTransform>();
            cdRT.anchoredPosition = new Vector2(0f, 15f);
            cdRT.sizeDelta = new Vector2(420f, 54f);
            TextMeshProUGUI cdTmp = cDescObj.AddComponent<TextMeshProUGUI>();
            cdTmp.fontSize = 16.5f;
            cdTmp.alignment = TextAlignmentOptions.Center;
            cdTmp.color = Color.white;
            cDescObj.AddComponent<LocalizedText>().SetKey("CONFIRM_LEAVE_DESC");

            confirmLeaveYesButton = CreateGameOverButton(confirmLeaveModalPanel.transform, "Btn_ConfirmYes", "BTN_YES", new Vector2(-105f, -68f));
            confirmLeaveNoButton = CreateGameOverButton(confirmLeaveModalPanel.transform, "Btn_ConfirmNo", "BTN_NO", new Vector2(105f, -68f));

            confirmLeaveModalPanel.SetActive(false);
        }
        else
        {
            if (confirmLeaveYesButton == null) confirmLeaveYesButton = confirmLeaveModalPanel.transform.Find("Btn_ConfirmYes")?.GetComponent<Button>();
            if (confirmLeaveNoButton == null) confirmLeaveNoButton = confirmLeaveModalPanel.transform.Find("Btn_ConfirmNo")?.GetComponent<Button>();
        }

        if (confirmLeaveYesButton != null)
        {
            confirmLeaveYesButton.onClick.RemoveListener(OnClickConfirmLeaveToMainMenu);
            confirmLeaveYesButton.onClick.AddListener(OnClickConfirmLeaveToMainMenu);
        }
        if (confirmLeaveNoButton != null)
        {
            confirmLeaveNoButton.onClick.RemoveListener(OnClickCancelLeaveToMainMenu);
            confirmLeaveNoButton.onClick.AddListener(OnClickCancelLeaveToMainMenu);
        }

        // 4. OYUN İÇİ AYARLAR PANELİ (DİL SEÇİMİ HARİÇ TÜM AYARLAR)
        if (inGameSettingsModalPanel == null)
        {
            Transform existingSet = canvas.transform.Find("InGameSettings_ModalPanel");
            if (existingSet != null) inGameSettingsModalPanel = existingSet.gameObject;
        }
        if (inGameSettingsModalPanel == null)
        {
            inGameSettingsModalPanel = new GameObject("InGameSettings_ModalPanel");
            inGameSettingsModalPanel.transform.SetParent(canvas.transform, false);
            GameSettingsManager.BuildOrUpdateSettingsPanelUI(inGameSettingsModalPanel, false, CloseInGameSettingsToPauseMenu);
            inGameSettingsModalPanel.SetActive(false);
        }
    }

    

    private void EnsureTabPanelExists()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        if (tabStatsPanel == null)
        {
            Transform existing = canvas.transform.Find("TabStats_ModalPanel");
            if (existing != null) tabStatsPanel = existing.gameObject;
        }

        if (tabStatsPanel != null)
        {
            Transform legacyLeft = tabStatsPanel.transform.Find("LeftScoreText");
            if (legacyLeft != null)
            {
                if (Application.isPlaying) Destroy(legacyLeft.gameObject);
                else DestroyImmediate(legacyLeft.gameObject);
            }
        }

        if (tabStatsPanel == null)
        {
            tabStatsPanel = new GameObject("TabStats_ModalPanel");
            tabStatsPanel.transform.SetParent(canvas.transform, false);

            RectTransform panelRT = tabStatsPanel.AddComponent<RectTransform>();
            panelRT.anchorMin = new Vector2(0.5f, 0.5f);
            panelRT.anchorMax = new Vector2(0.5f, 0.5f);
            panelRT.pivot = new Vector2(0.5f, 0.5f);
            panelRT.anchoredPosition = Vector2.zero;
            panelRT.sizeDelta = new Vector2(1100f, 600f);

            Image bgImg = tabStatsPanel.AddComponent<Image>();
            bgImg.color = new Color(0.07f, 0.10f, 0.15f, 0.94f);
        }

        Transform leftContainer = tabStatsPanel.transform.Find("LeftPlayersContainer");
        if (leftContainer == null)
        {
            GameObject leftObj = new GameObject("LeftPlayersContainer");
            leftObj.transform.SetParent(tabStatsPanel.transform, false);
            RectTransform leftRT = leftObj.AddComponent<RectTransform>();
            leftRT.anchorMin = new Vector2(0f, 0f);
            leftRT.anchorMax = new Vector2(0.45f, 1f);
            leftRT.offsetMin = new Vector2(24f, 24f);
            leftRT.offsetMax = new Vector2(-12f, -24f);
            leftContainer = leftObj.transform;
        }

        if (tabPlayerSlotCards == null || tabPlayerSlotCards.Length != 4) tabPlayerSlotCards = new GameObject[4];
        if (tabPlayerNameTexts == null || tabPlayerNameTexts.Length != 4) tabPlayerNameTexts = new TextMeshProUGUI[4];
        if (tabPlayerPortraitImages == null || tabPlayerPortraitImages.Length != 4) tabPlayerPortraitImages = new Image[4];
        if (tabPlayerKillTexts == null || tabPlayerKillTexts.Length != 4) tabPlayerKillTexts = new TextMeshProUGUI[4];

        Vector2[] cardAnchorsMin = {
            new Vector2(0.02f, 0.52f),
            new Vector2(0.52f, 0.52f),
            new Vector2(0.02f, 0.02f),
            new Vector2(0.52f, 0.02f)
        };
        Vector2[] cardAnchorsMax = {
            new Vector2(0.48f, 0.98f),
            new Vector2(0.98f, 0.98f),
            new Vector2(0.48f, 0.48f),
            new Vector2(0.98f, 0.48f)
        };

        for (int i = 0; i < 4; i++)
        {
            Transform existingCard = leftContainer.Find($"PlayerCard_{i + 1}");
            GameObject cardObj;

            if (existingCard != null)
            {
                cardObj = existingCard.gameObject;
            }
            else
            {
                cardObj = new GameObject($"PlayerCard_{i + 1}");
                cardObj.transform.SetParent(leftContainer, false);
                RectTransform cRT = cardObj.AddComponent<RectTransform>();
                cRT.anchorMin = cardAnchorsMin[i];
                cRT.anchorMax = cardAnchorsMax[i];
                cRT.offsetMin = Vector2.zero;
                cRT.offsetMax = Vector2.zero;

                Image cardBg = cardObj.AddComponent<Image>();
                cardBg.color = new Color(0.12f, 0.17f, 0.24f, 0.95f);
            }

            tabPlayerSlotCards[i] = cardObj;

            Transform nameT = cardObj.transform.Find("PlayerNameText");
            if (nameT == null)
            {
                GameObject nObj = new GameObject("PlayerNameText");
                nObj.transform.SetParent(cardObj.transform, false);
                RectTransform nRT = nObj.AddComponent<RectTransform>();
                nRT.anchorMin = new Vector2(0f, 0.80f);
                nRT.anchorMax = new Vector2(1f, 0.98f);
                nRT.offsetMin = new Vector2(6f, 0f);
                nRT.offsetMax = new Vector2(-6f, -2f);

                TextMeshProUGUI nTmp = nObj.AddComponent<TextMeshProUGUI>();
                nTmp.fontSize = 16.5f;
                nTmp.alignment = TextAlignmentOptions.Center;
                nTmp.color = Color.white;
                nTmp.text = $"<b>Player {i + 1}</b>";
                tabPlayerNameTexts[i] = nTmp;
            }
            else
            {
                tabPlayerNameTexts[i] = nameT.GetComponent<TextMeshProUGUI>();
            }

            Transform frameT = cardObj.transform.Find("CharacterPortraitFrame");
            if (frameT == null)
            {
                GameObject fObj = new GameObject("CharacterPortraitFrame");
                fObj.transform.SetParent(cardObj.transform, false);
                RectTransform fRT = fObj.AddComponent<RectTransform>();
                fRT.anchorMin = new Vector2(0.5f, 0.5f);
                fRT.anchorMax = new Vector2(0.5f, 0.5f);
                fRT.pivot = new Vector2(0.5f, 0.5f);
                fRT.anchoredPosition = new Vector2(0f, 2f);
                fRT.sizeDelta = new Vector2(118f, 118f);

                Image fBg = fObj.AddComponent<Image>();
                fBg.color = new Color(0.20f, 0.28f, 0.38f, 1f);

                GameObject pObj = new GameObject("PortraitImage");
                pObj.transform.SetParent(fObj.transform, false);
                RectTransform pRT = pObj.AddComponent<RectTransform>();
                pRT.anchorMin = Vector2.zero;
                pRT.anchorMax = Vector2.one;
                pRT.offsetMin = new Vector2(4f, 4f);
                pRT.offsetMax = new Vector2(-4f, -4f);

                Image pImg = pObj.AddComponent<Image>();
                pImg.color = Color.white;
                pImg.preserveAspect = true;
                tabPlayerPortraitImages[i] = pImg;
            }
            else
            {
                Transform pT = frameT.Find("PortraitImage");
                tabPlayerPortraitImages[i] = pT != null ? pT.GetComponent<Image>() : frameT.GetComponent<Image>();
            }

            Transform killT = cardObj.transform.Find("PlayerKillsText");
            if (killT == null)
            {
                GameObject kObj = new GameObject("PlayerKillsText");
                kObj.transform.SetParent(cardObj.transform, false);
                RectTransform kRT = kObj.AddComponent<RectTransform>();
                kRT.anchorMin = new Vector2(0f, 0.02f);
                kRT.anchorMax = new Vector2(1f, 0.20f);
                kRT.offsetMin = new Vector2(6f, 2f);
                kRT.offsetMax = new Vector2(-6f, 0f);

                TextMeshProUGUI kTmp = kObj.AddComponent<TextMeshProUGUI>();
                kTmp.fontSize = 15.5f;
                kTmp.alignment = TextAlignmentOptions.Center;
                kTmp.color = new Color(0.85f, 0.92f, 1f, 1f);
                kTmp.text = LocalizationManager.Get("TAB_KILLS_LABEL", 0);
                tabPlayerKillTexts[i] = kTmp;
            }
            else
            {
                tabPlayerKillTexts[i] = killT.GetComponent<TextMeshProUGUI>();
            }
        }

        Transform rightContainer = tabStatsPanel.transform.Find("RightStatsContainer");
        if (rightContainer == null)
        {
            GameObject rightBox = new GameObject("RightStatsContainer");
            rightBox.transform.SetParent(tabStatsPanel.transform, false);
            RectTransform rBoxRT = rightBox.AddComponent<RectTransform>();
            rBoxRT.anchorMin = new Vector2(0.46f, 0f);
            rBoxRT.anchorMax = new Vector2(1f, 1f);
            rBoxRT.offsetMin = new Vector2(12f, 24f);
            rBoxRT.offsetMax = new Vector2(-24f, -24f);

            Image rBoxBg = rightBox.AddComponent<Image>();
            rBoxBg.color = new Color(0.10f, 0.14f, 0.20f, 0.95f);
            rightContainer = rightBox.transform;
        }

        Transform headerT = rightContainer.Find("StatsHeaderTitle");
        if (headerT == null)
        {
            GameObject hObj = new GameObject("StatsHeaderTitle");
            hObj.transform.SetParent(rightContainer, false);
            RectTransform hRT = hObj.AddComponent<RectTransform>();
            hRT.anchorMin = new Vector2(0f, 0.90f);
            hRT.anchorMax = new Vector2(1f, 0.98f);
            hRT.offsetMin = new Vector2(20f, 0f);
            hRT.offsetMax = new Vector2(-20f, 0f);

            tabStatsHeaderTitleText = hObj.AddComponent<TextMeshProUGUI>();
            tabStatsHeaderTitleText.fontSize = 23f;
            tabStatsHeaderTitleText.fontStyle = FontStyles.Bold;
            tabStatsHeaderTitleText.alignment = TextAlignmentOptions.Left;
            tabStatsHeaderTitleText.color = new Color(0.48f, 0.91f, 1f, 1f);
            tabStatsHeaderTitleText.text = LocalizationManager.Get("TAB_STATS_TITLE");
        }
        else
        {
            tabStatsHeaderTitleText = headerT.GetComponent<TextMeshProUGUI>();
        }

        Transform rightT = rightContainer.Find("RightStatsText");
        if (rightT == null)
        {
            Transform oldRootRight = tabStatsPanel.transform.Find("RightStatsText");
            if (oldRootRight != null)
            {
                oldRootRight.SetParent(rightContainer, false);
                rightT = oldRootRight;
            }
        }

        if (rightT == null)
        {
            GameObject rightObj = new GameObject("RightStatsText");
            rightObj.transform.SetParent(rightContainer, false);
            RectTransform rightRT = rightObj.AddComponent<RectTransform>();
            rightRT.anchorMin = new Vector2(0f, 0.02f);
            rightRT.anchorMax = new Vector2(1f, 0.88f);
            rightRT.offsetMin = new Vector2(20f, 10f);
            rightRT.offsetMax = new Vector2(-20f, -4f);

            tabPersonalStatsText = rightObj.AddComponent<TextMeshProUGUI>();
            tabPersonalStatsText.fontSize = 18f;
            tabPersonalStatsText.alignment = TextAlignmentOptions.TopLeft;
            tabPersonalStatsText.color = Color.white;
        }
        else
        {
            tabPersonalStatsText = rightT.GetComponent<TextMeshProUGUI>();
        }
    }

    private void HandleCoopReviveAndSpectatorLogic()
    {
        if (localPlayer == null || isGameOverShown) return;

        EnsureReviveAndGameOverUIExists();

        // DURUM 1: Yerel oyuncu tamamen ÖLDÜ -> Spectator (İzleyici) Kamerası Modu
        if (localPlayer.isDead)
        {
            if (reviveHudContainer != null && reviveHudContainer.activeSelf)
                reviveHudContainer.SetActive(false);

            bool clickedNext = Input.GetMouseButtonDown(0);
            PlayerStats spectated = GameManager.Instance != null
                ? GameManager.Instance.CycleOrMaintainSpectatorTarget(localPlayer, clickedNext)
                : null;

            if (spectatorInfoText != null)
            {
                if (spectated != null)
                {
                    if (!spectatorInfoText.gameObject.activeSelf) spectatorInfoText.gameObject.SetActive(true);
                    LocalizationManager.EnsureFontSupportForText(spectatorInfoText);
                    spectatorInfoText.text = LocalizationManager.Get("UI_SPECTATING_PROMPT", spectated.playerDisplayName);
                }
                else
                {
                    spectatorInfoText.gameObject.SetActive(false);
                }
            }
            return;
        }

        if (spectatorInfoText != null && spectatorInfoText.gameObject.activeSelf)
            spectatorInfoText.gameObject.SetActive(false);

        // DURUM 2: Yerel oyuncu YERDE KNOCKDOWN -> 30sn Geri Sayım Barı (veya Arkadaşı R Basıyorsa 5sn Dolum Barı)
        if (localPlayer.isKnockedDown)
        {
            if (reviveHudContainer != null && !reviveHudContainer.activeSelf)
                reviveHudContainer.SetActive(true);

            LocalizationManager.EnsureFontSupportForText(revivePromptText);
            LocalizationManager.EnsureFontSupportForText(reviveTimerText);

            if (localPlayer.isBeingRevived)
            {
                float ratio = Mathf.Clamp01(localPlayer.currentReviveProgress / Mathf.Max(0.1f, localPlayer.reviveDuration));
                if (reviveProgressBar != null) { reviveProgressBar.minValue = 0f; reviveProgressBar.maxValue = 1f; reviveProgressBar.value = ratio; }
                if (reviveBarFillImage != null) reviveBarFillImage.color = new Color(0.2f, 0.92f, 0.42f, 1f);
                if (revivePromptText != null) revivePromptText.text = LocalizationManager.Get("UI_BEING_REVIVED");
                if (reviveTimerText != null) reviveTimerText.text = $"{(localPlayer.reviveDuration - localPlayer.currentReviveProgress):0.0}s";
            }
            else
            {
                float ratio = Mathf.Clamp01(localPlayer.bleedoutTimer / Mathf.Max(1f, localPlayer.maxBleedoutTime));
                if (reviveProgressBar != null) { reviveProgressBar.minValue = 0f; reviveProgressBar.maxValue = 1f; reviveProgressBar.value = ratio; }
                if (reviveBarFillImage != null) reviveBarFillImage.color = new Color(0.95f, 0.25f, 0.22f, 1f);
                if (revivePromptText != null) revivePromptText.text = LocalizationManager.Get("UI_KNOCKED_WAITING");
                if (reviveTimerText != null) reviveTimerText.text = $"{Mathf.CeilToInt(localPlayer.bleedoutTimer)}s";
            }
            return;
        }

        // DURUM 3: Yerel oyuncu AYAKTA -> Yakında Yerde Knockdown Olan Takım Arkadaşı Var mı Kontrol Et
        PlayerStats closestDowned = FindClosestKnockedDownTeammate();
        if (closestDowned != null)
        {
            if (reviveHudContainer != null && !reviveHudContainer.activeSelf)
                reviveHudContainer.SetActive(true);

            LocalizationManager.EnsureFontSupportForText(revivePromptText);
            LocalizationManager.EnsureFontSupportForText(reviveTimerText);

            bool holdingR = Input.GetKey(KeyCode.R);
            if (holdingR)
            {
                closestDowned.isBeingRevived = true;
                closestDowned.reviverSlotIndex = localPlayer.playerSlotIndex;
                closestDowned.currentReviveProgress += Time.deltaTime;

                float ratio = Mathf.Clamp01(closestDowned.currentReviveProgress / Mathf.Max(0.1f, closestDowned.reviveDuration));
                if (reviveProgressBar != null) { reviveProgressBar.minValue = 0f; reviveProgressBar.maxValue = 1f; reviveProgressBar.value = ratio; }
                if (reviveBarFillImage != null) reviveBarFillImage.color = new Color(0.2f, 0.92f, 0.42f, 1f);
                if (revivePromptText != null) revivePromptText.text = $"<b><color=#6BFF8E>[R]</color> {LocalizationManager.Get("UI_REVIVE_ACTION")}</b> ({closestDowned.playerDisplayName})";
                if (reviveTimerText != null) reviveTimerText.text = $"{(closestDowned.reviveDuration - closestDowned.currentReviveProgress):0.0}s";

                if (NetworkManager.Instance != null)
                {
                    NetworkManager.Instance.BroadcastReviveProgress(closestDowned.playerSlotIndex, localPlayer.playerSlotIndex, true, ratio);
                }
                wasSendingRevivePacket = true;

                if (closestDowned.currentReviveProgress >= closestDowned.reviveDuration)
                {
                    closestDowned.RevivePlayer(0.50f);
                    if (NetworkManager.Instance != null)
                    {
                        NetworkManager.Instance.BroadcastReviveComplete(closestDowned.playerSlotIndex);
                    }
                    wasSendingRevivePacket = false;
                }
            }
            else
            {
                if (wasSendingRevivePacket || closestDowned.reviverSlotIndex == localPlayer.playerSlotIndex)
                {
                    closestDowned.isBeingRevived = false;
                    closestDowned.reviverSlotIndex = -1;
                    closestDowned.currentReviveProgress = 0f;
                    if (NetworkManager.Instance != null)
                    {
                        NetworkManager.Instance.BroadcastReviveProgress(closestDowned.playerSlotIndex, localPlayer.playerSlotIndex, false, 0f);
                    }
                    wasSendingRevivePacket = false;
                }

                float bleedRatio = Mathf.Clamp01(closestDowned.bleedoutTimer / Mathf.Max(1f, closestDowned.maxBleedoutTime));
                if (reviveProgressBar != null) { reviveProgressBar.minValue = 0f; reviveProgressBar.maxValue = 1f; reviveProgressBar.value = bleedRatio; }
                if (reviveBarFillImage != null) reviveBarFillImage.color = new Color(1f, 0.75f, 0.2f, 1f);
                if (revivePromptText != null) revivePromptText.text = $"<b><color=#FFE047>[R]</color> {LocalizationManager.Get("UI_REVIVE_ACTION")}</b> — {closestDowned.playerDisplayName}";
                if (reviveTimerText != null) reviveTimerText.text = $"{Mathf.CeilToInt(closestDowned.bleedoutTimer)}s";
            }
        }
        else
        {
            if (wasSendingRevivePacket && currentReviveTarget != null)
            {
                currentReviveTarget.isBeingRevived = false;
                currentReviveTarget.reviverSlotIndex = -1;
                currentReviveTarget.currentReviveProgress = 0f;
                if (NetworkManager.Instance != null)
                {
                    NetworkManager.Instance.BroadcastReviveProgress(currentReviveTarget.playerSlotIndex, localPlayer.playerSlotIndex, false, 0f);
                }
                wasSendingRevivePacket = false;
            }

            if (reviveHudContainer != null && reviveHudContainer.activeSelf)
                reviveHudContainer.SetActive(false);
        }

        currentReviveTarget = closestDowned;
    }

    private PlayerStats FindClosestKnockedDownTeammate()
    {
        if (localPlayer == null) return null;
        float bestDist = reviveInteractDistance;
        PlayerStats best = null;

        for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
        {
            PlayerStats p = PlayerStats.ActivePlayers[i];
            if (p == null || p == localPlayer || !p.isKnockedDown || p.isDead) continue;

            float d = Vector3.Distance(localPlayer.transform.position, p.transform.position);
            if (d <= bestDist)
            {
                bestDist = d;
                best = p;
            }
        }
        return best;
    }

    private void CheckAndHandleGameOverState()
    {
        if (isGameOverShown) return;
        if (!GameManager.AreAllPlayersPermanentlyDead()) return;

        isGameOverShown = true;
        if (GameManager.Instance != null) GameManager.Instance.isTimerRunning = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        EnsureReviveAndGameOverUIExists();
        if (reviveHudContainer != null) reviveHudContainer.SetActive(false);
        if (spectatorInfoText != null) spectatorInfoText.gameObject.SetActive(false);

        if (gameOverModalPanel != null)
        {
            gameOverModalPanel.SetActive(true);
            RefreshGameOverPanelTexts();
        }
    }

    private void RefreshGameOverPanelTexts()
    {
        if (gameOverTitleText != null)
        {
            LocalizationManager.EnsureFontSupportForText(gameOverTitleText);
            gameOverTitleText.text = LocalizationManager.Get("UI_GAMEOVER_TITLE");
        }

        if (gameOverSummaryText != null && localPlayer != null)
        {
            LocalizationManager.EnsureFontSupportForText(gameOverSummaryText);
            float t = GameManager.Instance != null ? GameManager.Instance.survivalTime : 0f;
            string timeStr = string.Format("{0:00}:{1:00}", Mathf.FloorToInt(t / 60f), Mathf.FloorToInt(t % 60f));
            int totalTeamKills = 0;
            for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
            {
                if (PlayerStats.ActivePlayers[i] != null)
                    totalTeamKills += PlayerStats.ActivePlayers[i].killCount;
            }

            int sharedGoldLeft = GameManager.Instance != null ? GameManager.Instance.sharedGold : 0;
            int goldSouls = MetaProgressionManager.ProcessEndOfMatchGoldToSouls(localPlayer.totalMatchGoldEarned, sharedGoldLeft);
            int bossSouls = MetaProgressionManager.MatchBossSoulsEarned;
            int totalMatchSouls = bossSouls + goldSouls;

            StringBuilder sb = new StringBuilder(512);
            sb.AppendLine($"• <b>{LocalizationManager.Get("UI_SURVIVAL_TIME")}:</b> <color=#7CE8FF>{timeStr}</color>");
            sb.AppendLine($"• <b>{LocalizationManager.Get("TAB_KILLS_LABEL", localPlayer.killCount)}</b> <size=85%>(Team: {totalTeamKills})</size>");
            sb.AppendLine($"• <b>{LocalizationManager.Get("UI_PERSONAL_GOLD", localPlayer.personalGold)}</b> | <b>{LocalizationManager.Get("UI_SHARED_GOLD", sharedGoldLeft)}</b>");
            sb.AppendLine($"• <b>{LocalizationManager.Get("UI_SOULS_EARNED_MATCH", totalMatchSouls, bossSouls, goldSouls)}</b>");
            sb.AppendLine($"• <b>{LocalizationManager.Get("TAB_STAT_DMG_MULT")}:</b> <color=#FFE047>x{localPlayer.damageMultiplier:0.00}</color> | <b>{LocalizationManager.Get("TAB_STAT_CRIT_CHANCE")}:</b> <color=#FFE047>%{localPlayer.critChance:0.#}</color>");
            sb.AppendLine($"• <b>{LocalizationManager.Get("TAB_STAT_MAXHP")}:</b> <color=#6BFF8E>{Mathf.CeilToInt(localPlayer.maxHealth)}</color> | <b>{LocalizationManager.Get("TAB_STAT_ARMOR")}:</b> <color=#6BFF8E>{localPlayer.armor:0}</color>");
            gameOverSummaryText.text = sb.ToString();
        }
    }

    public void OnClickPlayAgain()
    {
        Time.timeScale = 1f;
        IsGamePausedOrModalOpen = false;

        // ArenaGenerator'ın sabitlediği Random zincirini kırıp %100 benzersiz yeni bir harita Seed'i üret!
        Random.InitState(System.Guid.NewGuid().GetHashCode());
        if (GameSessionManager.Instance != null && (!GameSessionManager.Instance.isMultiplayer || (NetworkManager.Instance != null && NetworkManager.Instance.isRoomHost)))
        {
            int previousSeed = GameSessionManager.Instance.sharedMapSeed;
            int newSeed = Random.Range(10000, 999999);
            if (newSeed == previousSeed)
                newSeed = (newSeed + Random.Range(137, 89999)) % 900000 + 10000;

            GameSessionManager.Instance.sharedMapSeed = newSeed;
        }

        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    public void OnClickReturnToLobby()
    {
        if (NetworkManager.Instance != null)
            NetworkManager.Instance.LeaveRoomAndShutdown();
        UnityEngine.SceneManagement.SceneManager.LoadScene("Scene_MainMenu");
    }

    private void EnsureReviveAndGameOverUIExists()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        // 1. ALT EKRAN REVIVE & KNOCKDOWN BARI (Sahnedeki Gerçek Obje)
        if (reviveHudContainer == null)
        {
            Transform existingRev = canvas.transform.Find("ReviveHUD_Container");
            if (existingRev != null) reviveHudContainer = existingRev.gameObject;
        }
        if (reviveHudContainer == null)
        {
            reviveHudContainer = new GameObject("ReviveHUD_Container");
            reviveHudContainer.transform.SetParent(canvas.transform, false);
            RectTransform rt = reviveHudContainer.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 95f);
            rt.sizeDelta = new Vector2(440f, 68f);

            Image bg = reviveHudContainer.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.09f, 0.14f, 0.92f);

            GameObject promptObj = new GameObject("RevivePromptText");
            promptObj.transform.SetParent(reviveHudContainer.transform, false);
            RectTransform pRT = promptObj.AddComponent<RectTransform>();
            pRT.anchorMin = new Vector2(0f, 0.54f);
            pRT.anchorMax = new Vector2(1f, 0.96f);
            pRT.offsetMin = new Vector2(12f, 0f);
            pRT.offsetMax = new Vector2(-12f, 0f);
            revivePromptText = promptObj.AddComponent<TextMeshProUGUI>();
            revivePromptText.fontSize = 18f;
            revivePromptText.alignment = TextAlignmentOptions.Center;
            revivePromptText.color = Color.white;

            GameObject barObj = new GameObject("ReviveProgressBar");
            barObj.transform.SetParent(reviveHudContainer.transform, false);
            RectTransform bRT = barObj.AddComponent<RectTransform>();
            bRT.anchorMin = new Vector2(0.04f, 0.12f);
            bRT.anchorMax = new Vector2(0.96f, 0.48f);
            bRT.offsetMin = Vector2.zero;
            bRT.offsetMax = Vector2.zero;
            Image bBg = barObj.AddComponent<Image>();
            bBg.color = new Color(0.16f, 0.18f, 0.22f, 1f);

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(barObj.transform, false);
            RectTransform fRT = fillObj.AddComponent<RectTransform>();
            fRT.anchorMin = Vector2.zero;
            fRT.anchorMax = Vector2.one;
            fRT.offsetMin = Vector2.zero;
            fRT.offsetMax = Vector2.zero;
            reviveBarFillImage = fillObj.AddComponent<Image>();
            reviveBarFillImage.color = new Color(0.2f, 0.92f, 0.42f, 1f);

            reviveProgressBar = barObj.AddComponent<Slider>();
            reviveProgressBar.interactable = false;
            reviveProgressBar.fillRect = fRT;
            reviveProgressBar.targetGraphic = reviveBarFillImage;

            GameObject timerObj = new GameObject("ReviveTimerText");
            timerObj.transform.SetParent(barObj.transform, false);
            RectTransform tRT = timerObj.AddComponent<RectTransform>();
            tRT.anchorMin = Vector2.zero;
            tRT.anchorMax = Vector2.one;
            tRT.offsetMin = Vector2.zero;
            tRT.offsetMax = Vector2.zero;
            reviveTimerText = timerObj.AddComponent<TextMeshProUGUI>();
            reviveTimerText.fontSize = 14f;
            reviveTimerText.fontStyle = FontStyles.Bold;
            reviveTimerText.alignment = TextAlignmentOptions.Center;
            reviveTimerText.color = Color.white;

            reviveHudContainer.SetActive(false);
        }

        // 2. SPECTATOR (İZLEYİCİ) BİLGİ YAZISI
        if (spectatorInfoText == null)
        {
            Transform existingSpec = canvas.transform.Find("SpectatorInfo_Text");
            if (existingSpec != null) spectatorInfoText = existingSpec.GetComponent<TextMeshProUGUI>();
        }
        if (spectatorInfoText == null)
        {
            GameObject specObj = new GameObject("SpectatorInfo_Text");
            specObj.transform.SetParent(canvas.transform, false);
            RectTransform sRT = specObj.AddComponent<RectTransform>();
            sRT.anchorMin = new Vector2(0.5f, 0f);
            sRT.anchorMax = new Vector2(0.5f, 0f);
            sRT.pivot = new Vector2(0.5f, 0f);
            sRT.anchoredPosition = new Vector2(0f, 110f);
            sRT.sizeDelta = new Vector2(680f, 44f);
            spectatorInfoText = specObj.AddComponent<TextMeshProUGUI>();
            spectatorInfoText.fontSize = 21f;
            spectatorInfoText.fontStyle = FontStyles.Bold;
            spectatorInfoText.alignment = TextAlignmentOptions.Center;
            spectatorInfoText.color = new Color(1f, 0.88f, 0.35f, 1f);
            specObj.SetActive(false);
        }

        // 3. GAME OVER (OYUN SONU) GERÇEK PANELİ
        if (gameOverModalPanel == null)
        {
            Transform existingGO = canvas.transform.Find("GameOver_ModalPanel");
            if (existingGO != null) gameOverModalPanel = existingGO.gameObject;
        }
        if (gameOverModalPanel == null)
        {
            gameOverModalPanel = new GameObject("GameOver_ModalPanel");
            gameOverModalPanel.transform.SetParent(canvas.transform, false);
            RectTransform goRT = gameOverModalPanel.AddComponent<RectTransform>();
            goRT.anchorMin = new Vector2(0.5f, 0.5f);
            goRT.anchorMax = new Vector2(0.5f, 0.5f);
            goRT.pivot = new Vector2(0.5f, 0.5f);
            goRT.anchoredPosition = Vector2.zero;
            goRT.sizeDelta = new Vector2(620f, 430f);

            Image goBg = gameOverModalPanel.AddComponent<Image>();
            goBg.color = new Color(0.06f, 0.08f, 0.12f, 0.96f);

            GameObject titleObj = new GameObject("GameOverTitleText");
            titleObj.transform.SetParent(gameOverModalPanel.transform, false);
            RectTransform tRT = titleObj.AddComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0f, 0.80f);
            tRT.anchorMax = new Vector2(1f, 0.96f);
            tRT.offsetMin = Vector2.zero;
            tRT.offsetMax = Vector2.zero;
            gameOverTitleText = titleObj.AddComponent<TextMeshProUGUI>();
            gameOverTitleText.fontSize = 32f;
            gameOverTitleText.fontStyle = FontStyles.Bold;
            gameOverTitleText.alignment = TextAlignmentOptions.Center;
            gameOverTitleText.color = new Color(1f, 0.32f, 0.32f, 1f);

            GameObject sumObj = new GameObject("GameOverSummaryText");
            sumObj.transform.SetParent(gameOverModalPanel.transform, false);
            RectTransform sumRT = sumObj.AddComponent<RectTransform>();
            sumRT.anchorMin = new Vector2(0.08f, 0.26f);
            sumRT.anchorMax = new Vector2(0.92f, 0.76f);
            sumRT.offsetMin = Vector2.zero;
            sumRT.offsetMax = Vector2.zero;
            gameOverSummaryText = sumObj.AddComponent<TextMeshProUGUI>();
            gameOverSummaryText.fontSize = 19f;
            gameOverSummaryText.alignment = TextAlignmentOptions.Left;
            gameOverSummaryText.color = Color.white;

            playAgainButton = CreateGameOverButton(gameOverModalPanel.transform, "Btn_PlayAgain", "BTN_PLAY_AGAIN", new Vector2(-115f, -155f));
            returnToLobbyButton = CreateGameOverButton(gameOverModalPanel.transform, "Btn_ReturnLobby", "BTN_RETURN_LOBBY", new Vector2(115f, -155f));

            gameOverModalPanel.SetActive(false);
        }

        if (playAgainButton != null)
        {
            playAgainButton.onClick.RemoveListener(OnClickPlayAgain);
            playAgainButton.onClick.AddListener(OnClickPlayAgain);
        }
        if (returnToLobbyButton != null)
        {
            returnToLobbyButton.onClick.RemoveListener(OnClickReturnToLobby);
            returnToLobbyButton.onClick.AddListener(OnClickReturnToLobby);
        }
    }

    private Button CreateGameOverButton(Transform parent, string objName, string locKey, Vector2 anchoredPos)
    {
        GameObject btnObj = new GameObject(objName);
        btnObj.transform.SetParent(parent, false);
        RectTransform rt = btnObj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(200f, 46f);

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
        tmp.fontSize = 16.5f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.12f, 0.12f, 0.12f, 1f);

        LocalizedText loc = txtObj.AddComponent<LocalizedText>();
        loc.SetKey(locKey);
        return btn;
    }
    private void UpdateLowHealthHeartbeatVignette()
    {
        if (lowHealthVignetteImage == null)
        {
            EnsureLowHealthVignetteExists();
            if (lowHealthVignetteImage == null) return;
        }

        damageTakenFlashAlpha = Mathf.MoveTowards(damageTakenFlashAlpha, 0f, Time.unscaledDeltaTime * 2.2f);

        float hpRatio = (localPlayer != null && localPlayer.maxHealth > 0f && !localPlayer.isDead)
            ? Mathf.Clamp01(localPlayer.currentHealth / localPlayer.maxHealth)
            : 1f;

        float targetAlpha = damageTakenFlashAlpha;

        // Can %35'in altına düştüğünde veya yerde Knockdown iken gerçekçi Kalp Atışı (Lub-Dub) ritmiyle ekran kenarları kızarır!
        if (localPlayer != null && !localPlayer.isDead && (hpRatio <= lowHealthThresholdRatio || localPlayer.isKnockedDown))
        {
            float severity = localPlayer.isKnockedDown
                ? 0.85f
                : Mathf.Clamp01(1f - (hpRatio / Mathf.Max(0.05f, lowHealthThresholdRatio)));

            // Can azaldıkça kalp atışı hızlanır
            float heartSpeed = Mathf.Lerp(5.5f, 11.0f, severity);
            float t = Time.unscaledTime * heartSpeed;

            // Gerçek kalp atışı çift vuruş dalgası (Lub-Dub)
            float lub = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t)), 4f);
            float dub = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t - 0.85f)), 6f) * 0.65f;
            float heartbeatPulse = Mathf.Clamp01(lub + dub);

            float lowHpAlpha = Mathf.Lerp(0.18f, 0.78f, severity) * (0.45f + 0.55f * heartbeatPulse);
            targetAlpha = Mathf.Max(targetAlpha, lowHpAlpha);
        }

        bool shouldBeActive = targetAlpha > 0.005f && !isGameOverShown;
        if (lowHealthVignetteImage.gameObject.activeSelf != shouldBeActive)
            lowHealthVignetteImage.gameObject.SetActive(shouldBeActive);

        if (shouldBeActive)
        {
            lowHealthVignetteImage.color = new Color(0.88f, 0.05f, 0.08f, Mathf.Clamp01(targetAlpha));
        }
    }

    private void EnsureLowHealthVignetteExists()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        if (lowHealthVignetteImage == null)
        {
            Transform existing = canvas.transform.Find("LowHealthVignette_HUD");
            if (existing != null) lowHealthVignetteImage = existing.GetComponent<Image>();
        }

        if (lowHealthVignetteImage == null)
        {
            GameObject vigObj = new GameObject("LowHealthVignette_HUD");
            vigObj.transform.SetParent(canvas.transform, false);
            vigObj.transform.SetAsFirstSibling(); // Diğer UI yazı ve panellerinin altında dursun, hiçbir butonu engellemesin

            RectTransform rt = vigObj.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            lowHealthVignetteImage = vigObj.AddComponent<Image>();
            lowHealthVignetteImage.sprite = GetOrCreateRadialVignetteSprite();
            lowHealthVignetteImage.color = new Color(0.88f, 0.05f, 0.08f, 0f);
            lowHealthVignetteImage.raycastTarget = false;
            vigObj.SetActive(false);
        }
    }

    private static Sprite GetOrCreateRadialVignetteSprite()
    {
        if (cachedVignetteSprite != null) return cachedVignetteSprite;

        int res = 128;
        Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[res * res];
        for (int y = 0; y < res; y++)
        {
            float ny = ((y / (float)(res - 1)) - 0.5f) * 2f;
            for (int x = 0; x < res; x++)
            {
                float nx = ((x / (float)(res - 1)) - 0.5f) * 2f;
                // Ekranın ortası (%100 şeffaf), sadece köşeler ve kenarlar yumuşak geçişli kırmızı!
                float edgeDist = Mathf.Sqrt(nx * nx + ny * ny);
                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((edgeDist - 0.52f) / 0.62f));
                pixels[y * res + x] = new Color(1f, 1f, 1f, alpha * alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        cachedVignetteSprite = Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f));
        return cachedVignetteSprite;
    }

    private void EnsureJackpotRewardUIExists()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        if (jackpotRewardPanel == null)
        {
            Transform existing = canvas.transform.Find("JackpotReward_HUD");
            if (existing != null) jackpotRewardPanel = existing.gameObject;
        }

        if (jackpotRewardPanel == null)
        {
            jackpotRewardPanel = new GameObject("JackpotReward_HUD");
            jackpotRewardPanel.transform.SetParent(canvas.transform, false);
            RectTransform pRT = jackpotRewardPanel.AddComponent<RectTransform>();
            pRT.anchorMin = new Vector2(0.5f, 0.82f);
            pRT.anchorMax = new Vector2(0.5f, 0.82f);
            pRT.pivot = new Vector2(0.5f, 0.5f);
            pRT.anchoredPosition = Vector2.zero;
            pRT.sizeDelta = new Vector2(750f, 130f);

            Image pBg = jackpotRewardPanel.AddComponent<Image>();
            pBg.color = new Color(0.06f, 0.08f, 0.12f, 0.95f); // Şık, koyu arka plan

            GameObject txtObj = new GameObject("RewardText");
            txtObj.transform.SetParent(jackpotRewardPanel.transform, false);
            RectTransform tRT = txtObj.AddComponent<RectTransform>();
            tRT.anchorMin = Vector2.zero;
            tRT.anchorMax = Vector2.one;
            tRT.offsetMin = new Vector2(10f, 10f);
            tRT.offsetMax = new Vector2(-10f, -10f);

            jackpotRewardText = txtObj.AddComponent<TextMeshProUGUI>();
            jackpotRewardText.alignment = TextAlignmentOptions.Center;
            jackpotRewardText.fontSize = 24f;
            jackpotRewardText.color = Color.white;

            jackpotRewardPanel.SetActive(false);
        }
        else if (jackpotRewardText == null)
        {
            jackpotRewardText = jackpotRewardPanel.GetComponentInChildren<TextMeshProUGUI>(true);
        }
    }

    public static void ShowJackpotRewardUI(string symbolName, JackpotRarity rarity)
    {
        UIManager targetUI = uiInstance != null ? uiInstance : instanceRef;
        if (targetUI == null) return;

        targetUI.EnsureJackpotRewardUIExists();
        if (targetUI.jackpotRewardPanel == null || targetUI.jackpotRewardText == null) return;

        string colorHex = "#F5ECD7";
        string rarityName = "SIRADAN";
        switch (rarity)
        {
            case JackpotRarity.Common: colorHex = "#F5ECD7"; rarityName = "SIRADAN"; break;
            case JackpotRarity.Rare: colorHex = "#4DA6FF"; rarityName = "ENDER"; break;
            case JackpotRarity.Epic: colorHex = "#C864FF"; rarityName = "NADİR"; break;
            case JackpotRarity.Legendary: colorHex = "#FFD700"; rarityName = "EFSANEVİ"; break;
        }

        LocalizationManager.EnsureFontSupportForText(targetUI.jackpotRewardText);
        targetUI.jackpotRewardText.text = $"<size=75%><b><color={colorHex}>★ {rarityName} JACKPOT KAZANILDI ★</color></b></size>\n<size=115%><b>{symbolName}</b></size>";

        targetUI.jackpotRewardPanel.SetActive(true);
        UIJuiceAnimator.AnimatePanelOpen(targetUI.jackpotRewardPanel);
        jackpotRewardTimer = 4.5f;
    }

    private void EnsureJackpotUIExists()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        // 1. [E] KOLU ÇEK Etkileşim Kutusu (Ekranın Alt-Orta Kısmında Çok Net Okunur)
        if (jackpotInteractPromptPanel == null)
        {
            Transform existingPrompt = canvas.transform.Find("JackpotInteractPrompt_HUD");
            if (existingPrompt != null) jackpotInteractPromptPanel = existingPrompt.gameObject;
        }
        if (jackpotInteractPromptPanel == null)
        {
            jackpotInteractPromptPanel = new GameObject("JackpotInteractPrompt_HUD");
            jackpotInteractPromptPanel.transform.SetParent(canvas.transform, false);
            RectTransform rt = jackpotInteractPromptPanel.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 175f);
            rt.sizeDelta = new Vector2(600f, 74f);

            Image bg = jackpotInteractPromptPanel.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.09f, 0.14f, 0.93f);
            bg.raycastTarget = false;

            GameObject txtObj = new GameObject("PromptText");
            txtObj.transform.SetParent(jackpotInteractPromptPanel.transform, false);
            RectTransform tRT = txtObj.AddComponent<RectTransform>();
            tRT.anchorMin = Vector2.zero;
            tRT.anchorMax = Vector2.one;
            tRT.offsetMin = new Vector2(12f, 6f);
            tRT.offsetMax = new Vector2(-12f, -6f);

            jackpotInteractPromptText = txtObj.AddComponent<TextMeshProUGUI>();
            LocalizationManager.EnsureFontSupportForText(jackpotInteractPromptText);
            jackpotInteractPromptText.fontSize = 19f;
            jackpotInteractPromptText.alignment = TextAlignmentOptions.Center;
            jackpotInteractPromptText.color = Color.white;
            jackpotInteractPromptText.raycastTarget = false;

            jackpotInteractPromptPanel.SetActive(false);
        }
        else if (jackpotInteractPromptText == null)
        {
            jackpotInteractPromptText = jackpotInteractPromptPanel.GetComponentInChildren<TextMeshProUGUI>(true);
        }

        // 2. Çıkan Özelliği Gösteren Üst-Orta Bildirim Paneli
        if (jackpotRewardBannerPanel == null)
        {
            Transform existingBanner = canvas.transform.Find("JackpotRewardBanner_HUD");
            if (existingBanner != null) jackpotRewardBannerPanel = existingBanner.gameObject;
        }
        if (jackpotRewardBannerPanel == null)
        {
            jackpotRewardBannerPanel = new GameObject("JackpotRewardBanner_HUD");
            jackpotRewardBannerPanel.transform.SetParent(canvas.transform, false);
            RectTransform rt = jackpotRewardBannerPanel.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -125f);
            rt.sizeDelta = new Vector2(760f, 112f);

            Image bg = jackpotRewardBannerPanel.AddComponent<Image>();
            bg.color = new Color(0.07f, 0.10f, 0.16f, 0.95f);
            bg.raycastTarget = false;

            GameObject txtObj = new GameObject("RewardBannerText");
            txtObj.transform.SetParent(jackpotRewardBannerPanel.transform, false);
            RectTransform tRT = txtObj.AddComponent<RectTransform>();
            tRT.anchorMin = Vector2.zero;
            tRT.anchorMax = Vector2.one;
            tRT.offsetMin = new Vector2(16f, 10f);
            tRT.offsetMax = new Vector2(-16f, -10f);

            jackpotRewardBannerText = txtObj.AddComponent<TextMeshProUGUI>();
            LocalizationManager.EnsureFontSupportForText(jackpotRewardBannerText);
            jackpotRewardBannerText.fontSize = 22f;
            jackpotRewardBannerText.alignment = TextAlignmentOptions.Center;
            jackpotRewardBannerText.color = Color.white;
            jackpotRewardBannerText.raycastTarget = false;

            jackpotRewardBannerPanel.SetActive(false);
        }
        else if (jackpotRewardBannerText == null)
        {
            jackpotRewardBannerText = jackpotRewardBannerPanel.GetComponentInChildren<TextMeshProUGUI>(true);
        }
    }

    public static void SetJackpotInteractPrompt(bool show, int cost = 0, int sharedGold = 0, float cPct = 0f, float rPct = 0f, float ePct = 0f, float lPct = 0f, float luck = 0f, string customStatus = "")
    {
        if (instanceRef == null) return;
        instanceRef.EnsureJackpotUIExists();
        if (instanceRef.jackpotInteractPromptPanel == null) return;

        if (!show || IsGamePausedOrModalOpen)
        {
            if (instanceRef.jackpotInteractPromptPanel.activeSelf)
                instanceRef.jackpotInteractPromptPanel.SetActive(false);
            return;
        }

        if (!instanceRef.jackpotInteractPromptPanel.activeSelf)
            instanceRef.jackpotInteractPromptPanel.SetActive(true);

        if (instanceRef.jackpotInteractPromptText != null)
        {
            LocalizationManager.EnsureFontSupportForText(instanceRef.jackpotInteractPromptText);
            if (!string.IsNullOrEmpty(customStatus))
            {
                instanceRef.jackpotInteractPromptText.text = customStatus;
            }
            else
            {
                string priceCol = sharedGold >= cost ? "#FFE047" : "#FF6B6B";
                string goldUnitName = MetaProgressionManager.IsSingleplayerMode() ? "Altın" : "Ortak Altın";
                string luckLine = $"<size=72%><color=#F2E8D1>Sıradan %{cPct:0}</color> | <color=#55B8FF>Ender %{rPct:0}</color> | <color=#D46BFF>Nadir %{ePct:0}</color> | <color=#FFD700>Efsanevi %{lPct:0}</color> <color=#6BFF8E>(Şans: +{luck:0})</color></size>";
                instanceRef.jackpotInteractPromptText.text = $"<b><color=#7CE8FF>[E]</color> <color={priceCol}>JACKPOT KOLUNU ÇEK — {cost} Ortak Altın</color></b>\n{luckLine}";
            }
        }
    }

    public static void ShowJackpotRewardScreenBanner(string symbolName, JackpotRarity rarity, bool isTeamReward, string spinnerPlayerName = "")
    {
        if (instanceRef == null) return;
        instanceRef.EnsureJackpotUIExists();
        if (instanceRef.jackpotRewardBannerPanel == null || instanceRef.jackpotRewardBannerText == null) return;

        string rarityHex = rarity switch
        {
            JackpotRarity.Legendary => "#FFD700",
            JackpotRarity.Epic => "#C864FF",
            JackpotRarity.Rare => "#4DA6FF",
            _ => "#E2E5EA"
        };

        string rarityTitle = rarity switch
        {
            JackpotRarity.Legendary => "EFSANEVİ JACKPOT!",
            JackpotRarity.Epic => "NADİR JACKPOT!",
            JackpotRarity.Rare => "ENDER JACKPOT!",
            _ => "SIRADAN JACKPOT"
        };

        string scopeBadge = isTeamReward
            ? "<color=#6BFF8E>[TÜM TAKIMA ETKİ EDER]</color>"
            : "<color=#FFE047>[SADECE SANA ÖZEL]</color>";

        string whoPulled = !string.IsNullOrEmpty(spinnerPlayerName) ? $" <size=80%><color=#B0C4DE>({spinnerPlayerName})</color></size>" : "";

        LocalizationManager.EnsureFontSupportForText(instanceRef.jackpotRewardBannerText);
        instanceRef.jackpotRewardBannerText.text =
            $"<size=78%><b><color={rarityHex}>★ {rarityTitle} ★</color></b>  {scopeBadge}{whoPulled}</size>\n" +
            $"<size=112%><b><color=#FFFFFF>{symbolName}</color></b></size>";

        instanceRef.jackpotRewardBannerPanel.SetActive(true);
        UIJuiceAnimator.AnimatePanelOpen(instanceRef.jackpotRewardBannerPanel);
        instanceRef.jackpotRewardBannerTimer = 4.5f;
    }

    private Image killStreakSkullIconImage;
    private Image killStreakGoldBonusIconImage;
    private TextMeshProUGUI killStreakBonusValueText;

    private void EnsureKillStreakUIExists()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        if (killStreakContainer == null)
        {
            Transform existing = canvas.transform.Find("KillStreak_HUD");
            if (existing != null) killStreakContainer = existing.gameObject;
        }

        if (killStreakContainer == null)
        {
            killStreakContainer = new GameObject("KillStreak_HUD");
            killStreakContainer.transform.SetParent(canvas.transform, false);
            RectTransform rt = killStreakContainer.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-24f, -138f);
            rt.sizeDelta = new Vector2(340f, 68f);

            Image bg = killStreakContainer.AddComponent<Image>();
            bg.color = new Color(0.10f, 0.06f, 0.08f, 0.90f);
            bg.raycastTarget = false;

            GameObject txtObj = new GameObject("StreakText");
            txtObj.transform.SetParent(killStreakContainer.transform, false);
            RectTransform tRT = txtObj.AddComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0f, 0.48f);
            tRT.anchorMax = new Vector2(1f, 0.94f);
            tRT.offsetMin = new Vector2(115f, 0f);
            tRT.offsetMax = new Vector2(-18f, 0f);

            killStreakTitleText = txtObj.AddComponent<TextMeshProUGUI>();
            LocalizationManager.EnsureFontSupportForText(killStreakTitleText);
            killStreakTitleText.fontSize = 18.5f;
            killStreakTitleText.fontStyle = FontStyles.Bold;
            killStreakTitleText.alignment = TextAlignmentOptions.MidlineRight;
            killStreakTitleText.color = Color.white;
            killStreakTitleText.raycastTarget = false;

            GameObject barObj = new GameObject("StreakTimerBar");
            barObj.transform.SetParent(killStreakContainer.transform, false);
            RectTransform bRT = barObj.AddComponent<RectTransform>();
            bRT.anchorMin = new Vector2(0.04f, 0.08f);
            bRT.anchorMax = new Vector2(0.96f, 0.22f);
            bRT.offsetMin = Vector2.zero;
            bRT.offsetMax = Vector2.zero;

            Image bBg = barObj.AddComponent<Image>();
            bBg.color = new Color(0.2f, 0.2f, 0.2f, 0.8f);

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(barObj.transform, false);
            RectTransform fRT = fillObj.AddComponent<RectTransform>();
            fRT.anchorMin = Vector2.zero;
            fRT.anchorMax = Vector2.one;
            fRT.offsetMin = Vector2.zero;
            fRT.offsetMax = Vector2.zero;

            killStreakBarFill = fillObj.AddComponent<Image>();
            killStreakBarFill.color = new Color(1f, 0.55f, 0.1f, 1f);

            killStreakTimerBar = barObj.AddComponent<Slider>();
            killStreakTimerBar.interactable = false;
            killStreakTimerBar.fillRect = fRT;
            killStreakTimerBar.minValue = 0f;
            killStreakTimerBar.maxValue = 1f;

            killStreakContainer.SetActive(false);
        }
        else
        {
            RectTransform rt = killStreakContainer.GetComponent<RectTransform>();
            if (rt != null && Mathf.Abs(rt.anchoredPosition.y - (-108f)) < 5f)
            {
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -138f);
            }

            if (killStreakTitleText == null) killStreakTitleText = killStreakContainer.transform.Find("StreakText")?.GetComponent<TextMeshProUGUI>();
            if (killStreakTitleText != null)
            {
                RectTransform tRT = killStreakTitleText.GetComponent<RectTransform>();
                tRT.anchorMin = new Vector2(0f, 0.48f);
                tRT.anchorMax = new Vector2(1f, 0.94f);
                tRT.offsetMin = new Vector2(115f, 0f);
                tRT.offsetMax = new Vector2(-18f, 0f);
                killStreakTitleText.alignment = TextAlignmentOptions.MidlineRight;
            }

            if (killStreakTimerBar == null) killStreakTimerBar = killStreakContainer.GetComponentInChildren<Slider>(true);
            if (killStreakBarFill == null && killStreakTimerBar != null && killStreakTimerBar.fillRect != null)
                killStreakBarFill = killStreakTimerBar.fillRect.GetComponent<Image>();
        }

        // 1. ÜST SATIR KURU KAFA İKONU ("x11" ile "KOMBO!" arasına dinamik oturur)
        Transform skullT = killStreakContainer.transform.Find("StreakSkull_Icon");
        if (skullT == null)
        {
            GameObject skObj = new GameObject("StreakSkull_Icon", typeof(RectTransform), typeof(Image));
            skObj.transform.SetParent(killStreakContainer.transform, false);
            skullT = skObj.transform;
        }
        RectTransform skRect = skullT.GetComponent<RectTransform>();
        skRect.anchorMin = new Vector2(1f, 0.71f);
        skRect.anchorMax = new Vector2(1f, 0.71f);
        skRect.pivot = new Vector2(0.5f, 0.5f);
        skRect.sizeDelta = new Vector2(18f, 18f);

        killStreakSkullIconImage = skullT.GetComponent<Image>();
        if (killStreakSkullIconImage != null)
        {
            killStreakSkullIconImage.sprite = ChaosChanceUIThemeInstaller.GetOrCreateKillSkullIconSprite();
            killStreakSkullIconImage.color = new Color(1f, 0.85f, 0.28f, 1f);
            killStreakSkullIconImage.preserveAspect = true;
            killStreakSkullIconImage.raycastTarget = false;
        }

        // 2. SOL TARAFTAKİ KIRMIZI GEM'İN HEMEN SAĞI: "+%5" VE YANINDA ALTIN İKONU
        Transform bonusRowT = killStreakContainer.transform.Find("StreakGoldBonus_Row");
        if (bonusRowT == null)
        {
            GameObject bRow = new GameObject("StreakGoldBonus_Row", typeof(RectTransform));
            bRow.transform.SetParent(killStreakContainer.transform, false);
            bonusRowT = bRow.transform;

            GameObject bTxtObj = new GameObject("BonusPercentText", typeof(RectTransform), typeof(TextMeshProUGUI));
            bTxtObj.transform.SetParent(bonusRowT, false);
            killStreakBonusValueText = bTxtObj.AddComponent<TextMeshProUGUI>();

            GameObject gIconObj = new GameObject("BonusGoldIcon", typeof(RectTransform), typeof(Image));
            gIconObj.transform.SetParent(bonusRowT, false);
            killStreakGoldBonusIconImage = gIconObj.GetComponent<Image>();
        }
        else
        {
            if (killStreakBonusValueText == null)
                killStreakBonusValueText = bonusRowT.Find("BonusPercentText")?.GetComponent<TextMeshProUGUI>();
            if (killStreakGoldBonusIconImage == null)
                killStreakGoldBonusIconImage = bonusRowT.Find("BonusGoldIcon")?.GetComponent<Image>();
        }

        // Kırmızı cevherin (gem) hemen sağında, üst satırla aynı hizada durması için sol-üst referanslı (anchorMin/Max X = 0) ayar:
        RectTransform brRT = bonusRowT.GetComponent<RectTransform>();
        brRT.anchorMin = new Vector2(0f, 0.48f);
        brRT.anchorMax = new Vector2(0f, 0.94f);
        brRT.pivot = new Vector2(0f, 0.5f);
        brRT.anchoredPosition = new Vector2(54f, 0f);
        brRT.sizeDelta = new Vector2(78f, 26f);

        if (killStreakBonusValueText != null)
        {
            RectTransform btRT = killStreakBonusValueText.GetComponent<RectTransform>();
            btRT.anchorMin = new Vector2(0f, 0f);
            btRT.anchorMax = new Vector2(1f, 1f);
            btRT.offsetMin = Vector2.zero;
            btRT.offsetMax = new Vector2(-22f, 0f);

            LocalizationManager.EnsureFontSupportForText(killStreakBonusValueText);
            killStreakBonusValueText.fontSize = 15.5f;
            killStreakBonusValueText.fontStyle = FontStyles.Bold;
            killStreakBonusValueText.alignment = TextAlignmentOptions.MidlineLeft;
            killStreakBonusValueText.color = new Color(0.42f, 1f, 0.56f, 1f);
            killStreakBonusValueText.raycastTarget = false;
        }

        if (killStreakGoldBonusIconImage != null)
        {
            RectTransform giRT = killStreakGoldBonusIconImage.GetComponent<RectTransform>();
            giRT.anchorMin = new Vector2(1f, 0.5f);
            giRT.anchorMax = new Vector2(1f, 0.5f);
            giRT.pivot = new Vector2(1f, 0.5f);
            giRT.anchoredPosition = new Vector2(-2f, 0f);
            giRT.sizeDelta = new Vector2(19f, 19f);

            killStreakGoldBonusIconImage.preserveAspect = true;
            killStreakGoldBonusIconImage.raycastTarget = false;
            if (personalGoldIconSprite != null)
            {
                killStreakGoldBonusIconImage.sprite = personalGoldIconSprite;
                killStreakGoldBonusIconImage.color = Color.white;
            }
        }
    }

    public static void NotifyLocalKillStreak(int streakCount, int goldBonusPct)
    {
        if (instanceRef == null) return;
        instanceRef.EnsureKillStreakUIExists();
        if (streakCount >= 5)
        {
            instanceRef.killStreakPunchScale = streakCount >= 50 ? 1.28f : 1.16f;
        }
    }

    private void UpdateKillStreakHUD()
    {
        if (localPlayer == null) return;
        EnsureKillStreakUIExists();
        if (killStreakContainer == null) return;

        int streak = localPlayer.currentKillStreak;
        bool shouldShow = streak >= 5 && localPlayer.killStreakResetTimer > 0f && !IsGamePausedOrModalOpen;

        if (killStreakContainer.activeSelf != shouldShow)
            killStreakContainer.SetActive(shouldShow);

        if (!shouldShow) return;

        killStreakPunchScale = Mathf.Lerp(killStreakPunchScale, 1f, Time.unscaledDeltaTime * 10f);
        killStreakContainer.transform.localScale = Vector3.one * killStreakPunchScale;

        int bonusPct = localPlayer.GetKillStreakGoldBonusPercent();
        string titleColor = "#FFE047";
        string rankTitle = "KOMBO!";

        if (streak >= 100) { titleColor = "#FF2A2A"; rankTitle = "KIYAMET!"; }
        else if (streak >= 50) { titleColor = "#FF6B1A"; rankTitle = "KATLİAM!"; }
        else if (streak >= 25) { titleColor = "#FFB81C"; rankTitle = "SERİ İNFAZ!"; }
        else if (streak >= 10) { titleColor = "#FFE047"; rankTitle = "KOMBO!"; }

        if (killStreakTitleText != null)
        {
            // Kuru kafanın "KOMBO!" yazısına asla binmemesi için geniş <space=34px> boşluğu bırakıyoruz
            killStreakTitleText.text = $"<color={titleColor}><b>x{streak}<space=34px>{rankTitle}</b></color>";

            if (killStreakSkullIconImage != null)
            {
                // Sağdaki kelimenin gerçek piksel genişliğini ölçüp kuru kafayı tam iki kelimenin ortasındaki boşluğa koyar!
                Vector2 rankSize = killStreakTitleText.GetPreferredValues(rankTitle);
                RectTransform skRT = killStreakSkullIconImage.GetComponent<RectTransform>();
                float skullX = -18f - rankSize.x - 17f;
                skRT.anchoredPosition = new Vector2(skullX, 0f);
            }
        }

        Transform bonusRowT = killStreakContainer.transform.Find("StreakGoldBonus_Row");
        if (bonusRowT != null)
        {
            bool showBonus = bonusPct > 0;
            if (bonusRowT.gameObject.activeSelf != showBonus)
                bonusRowT.gameObject.SetActive(showBonus);

            if (showBonus)
            {
                if (killStreakBonusValueText != null)
                {
                    killStreakBonusValueText.text = $"+%{bonusPct}";
                    float textW = killStreakBonusValueText.GetPreferredValues(killStreakBonusValueText.text).x;

                    if (killStreakGoldBonusIconImage != null)
                    {
                        RectTransform giRT = killStreakGoldBonusIconImage.GetComponent<RectTransform>();
                        giRT.anchorMin = new Vector2(0f, 0.5f);
                        giRT.anchorMax = new Vector2(0f, 0.5f);
                        giRT.pivot = new Vector2(0f, 0.5f);
                        giRT.anchoredPosition = new Vector2(textW + 5f, 0f);
                    }
                }

                if (killStreakGoldBonusIconImage != null && personalGoldIconSprite != null)
                    killStreakGoldBonusIconImage.sprite = personalGoldIconSprite;
            }
        }

        if (killStreakTimerBar != null)
        {
            killStreakTimerBar.value = Mathf.Clamp01(localPlayer.killStreakResetTimer / PlayerStats.KILL_STREAK_TIMEOUT);
        }
    }

    // =========================================================================================
    // 2. CAN BARI VE 12 BUFF İKONUNU GERÇEK OBJE OLARAK BAĞLAYAN / OLUŞTURAN METOD
    // =========================================================================================
    private void EnsureModernPlayerHudAndBuffsExists()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        // Eski düz kırmızı barı sadece oyun çalışırken gizle
        if (Application.isPlaying && healthBar != null && healthBar.gameObject.activeSelf)
        {
            healthBar.gameObject.SetActive(false);
        }

        if (modernPlayerHudRoot == null)
        {
            Transform existing = canvas.transform.Find("ModernRPG_PlayerHUD");
            if (existing != null) modernPlayerHudRoot = existing.gameObject;
        }

        if (modernPlayerHudRoot == null)
        {
            modernPlayerHudRoot = new GameObject("ModernRPG_PlayerHUD");
            modernPlayerHudRoot.transform.SetParent(canvas.transform, false);
            RectTransform rootRT = modernPlayerHudRoot.AddComponent<RectTransform>();
            rootRT.anchorMin = new Vector2(1f, 0f);
            rootRT.anchorMax = new Vector2(1f, 0f);
            rootRT.pivot = new Vector2(1f, 0f);
            rootRT.anchoredPosition = new Vector2(-26f, 24f);
            rootRT.sizeDelta = new Vector2(410f, 82f);

            Image outerBorder = modernPlayerHudRoot.AddComponent<Image>();
            outerBorder.color = new Color(0.22f, 0.74f, 0.97f, 0.85f);
            outerBorder.raycastTarget = false;

            GameObject innerBgObj = new GameObject("InnerDarkSlateBg");
            innerBgObj.transform.SetParent(modernPlayerHudRoot.transform, false);
            RectTransform innerRT = innerBgObj.AddComponent<RectTransform>();
            innerRT.anchorMin = Vector2.zero;
            innerRT.anchorMax = Vector2.one;
            innerRT.offsetMin = new Vector2(2f, 2f);
            innerRT.offsetMax = new Vector2(-2f, -2f);
            Image innerBg = innerBgObj.AddComponent<Image>();
            innerBg.color = new Color(0.07f, 0.09f, 0.14f, 0.95f);
            innerBg.raycastTarget = false;

            GameObject portFrameObj = new GameObject("PortraitFrame");
            portFrameObj.transform.SetParent(innerBgObj.transform, false);
            RectTransform pfRT = portFrameObj.AddComponent<RectTransform>();
            pfRT.anchorMin = new Vector2(0f, 0.5f);
            pfRT.anchorMax = new Vector2(0f, 0.5f);
            pfRT.pivot = new Vector2(0f, 0.5f);
            pfRT.anchoredPosition = new Vector2(6f, 0f);
            pfRT.sizeDelta = new Vector2(68f, 68f);
            Image pfBg = portFrameObj.AddComponent<Image>();
            pfBg.color = new Color(0.12f, 0.16f, 0.23f, 1f);

            GameObject portImgObj = new GameObject("PortraitImage");
            portImgObj.transform.SetParent(portFrameObj.transform, false);
            RectTransform piRT = portImgObj.AddComponent<RectTransform>();
            piRT.anchorMin = Vector2.zero;
            piRT.anchorMax = Vector2.one;
            piRT.offsetMin = new Vector2(3f, 3f);
            piRT.offsetMax = new Vector2(-3f, -3f);
            hudPortraitImage = portImgObj.AddComponent<Image>();
            hudPortraitImage.preserveAspect = true;
            hudPortraitImage.color = Color.white;

            GameObject armorBadgeObj = new GameObject("HeaderInfoText");
            armorBadgeObj.transform.SetParent(innerBgObj.transform, false);
            RectTransform abRT = armorBadgeObj.AddComponent<RectTransform>();
            abRT.anchorMin = new Vector2(0f, 0.58f);
            abRT.anchorMax = new Vector2(1f, 0.94f);
            abRT.offsetMin = new Vector2(82f, 0f);
            abRT.offsetMax = new Vector2(-10f, 0f);
            hudArmorBadgeText = armorBadgeObj.AddComponent<TextMeshProUGUI>();
            LocalizationManager.EnsureFontSupportForText(hudArmorBadgeText);
            hudArmorBadgeText.fontSize = 14.5f;
            hudArmorBadgeText.fontStyle = FontStyles.Bold;
            hudArmorBadgeText.alignment = TextAlignmentOptions.BottomLeft;
            hudArmorBadgeText.color = new Color(0.48f, 0.91f, 1f, 1f);

            GameObject barTrackObj = new GameObject("HealthBarTrack");
            barTrackObj.transform.SetParent(innerBgObj.transform, false);
            RectTransform btRT = barTrackObj.AddComponent<RectTransform>();
            btRT.anchorMin = new Vector2(0f, 0.12f);
            btRT.anchorMax = new Vector2(1f, 0.54f);
            btRT.offsetMin = new Vector2(82f, 0f);
            btRT.offsetMax = new Vector2(-10f, 0f);
            Image btBg = barTrackObj.AddComponent<Image>();
            btBg.color = new Color(0.04f, 0.05f, 0.08f, 1f);

            GameObject ghostObj = new GameObject("GhostDamageFill");
            ghostObj.transform.SetParent(barTrackObj.transform, false);
            RectTransform ghRT = ghostObj.AddComponent<RectTransform>();
            ghRT.anchorMin = Vector2.zero;
            ghRT.anchorMax = Vector2.one;
            ghRT.offsetMin = new Vector2(2f, 2f);
            ghRT.offsetMax = new Vector2(-2f, -2f);
            hudGhostHealthFill = ghostObj.AddComponent<Image>();
            hudGhostHealthFill.sprite = GetOrCreateSolidWhiteSprite();
            hudGhostHealthFill.type = Image.Type.Filled;
            hudGhostHealthFill.fillMethod = Image.FillMethod.Horizontal;
            hudGhostHealthFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            hudGhostHealthFill.color = new Color(0.99f, 0.88f, 0.28f, 0.92f);

            GameObject mainFillObj = new GameObject("MainHealthFill");
            mainFillObj.transform.SetParent(barTrackObj.transform, false);
            RectTransform mfRT = mainFillObj.AddComponent<RectTransform>();
            mfRT.anchorMin = Vector2.zero;
            mfRT.anchorMax = Vector2.one;
            mfRT.offsetMin = new Vector2(2f, 2f);
            mfRT.offsetMax = new Vector2(-2f, -2f);
            hudMainHealthFill = mainFillObj.AddComponent<Image>();
            hudMainHealthFill.sprite = GetOrCreateSolidWhiteSprite();
            hudMainHealthFill.type = Image.Type.Filled;
            hudMainHealthFill.fillMethod = Image.FillMethod.Horizontal;
            hudMainHealthFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            hudMainHealthFill.color = new Color(0.94f, 0.22f, 0.24f, 1f);

            GameObject hpTxtObj = new GameObject("HealthValueText");
            hpTxtObj.transform.SetParent(barTrackObj.transform, false);
            RectTransform htRT = hpTxtObj.AddComponent<RectTransform>();
            htRT.anchorMin = Vector2.zero;
            htRT.anchorMax = Vector2.one;
            htRT.offsetMin = Vector2.zero;
            htRT.offsetMax = Vector2.zero;
            hudHealthValueText = hpTxtObj.AddComponent<TextMeshProUGUI>();
            LocalizationManager.EnsureFontSupportForText(hudHealthValueText);
            hudHealthValueText.fontSize = 15.5f;
            hudHealthValueText.fontStyle = FontStyles.Bold;
            hudHealthValueText.alignment = TextAlignmentOptions.Center;
            hudHealthValueText.color = Color.white;

            GameObject buffsObj = new GameObject("ActiveBuffIcons_Row");
            buffsObj.transform.SetParent(modernPlayerHudRoot.transform, false);
            hudBuffIconsContainer = buffsObj.AddComponent<RectTransform>();
            hudBuffIconsContainer.anchorMin = new Vector2(1f, 1f);
            hudBuffIconsContainer.anchorMax = new Vector2(1f, 1f);
            hudBuffIconsContainer.pivot = new Vector2(1f, 0f);
            hudBuffIconsContainer.anchoredPosition = new Vector2(0f, 8f);
            hudBuffIconsContainer.sizeDelta = new Vector2(450f, 44f);
        }
        else
        {
            // Sahnede zaten varsa tüm alt referansları Inspector'a otomatik bağla (Hiçbiri None kalmasın!)
            if (hudPortraitImage == null)
                hudPortraitImage = modernPlayerHudRoot.transform.Find("InnerDarkSlateBg/PortraitFrame/PortraitImage")?.GetComponent<Image>();
            if (hudArmorBadgeText == null)
                hudArmorBadgeText = modernPlayerHudRoot.transform.Find("InnerDarkSlateBg/HeaderInfoText")?.GetComponent<TextMeshProUGUI>();
            if (hudGhostHealthFill == null)
                hudGhostHealthFill = modernPlayerHudRoot.transform.Find("InnerDarkSlateBg/HealthBarTrack/GhostDamageFill")?.GetComponent<Image>();
            if (hudMainHealthFill == null)
                hudMainHealthFill = modernPlayerHudRoot.transform.Find("InnerDarkSlateBg/HealthBarTrack/MainHealthFill")?.GetComponent<Image>();
            if (hudHealthValueText == null)
                hudHealthValueText = modernPlayerHudRoot.transform.Find("InnerDarkSlateBg/HealthBarTrack/HealthValueText")?.GetComponent<TextMeshProUGUI>();
            if (hudBuffIconsContainer == null)
                hudBuffIconsContainer = modernPlayerHudRoot.transform.Find("ActiveBuffIcons_Row")?.GetComponent<RectTransform>();
        }

        // 12 Buff İkon Slotunun Tamamını Sahnede Gerçek Obje Olarak Kur / Bağla (Sonradan ikonlarını elinle değiştirebilirsin!)
        if (hudBuffIconsContainer != null)
        {
            activeBuffSlots.Clear();
            for (int i = 0; i < TrackedStoreUpgrades.Length; i++)
            {
                StoreUpgradeType uType = TrackedStoreUpgrades[i];
                BuffIconSlotUI slot = GetOrCreateSingleBuffIconSlot(hudBuffIconsContainer, uType);
                activeBuffSlots[uType] = slot;

            }

        }
    }

    private BuffIconSlotUI GetOrCreateSingleBuffIconSlot(RectTransform parent, StoreUpgradeType type)
    {
        Transform existing = parent.Find($"BuffSlot_{type}");
        if (existing != null)
        {
            Image border = existing.GetComponent<Image>();
            Image icon = existing.Find("InnerBg/SymbolIcon")?.GetComponent<Image>();
            TextMeshProUGUI lvl = existing.Find("InnerBg/LevelText")?.GetComponent<TextMeshProUGUI>();
            if (icon != null && icon.sprite == null) icon.sprite = GetOrCreateProceduralBuffSprite(type);

            return new BuffIconSlotUI
            {
                rootObj = existing.gameObject,
                iconImg = icon,
                borderImg = border,
                levelText = lvl
            };
        }

        // KENDİ KENDİNİ ÇAĞIRMAZ. Eğer sahnede henüz ikon yoksa, aşağıdan yeni bir tane üretmesini ister.
        return CreateSingleBuffIconSlot(parent, type);
    }

    private BuffIconSlotUI CreateSingleBuffIconSlot(RectTransform parent, StoreUpgradeType type)
    {
        GameObject slotObj = new GameObject($"BuffSlot_{type}");
        slotObj.transform.SetParent(parent, false);
        RectTransform rt = slotObj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.sizeDelta = new Vector2(40f, 40f);

        Color themeCol = GetBuffThemeColor(type);

        Image borderImg = slotObj.AddComponent<Image>();
        borderImg.color = new Color(themeCol.r, themeCol.g, themeCol.b, 0.90f);
        borderImg.raycastTarget = false;

        GameObject innerObj = new GameObject("InnerBg");
        innerObj.transform.SetParent(slotObj.transform, false);
        RectTransform inRT = innerObj.AddComponent<RectTransform>();
        inRT.anchorMin = Vector2.zero;
        inRT.anchorMax = Vector2.one;
        inRT.offsetMin = new Vector2(2f, 2f);
        inRT.offsetMax = new Vector2(-2f, -2f);
        Image inBg = innerObj.AddComponent<Image>();
        inBg.color = new Color(0.07f, 0.09f, 0.14f, 0.96f);
        inBg.raycastTarget = false;

        GameObject iconObj = new GameObject("SymbolIcon");
        iconObj.transform.SetParent(innerObj.transform, false);
        RectTransform icRT = iconObj.AddComponent<RectTransform>();
        icRT.anchorMin = new Vector2(0.12f, 0.24f);
        icRT.anchorMax = new Vector2(0.88f, 0.92f);
        icRT.offsetMin = Vector2.zero;
        icRT.offsetMax = Vector2.zero;
        Image icImg = iconObj.AddComponent<Image>();
        icImg.sprite = GetOrCreateProceduralBuffSprite(type);
        icImg.color = themeCol;
        icImg.preserveAspect = true;
        icImg.raycastTarget = false;

        GameObject lvlObj = new GameObject("LevelText");
        lvlObj.transform.SetParent(innerObj.transform, false);
        RectTransform lvRT = lvlObj.AddComponent<RectTransform>();
        lvRT.anchorMin = new Vector2(0f, 0f);
        lvRT.anchorMax = new Vector2(1f, 0.34f);
        lvRT.offsetMin = Vector2.zero;
        lvRT.offsetMax = Vector2.zero;
        TextMeshProUGUI lvTmp = lvlObj.AddComponent<TextMeshProUGUI>();
        lvTmp.fontSize = 11f;
        lvTmp.fontStyle = FontStyles.Bold;
        lvTmp.alignment = TextAlignmentOptions.Center;
        lvTmp.color = Color.white;
        lvTmp.raycastTarget = false;

        slotObj.SetActive(false);

        return new BuffIconSlotUI
        {
            rootObj = slotObj,
            iconImg = icImg,
            borderImg = borderImg,
            levelText = lvTmp
        };
    }
    private BuffIconSlotUI CreatePoisonDebuffSlot(RectTransform parent)
    {
        Transform existing = parent.Find("DebuffSlot_Poison");
        if (existing != null)
        {
            return new BuffIconSlotUI
            {
                rootObj = existing.gameObject,
                borderImg = existing.GetComponent<Image>(),
                iconImg = existing.Find("InnerBg/SymbolIcon")?.GetComponent<Image>(),
                levelText = existing.Find("InnerBg/LevelText")?.GetComponent<TextMeshProUGUI>()
            };
        }

        GameObject slotObj = new GameObject("DebuffSlot_Poison");
        slotObj.transform.SetParent(parent, false);
        RectTransform rt = slotObj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.sizeDelta = new Vector2(40f, 40f);

        Color poisonGreen = new Color(0.22f, 0.85f, 0.28f, 1f);

        Image borderImg = slotObj.AddComponent<Image>();
        borderImg.color = new Color(0.16f, 0.65f, 0.22f, 0.95f);
        borderImg.raycastTarget = false;

        GameObject innerObj = new GameObject("InnerBg");
        innerObj.transform.SetParent(slotObj.transform, false);
        RectTransform inRT = innerObj.AddComponent<RectTransform>();
        inRT.anchorMin = Vector2.zero;
        inRT.anchorMax = Vector2.one;
        inRT.offsetMin = new Vector2(2f, 2f);
        inRT.offsetMax = new Vector2(-2f, -2f);
        Image inBg = innerObj.AddComponent<Image>();
        inBg.color = new Color(0.06f, 0.11f, 0.08f, 0.96f);
        inBg.raycastTarget = false;

        GameObject iconObj = new GameObject("SymbolIcon");
        iconObj.transform.SetParent(innerObj.transform, false);
        RectTransform icRT = iconObj.AddComponent<RectTransform>();
        icRT.anchorMin = new Vector2(0.14f, 0.26f);
        icRT.anchorMax = new Vector2(0.86f, 0.92f);
        icRT.offsetMin = Vector2.zero;
        icRT.offsetMax = Vector2.zero;
        Image icImg = iconObj.AddComponent<Image>();
        icImg.sprite = ChaosChanceUIThemeInstaller.GetOrCreateKillSkullIconSprite();
        icImg.color = poisonGreen;
        icImg.preserveAspect = true;
        icImg.raycastTarget = false;

        GameObject lvlObj = new GameObject("LevelText");
        lvlObj.transform.SetParent(innerObj.transform, false);
        RectTransform lvRT = lvlObj.AddComponent<RectTransform>();
        lvRT.anchorMin = new Vector2(0f, 0f);
        lvRT.anchorMax = new Vector2(1f, 0.34f);
        lvRT.offsetMin = Vector2.zero;
        lvRT.offsetMax = Vector2.zero;
        TextMeshProUGUI lvTmp = lvlObj.AddComponent<TextMeshProUGUI>();
        lvTmp.fontSize = 11f;
        lvTmp.fontStyle = FontStyles.Bold;
        lvTmp.alignment = TextAlignmentOptions.Center;
        lvTmp.color = new Color(0.65f, 1f, 0.68f, 1f);
        lvTmp.raycastTarget = false;

        slotObj.SetActive(false);

        return new BuffIconSlotUI
        {
            rootObj = slotObj,
            iconImg = icImg,
            borderImg = borderImg,
            levelText = lvTmp
        };
    }
    private BuffIconSlotUI CreateDamageDebuffSlot(RectTransform parent)
    {
        Transform existing = parent.Find("DebuffSlot_DamageDown");
        if (existing != null)
        {
            return new BuffIconSlotUI
            {
                rootObj = existing.gameObject,
                borderImg = existing.GetComponent<Image>(),
                iconImg = existing.Find("InnerBg/SymbolIcon")?.GetComponent<Image>(),
                levelText = existing.Find("InnerBg/LevelText")?.GetComponent<TextMeshProUGUI>()
            };
        }

        GameObject slotObj = new GameObject("DebuffSlot_DamageDown");
        slotObj.transform.SetParent(parent, false);
        RectTransform rt = slotObj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.sizeDelta = new Vector2(40f, 40f);

        Color debuffOrange = new Color(0.95f, 0.45f, 0.12f, 1f);

        Image borderImg = slotObj.AddComponent<Image>();
        borderImg.color = new Color(0.80f, 0.32f, 0.06f, 0.95f);
        borderImg.raycastTarget = false;

        GameObject innerObj = new GameObject("InnerBg");
        innerObj.transform.SetParent(slotObj.transform, false);
        RectTransform inRT = innerObj.AddComponent<RectTransform>();
        inRT.anchorMin = Vector2.zero;
        inRT.anchorMax = Vector2.one;
        inRT.offsetMin = new Vector2(2f, 2f);
        inRT.offsetMax = new Vector2(-2f, -2f);
        Image inBg = innerObj.AddComponent<Image>();
        inBg.color = new Color(0.14f, 0.08f, 0.05f, 0.96f);
        inBg.raycastTarget = false;

        GameObject iconObj = new GameObject("SymbolIcon");
        iconObj.transform.SetParent(innerObj.transform, false);
        RectTransform icRT = iconObj.AddComponent<RectTransform>();
        icRT.anchorMin = new Vector2(0.14f, 0.26f);
        icRT.anchorMax = new Vector2(0.86f, 0.92f);
        icRT.offsetMin = Vector2.zero;
        icRT.offsetMax = Vector2.zero;
        Image icImg = iconObj.AddComponent<Image>();
        icImg.sprite = GetOrCreateProceduralBuffSprite(StoreUpgradeType.DamageMultiplier);
        icImg.color = debuffOrange;
        icImg.preserveAspect = true;
        icImg.raycastTarget = false;

        GameObject lvlObj = new GameObject("LevelText");
        lvlObj.transform.SetParent(innerObj.transform, false);
        RectTransform lvRT = lvlObj.AddComponent<RectTransform>();
        lvRT.anchorMin = new Vector2(0f, 0f);
        lvRT.anchorMax = new Vector2(1f, 0.34f);
        lvRT.offsetMin = Vector2.zero;
        lvRT.offsetMax = Vector2.zero;
        TextMeshProUGUI lvTmp = lvlObj.AddComponent<TextMeshProUGUI>();
        lvTmp.fontSize = 11f;
        lvTmp.fontStyle = FontStyles.Bold;
        lvTmp.alignment = TextAlignmentOptions.Center;
        lvTmp.color = new Color(1f, 0.72f, 0.40f, 1f);
        lvTmp.raycastTarget = false;

        slotObj.SetActive(false);

        return new BuffIconSlotUI
        {
            rootObj = slotObj,
            iconImg = icImg,
            borderImg = borderImg,
            levelText = lvTmp
        };
    }
    private void UpdateModernPlayerHudAndBuffs()
    {
        if (localPlayer == null) return;
        EnsureModernPlayerHudAndBuffsExists();
        if (modernPlayerHudRoot == null) return;

        // 1. Karakter Portresi (Kafa + Omuz Üstü Net Kadraj)
        if (hudPortraitImage != null)
        {
            hudPortraitImage.sprite = GetOrGenerateCharacterPortrait(localPlayer, true);
        }

        // 2. Gecikmeli Eriyen Ghost Bar ve Ana Can Barı Matematiği
        float maxHp = Mathf.Max(1f, localPlayer.maxHealth);
        float curHp = Mathf.Clamp(localPlayer.currentHealth, 0f, maxHp);
        float targetRatio = curHp / maxHp;

        if (lastRecordedPlayerHp < 0f) lastRecordedPlayerHp = curHp;

        // Hasar alındıysa Ghost Bar'ı 0.35sn bekletip sonra erit
        if (curHp < lastRecordedPlayerHp - 0.5f)
        {
            ghostHealthHoldTimer = 0.35f;
        }
        lastRecordedPlayerHp = curHp;

        if (hudMainHealthFill != null)
        {
            if (!defaultMainHealthCaptured)
            {
                defaultMainHealthSprite = hudMainHealthFill.sprite;
                defaultMainHealthColor = hudMainHealthFill.color;
                defaultMainHealthCaptured = true;
            }

            MushroomEffectHandler fx = localPlayer.GetComponent<MushroomEffectHandler>();
            bool poisoned = isLocalPlayerPoisoned || (fx != null && fx.IsPoisoned);

            if (poisoned)
            {
                hudMainHealthFill.sprite = ChaosChanceUIThemeInstaller.GetOrCreateBeveledBarFillSprite();
                hudMainHealthFill.color = new Color(0.18f, 0.88f, 0.25f, 1f); // Canlı zehir yeşili
                
            }
            else
            {
                hudMainHealthFill.sprite = defaultMainHealthSprite;
                hudMainHealthFill.color = defaultMainHealthColor;
            }

            hudMainHealthFill.fillAmount = targetRatio;
        }

        if (ghostHealthDisplayRatio < targetRatio)
        {
            ghostHealthDisplayRatio = targetRatio;
        }
        else if (ghostHealthDisplayRatio > targetRatio)
        {
            if (ghostHealthHoldTimer > 0f)
                ghostHealthHoldTimer -= Time.unscaledDeltaTime;
            else
                ghostHealthDisplayRatio = Mathf.MoveTowards(ghostHealthDisplayRatio, targetRatio, Time.unscaledDeltaTime * 0.55f);
        }

        if (hudGhostHealthFill != null)
            hudGhostHealthFill.fillAmount = ghostHealthDisplayRatio;

        if (hudHealthValueText != null)
            hudHealthValueText.text = $"{Mathf.CeilToInt(curHp)} / {Mathf.CeilToInt(maxHp)}";

        if (hudArmorBadgeText != null)
        {
            float mitPct = localPlayer.CalculateMitigation() * 100f;
            string charTitle = localPlayer.GetResolvedCharacterName();
            string armorUnit = LocalizationManager.Get("TAB_STAT_ARMOR_UNIT");
             hudArmorBadgeText.text = $"{charTitle}   <size=84%><color=#FFE047>[{armorUnit}: {localPlayer.armor:0} (%{mitPct:0})]</color></size>";
        }

        // 3. Satın Alınan Mağaza Güçlendirmelerini Can Barının Üstünde Yan Yana Diz
        int visibleIndex = 0;
        const int maxPerRow = 8;
        const float slotStep = 44f;

        for (int i = 0; i < TrackedStoreUpgrades.Length; i++)
        {
            StoreUpgradeType type = TrackedStoreUpgrades[i];
            if (!activeBuffSlots.TryGetValue(type, out BuffIconSlotUI slot) || slot == null) continue;

            int level = GetPlayerSkillLevel(localPlayer, type);
            if (level <= 0)
            {
                if (slot.rootObj.activeSelf) slot.rootObj.SetActive(false);
                continue;
            }

            if (!slot.rootObj.activeSelf) slot.rootObj.SetActive(true);
            slot.levelText.text = $"Lv.{level}";

            int col = visibleIndex % maxPerRow;
            int row = visibleIndex / maxPerRow;
            RectTransform rt = slot.rootObj.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(-col * slotStep, row * slotStep);
            visibleIndex++;
        }
        // 4. Aktif Mantar Zehri İkonu ve Geri Sayım (Mevcut buff ikonlarının hemen soluna dizilir)
        if (hudBuffIconsContainer != null)
        {
            MushroomEffectHandler fx = localPlayer.GetComponent<MushroomEffectHandler>();
            float poisonLeft = fx != null ? fx.RemainingPoisonTime : 0f;

            if (poisonLeft > 0f)
            {
                if (poisonDebuffSlot == null)
                    poisonDebuffSlot = CreatePoisonDebuffSlot(hudBuffIconsContainer);

                if (!poisonDebuffSlot.rootObj.activeSelf)
                    poisonDebuffSlot.rootObj.SetActive(true);

                poisonDebuffSlot.levelText.text = $"{Mathf.CeilToInt(poisonLeft)}s";

                int col = visibleIndex % maxPerRow;
                int row = visibleIndex / maxPerRow;
                RectTransform pRT = poisonDebuffSlot.rootObj.GetComponent<RectTransform>();
                pRT.anchoredPosition = new Vector2(-col * slotStep, row * slotStep);
                visibleIndex++;
            }
            else if (poisonDebuffSlot != null && poisonDebuffSlot.rootObj.activeSelf)
            {
                poisonDebuffSlot.rootObj.SetActive(false);
            }
            // 5. Aktif Mantar Hasar Azaltma İkonu ve Geri Sayım (Üst üste binince süre toplanır)
            float dmgDebuffLeft = fx != null ? fx.RemainingDamageDebuffTime : 0f;

            if (dmgDebuffLeft > 0f)
            {
                if (damageDebuffSlot == null)
                    damageDebuffSlot = CreateDamageDebuffSlot(hudBuffIconsContainer);

                if (!damageDebuffSlot.rootObj.activeSelf)
                    damageDebuffSlot.rootObj.SetActive(true);

                damageDebuffSlot.levelText.text = $"{Mathf.CeilToInt(dmgDebuffLeft)}s";

                int col = visibleIndex % maxPerRow;
                int row = visibleIndex / maxPerRow;
                RectTransform dRT = damageDebuffSlot.rootObj.GetComponent<RectTransform>();
                dRT.anchoredPosition = new Vector2(-col * slotStep, row * slotStep);
                visibleIndex++;
            }
            else if (damageDebuffSlot != null && damageDebuffSlot.rootObj.activeSelf)
            {
                damageDebuffSlot.rootObj.SetActive(false);
            }
        }
    }

    private static Color GetBuffThemeColor(StoreUpgradeType type)
    {
        return type switch
        {
            StoreUpgradeType.DamageMultiplier => new Color(1.00f, 0.38f, 0.28f, 1f),      // Kırmızı-Turuncu (Hasar)
            StoreUpgradeType.CriticalDamage => new Color(1.00f, 0.84f, 0.18f, 1f),        // Altın Sarısı (Kritik)
            StoreUpgradeType.BonusProjectileCount => new Color(1.00f, 0.72f, 0.15f, 1f),  // Kehribar (Mermi Sayısı)
            StoreUpgradeType.AttackSpeedMultiplier => new Color(0.35f, 0.92f, 1.00f, 1f), // Elektrik Turkuazı (Atak Hızı)
            StoreUpgradeType.MoveSpeed => new Color(0.45f, 0.85f, 1.00f, 1f),             // Açık Mavi (Hız)
            StoreUpgradeType.ProjectileSize => new Color(0.78f, 0.45f, 1.00f, 1f),        // Mor (Mermi Boyutu)
            StoreUpgradeType.Armor => new Color(0.55f, 0.78f, 0.98f, 1f),                 // Çelik Mavisi (Zırh)
            StoreUpgradeType.MaxHealthAndHeal => new Color(0.32f, 0.96f, 0.52f, 1f),      // Zümrüt Yeşili (Can)
            StoreUpgradeType.LifeSteal => new Color(0.96f, 0.18f, 0.38f, 1f),             // Kan Kırmızısı (Can Çalma)
            StoreUpgradeType.JumpForce => new Color(0.40f, 0.98f, 0.82f, 1f),             // Nane Turkuazı (Zıplama/Sekme)
            StoreUpgradeType.Luck => new Color(0.55f, 1.00f, 0.35f, 1f),                  // Yonca Yeşili (Şans)
            StoreUpgradeType.GoldMagnetRange => new Color(1.00f, 0.88f, 0.25f, 1f),       // Altın (Mıknatıs/Krit Şansı)
            _ => Color.white
        };
    }

    private static Sprite solidWhiteSpriteCache;
    private static Sprite GetOrCreateSolidWhiteSprite()
    {
        if (solidWhiteSpriteCache != null) return solidWhiteSpriteCache;
        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
                tex.SetPixel(x, y, Color.white);
        tex.Apply();
        solidWhiteSpriteCache = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
        return solidWhiteSpriteCache;
    }

    // 12 Mağaza Özelliği İçin Prosedürel Keskin İkon Üretici (Tasarımcısız %100 Temiz Semboller)
    private static Sprite GetOrCreateProceduralBuffSprite(StoreUpgradeType type)
    {
        if (proceduralBuffIcons.TryGetValue(type, out Sprite cached) && cached != null)
            return cached;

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
                float dist = Mathf.Sqrt(nx * nx + ny * ny);
                bool fill = false;

                switch (type)
                {
                    case StoreUpgradeType.DamageMultiplier: // Çapraz Kılıçlar
                        fill = (Mathf.Abs(nx - ny) < 0.16f && dist < 0.90f) || (Mathf.Abs(nx + ny) < 0.16f && dist < 0.90f);
                        break;
                    case StoreUpgradeType.BonusProjectileCount: // 3'lü Mermi Çizgisi
                        fill = (Mathf.Abs(nx + 0.45f) < 0.13f || Mathf.Abs(nx) < 0.13f || Mathf.Abs(nx - 0.45f) < 0.13f) &&
                               (ny > -0.65f && ny < 0.65f);
                        break;
                    case StoreUpgradeType.AttackSpeedMultiplier: // Yıldırım / Şimşek
                        fill = Mathf.Abs(nx - (ny * 0.45f) - (ny > 0 ? 0.15f : -0.15f)) < 0.22f && Mathf.Abs(ny) < 0.88f;
                        break;
                    case StoreUpgradeType.Armor: // Şövalye Kalkanı
                        fill = Mathf.Abs(nx) < (0.76f - (ny < 0 ? -ny * 0.62f : 0f)) && ny < 0.72f && ny > -0.86f;
                        break;
                    case StoreUpgradeType.MaxHealthAndHeal: // Kalın Şifa Artısı (+)
                        fill = (Mathf.Abs(nx) < 0.25f && Mathf.Abs(ny) < 0.80f) || (Mathf.Abs(ny) < 0.25f && Mathf.Abs(nx) < 0.80f);
                        break;
                    case StoreUpgradeType.LifeSteal: // Vampir Dişi / Kan Damlası
                        fill = (ny < 0f && dist < 0.62f) || (ny >= 0f && ny < 0.85f && Mathf.Abs(nx) < (0.62f * (1f - (ny / 0.85f))));
                        break;
                    case StoreUpgradeType.CriticalDamage: // Keskin Nişangah (Crosshair)
                        fill = (dist > 0.45f && dist < 0.66f) || (Mathf.Abs(nx) < 0.10f && dist < 0.92f) || (Mathf.Abs(ny) < 0.10f && dist < 0.92f);
                        break;
                    case StoreUpgradeType.MoveSpeed: // Çift İleri Hız Çavronu (>>)
                        fill = (Mathf.Abs(nx - (0.35f - Mathf.Abs(ny) * 0.8f)) < 0.17f || Mathf.Abs(nx - (-0.18f - Mathf.Abs(ny) * 0.8f)) < 0.17f) && Mathf.Abs(ny) < 0.75f;
                        break;
                    case StoreUpgradeType.JumpForce: // Çift Yukarı Zıplama Çavronu (^^)
                        fill = (Mathf.Abs(ny - (0.35f - Mathf.Abs(nx) * 0.8f)) < 0.17f || Mathf.Abs(ny - (-0.18f - Mathf.Abs(nx) * 0.8f)) < 0.17f) && Mathf.Abs(nx) < 0.75f;
                        break;
                    case StoreUpgradeType.ProjectileSize: // Büyüyen İç İçe Küre
                        fill = dist < 0.38f || (dist > 0.62f && dist < 0.84f);
                        break;
                    case StoreUpgradeType.Luck: // 4 Yapraklı Yonca / Elmas
                        fill = Vector2.Distance(new Vector2(nx, ny), new Vector2(0f, 0.38f)) < 0.30f ||
                               Vector2.Distance(new Vector2(nx, ny), new Vector2(0f, -0.38f)) < 0.30f ||
                               Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.38f, 0f)) < 0.30f ||
                               Vector2.Distance(new Vector2(nx, ny), new Vector2(0.38f, 0f)) < 0.30f;
                        break;
                    case StoreUpgradeType.GoldMagnetRange: // U-Mıknatıs
                        fill = (ny < 0.1f && dist > 0.35f && dist < 0.75f) ||
                               (ny >= 0.1f && ny < 0.75f && Mathf.Abs(Mathf.Abs(nx) - 0.55f) < 0.20f);
                        break;
                    default:
                        fill = (Mathf.Abs(nx) + Mathf.Abs(ny)) < 0.82f;
                        break;
                }

                tex.SetPixel(x, y, fill ? Color.white : clear);
            }
        }

        tex.Apply();
        Sprite spr = Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f));
        proceduralBuffIcons[type] = spr;
        return spr;
    }

    private void RefreshBossHealthBarHUD()
    {
        Enemy activeBoss = null;

        // 1. ActiveBosses listesini kontrol et
        for (int i = Enemy.ActiveBosses.Count - 1; i >= 0; i--)
        {
            Enemy candidate = Enemy.ActiveBosses[i];
            if (candidate != null && candidate.gameObject.activeInHierarchy && candidate.currentHealth > 0f)
            {
                activeBoss = candidate;
                break;
            }
        }

        // 2. Yedek Kontrol: ActiveEnemies içinde isBoss olan bir düşman varsa onu da yakala
        if (activeBoss == null)
        {
            for (int i = Enemy.ActiveEnemies.Count - 1; i >= 0; i--)
            {
                Enemy candidate = Enemy.ActiveEnemies[i];
                if (candidate != null && candidate.isBoss && candidate.gameObject.activeInHierarchy && candidate.currentHealth > 0f)
                {
                    if (!Enemy.ActiveBosses.Contains(candidate))
                        Enemy.ActiveBosses.Add(candidate);
                    activeBoss = candidate;
                    break;
                }
            }
        }

        if (activeBoss == null)
        {
            if (bossHealthBarContainer != null && bossHealthBarContainer.activeSelf)
            {
                bossHealthBarContainer.SetActive(false);
            }
            lastRecordedBossHp = -1f;
            return;
        }

        EnsureBossHealthBarExists();
        if (bossHealthBarContainer == null) return;

        if (!bossHealthBarContainer.activeSelf)
        {
            bossHealthBarContainer.SetActive(true);
            bossGhostHealthDisplayRatio = 1f;
            bossGhostHealthHoldTimer = 0f;
            lastRecordedBossHp = activeBoss.currentHealth;
        }

        Transform trackT = bossHealthBarContainer.transform.Find("InnerDarkSlateBg/HealthBarTrack");
        Image bossMainFill = trackT != null ? trackT.Find("MainHealthFill")?.GetComponent<Image>() : null;
        Image bossGhostFill = trackT != null ? trackT.Find("GhostDamageFill")?.GetComponent<Image>() : null;
        Image bossPortrait = bossHealthBarContainer.transform.Find("PortraitFrame/PortraitMask/PortraitImage")?.GetComponent<Image>();

        float maxHp = Mathf.Max(1f, activeBoss.maxHealth);
        float curHp = Mathf.Clamp(activeBoss.currentHealth, 0f, maxHp);
        float targetRatio = curHp / maxHp;

        if (lastRecordedBossHp < 0f) lastRecordedBossHp = curHp;

        if (curHp < lastRecordedBossHp - 0.1f)
        {
            bossGhostHealthHoldTimer = 0.28f;
        }
        lastRecordedBossHp = curHp;

        if (bossMainFill != null)
            bossMainFill.fillAmount = targetRatio;

        if (bossGhostHealthDisplayRatio < targetRatio)
        {
            bossGhostHealthDisplayRatio = targetRatio;
        }
        else if (bossGhostHealthDisplayRatio > targetRatio)
        {
            if (bossGhostHealthHoldTimer > 0f)
                bossGhostHealthHoldTimer -= Time.unscaledDeltaTime;
            else
                bossGhostHealthDisplayRatio = Mathf.MoveTowards(bossGhostHealthDisplayRatio, targetRatio, Time.unscaledDeltaTime * 0.65f);
        }

        if (bossGhostFill != null)
            bossGhostFill.fillAmount = bossGhostHealthDisplayRatio;

        if (bossHealthValueText != null)
            bossHealthValueText.text = $"{Mathf.CeilToInt(curHp)} / {Mathf.CeilToInt(maxHp)}";

        if (bossPortrait != null)
        {
            if (activeBoss.customBossPortrait != null)
            {
                bossPortrait.sprite = activeBoss.customBossPortrait;
                bossPortrait.color = Color.white;
                bossPortrait.enabled = true;
            }
            else
            {
                string bossKey = string.Format("{0}_{1:F3}_{2:F3}_{3:F1}_{4:F1}",
                    activeBoss.gameObject.name.Replace("(Clone)", "").Trim(),
                    activeBoss.bossPortraitHeightRatio,
                    activeBoss.bossPortraitDistanceMult,
                    activeBoss.bossPortraitPitch,
                    activeBoss.bossPortraitYawOffset);

                if (!cachedPortraitSprites.TryGetValue(bossKey, out Sprite bSpr) || bSpr == null)
                {
                    bSpr = CaptureRuntimePortraitSnapshot(activeBoss.gameObject, null, true);
                    if (bSpr != null) cachedPortraitSprites[bossKey] = bSpr;
                }

                if (bSpr != null)
                {
                    bossPortrait.sprite = bSpr;
                    bossPortrait.color = Color.white;
                    bossPortrait.enabled = true;
                }
            }
        }
    }
}



#if UNITY_EDITOR
[CustomEditor(typeof(UIManager))]
public class UIManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        UIManager ui = (UIManager)target;

        EditorGUILayout.Space(15);
        GUI.backgroundColor = new Color(0.2f, 0.85f, 0.35f);
        if (GUILayout.Button("SAHNEYE MODERN 'TAB' PANELİNİ VE BOSS BARINI KALICI OLUŞTUR / BAĞLA", GUILayout.Height(40)))
        {
            ui.BuildOrLinkPersistentTabPanel();
        }
        GUI.backgroundColor = Color.white;
    }
}
#endif