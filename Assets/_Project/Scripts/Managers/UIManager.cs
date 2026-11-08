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
    [Header("Kiþisel Maðaza Altýný & Ortak Kasa (Jackpot)")]
    public TextMeshProUGUI personalGoldText;
    public TextMeshProUGUI sharedGoldText;

    [Header("Kiþisel Can Göstergesi")]
    public Slider healthBar;
    public TextMeshProUGUI healthText;

    [Header("Oyun Sayacý")]
    public TextMeshProUGUI timerText;

    [Header("Üst Ekran Boss Can Barý (Sahnedeki Gerçek Objeler)")]
    public GameObject bossHealthBarContainer;
    public Slider bossHealthSlider;
    public TextMeshProUGUI bossNameText;
    public TextMeshProUGUI bossHealthValueText;

    [Header("TAB Modern Skor ve Ýstatistik Paneli (Sahnedeki Gerçek Objeler)")]
    public bool holdTabToShow = true;
    public GameObject tabStatsPanel;
    public Button tabCloseButton;

    [Header("TAB Sol Bölüm: 4 Gerçek Oyuncu Kartý (Ýsim + 2B Karakter Görseli + Kill)")]
    public GameObject[] tabPlayerSlotCards = new GameObject[4];
    public TextMeshProUGUI[] tabPlayerNameTexts = new TextMeshProUGUI[4];
    public Image[] tabPlayerPortraitImages = new Image[4];
    public TextMeshProUGUI[] tabPlayerKillTexts = new TextMeshProUGUI[4];

    [Header("TAB Sað Bölüm: Ýstatistikler Baþlýðý ve Listesi")]
    public TextMeshProUGUI tabStatsHeaderTitleText;
    public TextMeshProUGUI tabPersonalStatsText;
    [HideInInspector] public TextMeshProUGUI tabPlayersScoreText;

    private PlayerStats localPlayer;
    private bool isTabPanelOpen = false;
    private float nextTabRefreshTime = 0f;
    private int lastDisplayedBossWave = -1;
    private string lastDisplayedBossLang = "";
    private bool topRightGoldLayoutFixed = false;
    private readonly StringBuilder sbRight = new StringBuilder(1024);

    private static readonly Dictionary<string, Sprite> cachedPortraitSprites = new Dictionary<string, Sprite>();


    [Header("Co-op Canlandýrma (Revive), Knockdown Sayaç Barý ve Spectator UI")]
    public float reviveInteractDistance = 3.2f;
    public GameObject reviveHudContainer;
    public TextMeshProUGUI revivePromptText;
    public Slider reviveProgressBar;
    public Image reviveBarFillImage;
    public TextMeshProUGUI reviveTimerText;
    public TextMeshProUGUI spectatorInfoText;

    [Header("Game Over (Oyun Sonu) Gerçek Paneli")]
    public GameObject gameOverModalPanel;
    public TextMeshProUGUI gameOverTitleText;
    public TextMeshProUGUI gameOverSummaryText;
    public Button playAgainButton;
    public Button returnToLobbyButton;

    private PlayerStats currentReviveTarget;
    private bool wasSendingRevivePacket = false;
    private bool isGameOverShown = false;

    [Header("ESC Oyun Ýçi Duraklatma (Pause), Onay Kutusu, Ayarlar ve Crosshair")]
    public GameObject pauseMenuModalPanel;
    public Button pauseResumeButton;
    public Button pauseSettingsButton;
    public Button pauseMainMenuButton;

    public GameObject confirmLeaveModalPanel;
    public Button confirmLeaveYesButton;
    public Button confirmLeaveNoButton;

    public GameObject inGameSettingsModalPanel;

    [Header("Manuel Niþan Ekran Ortasý Crosshair (Gerçek UI Objesi)")]
    public RectTransform crosshairRoot;
    public RectTransform[] crosshairTicks = new RectTransform[4];

    public static bool IsGamePausedOrModalOpen { get; private set; } = false;
    private bool isPauseMenuOpen = false;
    private static float crosshairRecoilBloom = 0f;

    [Header("Can Azaldýðýnda Kalp Atýþý Ekran Kýzarmasý (Gerçek UI Objesi)")]
    public Image lowHealthVignetteImage;
    [Range(0.15f, 0.60f)] public float lowHealthThresholdRatio = 0.35f;
    private static Sprite cachedVignetteSprite;
    private static float damageTakenFlashAlpha = 0f;

    public static void NotifyManualShotFired()
    {
        crosshairRecoilBloom = 1f;
    }

    private void Awake()
    {
        IsGamePausedOrModalOpen = false;
        Time.timeScale = 1f;
        GameSettingsManager.Init();

        EnsureTopRightGoldFitsScreen();
        EnsureBossHealthBarExists();
        EnsureTabPanelExists();
        EnsureReviveAndGameOverUIExists();
        EnsurePauseSettingsAndCrosshairUIExists();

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

    // Sað üstteki altýn yazýsýnýn ekrandan dýþarý taþmasýný veya satýr satýr bölünmesini %100 engeller
    private void EnsureTopRightGoldFitsScreen()
    {
        if (sharedGoldText == null || topRightGoldLayoutFixed) return;
        topRightGoldLayoutFixed = true;

        RectTransform rt = sharedGoldText.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-24f, -18f);
            rt.sizeDelta = new Vector2(Mathf.Max(420f, rt.sizeDelta.x), Mathf.Max(85f, rt.sizeDelta.y));
        }

        sharedGoldText.alignment = TextAlignmentOptions.TopRight;
        sharedGoldText.textWrappingMode = TextWrappingModes.NoWrap;
        sharedGoldText.overflowMode = TextOverflowModes.Overflow;
        if (sharedGoldText.fontSize > 28f)
        {
            sharedGoldText.fontSize = 26f;
        }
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

        if (localPlayer != null && healthBar != null)
        {
            healthBar.maxValue = localPlayer.maxHealth;
            healthBar.value = localPlayer.currentHealth;

            if (healthText != null)
            {
                healthText.text = Mathf.CeilToInt(localPlayer.currentHealth).ToString() + " / " + Mathf.CeilToInt(localPlayer.maxHealth).ToString();
            }
        }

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
        CheckAndHandleGameOverState();
        UpdateLowHealthHeartbeatVignette();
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

        // Ekran Ortasý Crosshair Kontrolü (Sadece Manuel Niþan açýkken görünür, Otomatik Modda tamamen kapalýdýr)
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
                // Crosshair'ý her karede ekranýn tam merkezine (0.5, 0.5) kilitle
                crosshairRoot.anchorMin = new Vector2(0.5f, 0.5f);
                crosshairRoot.anchorMax = new Vector2(0.5f, 0.5f);
                crosshairRoot.pivot = new Vector2(0.5f, 0.5f);
                crosshairRoot.anchoredPosition = Vector2.zero;
                crosshairRoot.localScale = Vector3.one;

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

            // Tek oyunculuda zamaný durdur, Online Co-op'ta arka planda devam ettir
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
            // Oyun içi ayarlarda DÝL SEÇENEÐÝ YOK (includeLanguageRow = false)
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

    private void RefreshBossHealthBarHUD()
    {
        Enemy activeBoss = null;
        for (int i = Enemy.ActiveBosses.Count - 1; i >= 0; i--)
        {
            Enemy candidate = Enemy.ActiveBosses[i];
            if (candidate != null && candidate.currentHealth > 0f)
            {
                activeBoss = candidate;
                break;
            }
        }

        if (activeBoss == null)
        {
            if (bossHealthBarContainer != null && bossHealthBarContainer.activeSelf)
            {
                bossHealthBarContainer.SetActive(false);
                lastDisplayedBossWave = -1;
            }
            return;
        }

        if (bossHealthBarContainer == null)
            EnsureBossHealthBarExists();

        if (bossHealthBarContainer != null && !bossHealthBarContainer.activeSelf)
        {
            bossHealthBarContainer.SetActive(true);
            lastDisplayedBossWave = -1;
        }

        if (bossHealthSlider != null)
        {
            bossHealthSlider.maxValue = Mathf.Max(1f, activeBoss.maxHealth);
            bossHealthSlider.value = Mathf.Clamp(activeBoss.currentHealth, 0f, activeBoss.maxHealth);
        }

        if (bossHealthValueText != null)
        {
            int curHp = Mathf.CeilToInt(Mathf.Max(0f, activeBoss.currentHealth));
            int maxHp = Mathf.CeilToInt(Mathf.Max(1f, activeBoss.maxHealth));
            bossHealthValueText.text = $"{curHp} / {maxHp}";
        }

        if (bossNameText != null)
        {
            string curLang = LocalizationManager.CurrentLanguage;
            if (lastDisplayedBossWave != activeBoss.bossWaveNumber || lastDisplayedBossLang != curLang)
            {
                lastDisplayedBossWave = activeBoss.bossWaveNumber;
                lastDisplayedBossLang = curLang;
                LocalizationManager.EnsureFontSupportForText(bossNameText);
                bossNameText.text = LocalizationManager.Get("UI_BOSS_HEADER", activeBoss.bossWaveNumber);
            }
        }
    }

    private void RefreshCurrencyHUD()
    {
        EnsureTopRightGoldFitsScreen();

        int myPersonalGold = localPlayer != null ? localPlayer.personalGold : 0;
        int jackpotSharedGold = GameManager.Instance != null ? GameManager.Instance.sharedGold : 0;

        string linePersonal = LocalizationManager.Get("UI_PERSONAL_GOLD", myPersonalGold);
        if (linePersonal == "UI_PERSONAL_GOLD") linePersonal = $"ALTINIM: {myPersonalGold}";

        string lineShared = LocalizationManager.Get("UI_SHARED_GOLD", jackpotSharedGold);

        if (personalGoldText != null && sharedGoldText != null)
        {
            LocalizationManager.EnsureFontSupportForText(personalGoldText);
            LocalizationManager.EnsureFontSupportForText(sharedGoldText);
            personalGoldText.text = linePersonal;
            sharedGoldText.text = lineShared;
        }
        else if (sharedGoldText != null)
        {
            LocalizationManager.EnsureFontSupportForText(sharedGoldText);
            sharedGoldText.text = $"<color=#FFE047>{linePersonal}</color>\n<size=78%><color=#7CE8FF>{lineShared}</color></size>";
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

    private Sprite GetOrGenerateCharacterPortrait(PlayerStats player)
    {
        if (player == null) return null;

        CharacterData data = player.assignedCharacterData;
        if (data != null && data.characterIcon != null)
            return data.characterIcon;

        string key = data != null ? data.name : player.gameObject.name.Replace("(Clone)", "").Trim();
        if (cachedPortraitSprites.TryGetValue(key, out Sprite cached) && cached != null)
            return cached;

        GameObject sourcePrefab = (data != null && data.characterPrefab != null) ? data.characterPrefab : player.gameObject;
        Sprite generated = CaptureRuntimePortraitSnapshot(sourcePrefab, data);
        if (generated != null)
        {
            cachedPortraitSprites[key] = generated;
        }
        return generated;
    }

    private Sprite CaptureRuntimePortraitSnapshot(GameObject sourceObj, CharacterData data)
    {
        if (sourceObj == null) return null;

        GameObject studio = new GameObject("Temp_TabPortraitStudio");
        studio.transform.position = new Vector3(900f, -900f, 900f);

        GameObject clone = Instantiate(sourceObj, studio.transform);
        clone.transform.localPosition = data != null ? data.previewPositionOffset : Vector3.zero;
        clone.transform.localRotation = Quaternion.identity;
        clone.transform.localScale = Vector3.one * (data != null ? data.previewScale : 1f);
        clone.SetActive(true);

        // Partikül ve Trail'leri kapat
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
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            anim.SetFloat("InputX", 0f);
            anim.SetFloat("InputY", 0f);
            anim.SetBool("IsGrounded", true);
            anim.Update(0.08f);
        }

        Renderer[] renderers = clone.GetComponentsInChildren<Renderer>(true);
        float minY = 0f;
        float height = 2f;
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

        if (foundMesh)
        {
            minY = b.min.y - studio.transform.position.y;
            height = Mathf.Clamp(b.size.y, 0.8f, 3.5f);
        }

        float hRatio = data != null ? data.customPortraitHeightRatio : 0.78f;
        float dMult = data != null ? data.customPortraitDistanceMult : 0.55f;
        float pitch = data != null ? data.customPortraitPitch : 6f;

        GameObject lightObj = new GameObject("PortraitLight");
        lightObj.transform.SetParent(studio.transform, false);
        lightObj.transform.localEulerAngles = new Vector3(25f, -155f, 0f);
        Light l = lightObj.AddComponent<Light>();
        l.type = LightType.Directional;
        l.intensity = 1.35f;

        GameObject camObj = new GameObject("PortraitCam");
        camObj.transform.SetParent(studio.transform, false);
        camObj.transform.localPosition = new Vector3(0f, minY + (height * hRatio), height * dMult);
        camObj.transform.localEulerAngles = new Vector3(pitch, 180f, 0f);

        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.14f, 0.18f, 0.25f, 1f);
        cam.fieldOfView = 40f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 20f;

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

    [ContextMenu("SAHNEYE MODERN 'TAB' PANELÝNÝ VE BOSS BARINI KALICI OLUÞTUR / BAÐLA")]
    public void BuildOrLinkPersistentTabPanel()
    {
        EnsureTopRightGoldFitsScreen();
        EnsureBossHealthBarExists();
        EnsureTabPanelExists();
        EnsureReviveAndGameOverUIExists();
        EnsurePauseSettingsAndCrosshairUIExists();
        EnsureLowHealthVignetteExists();
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            if (tabStatsPanel != null) tabStatsPanel.SetActive(false);
            if (pauseMenuModalPanel != null) pauseMenuModalPanel.SetActive(false);
            if (confirmLeaveModalPanel != null) confirmLeaveModalPanel.SetActive(false);
            if (inGameSettingsModalPanel != null) inGameSettingsModalPanel.SetActive(false);
            EditorUtility.SetDirty(this);
            EditorSceneManager.MarkSceneDirty(gameObject.scene);
            Debug.Log("[UIManager] Tüm Oyun Ýçi Paneller (ESC Pause, Emin Misin Onay Kutusu, Ayarlar, Crosshair, TAB ve Boss Barý) hiyerarþiye gerçek obje olarak eklendi!");
        }
#endif
    }

    private void EnsurePauseSettingsAndCrosshairUIExists()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        // 1. EKRAN ORTASI MODERN CROSSHAIR (GERÇEK UI OBJESÝ)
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

            // 4 Yön Çizgisi (Üst, Alt, Sol, Sað)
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

        // 2. ESC DURAKLATMA (PAUSE) MENÜSÜ PANELÝ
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

        // 3. "ANA MENÜYE DÖNMEK ÝSTEDÝÐÝNE EMÝN MÝSÝN?" ONAY POPUP'I (EVET / HAYIR)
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

        // 4. OYUN ÝÇÝ AYARLAR PANELÝ (DÝL SEÇÝMÝ HARÝÇ TÜM AYARLAR)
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

    private void EnsureBossHealthBarExists()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        if (bossHealthBarContainer == null)
        {
            Transform existing = canvas.transform.Find("BossHealthBar_Container");
            if (existing != null) bossHealthBarContainer = existing.gameObject;
        }

        if (bossHealthBarContainer == null)
        {
            bossHealthBarContainer = new GameObject("BossHealthBar_Container");
            bossHealthBarContainer.transform.SetParent(canvas.transform, false);

            RectTransform rt = bossHealthBarContainer.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -54f);
            rt.sizeDelta = new Vector2(560f, 54f);

            Image frameBg = bossHealthBarContainer.AddComponent<Image>();
            frameBg.color = new Color(0.08f, 0.08f, 0.12f, 0.92f);

            GameObject titleObj = new GameObject("BossNameText");
            titleObj.transform.SetParent(bossHealthBarContainer.transform, false);
            RectTransform tRT = titleObj.AddComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0f, 0.56f);
            tRT.anchorMax = new Vector2(1f, 0.98f);
            tRT.offsetMin = new Vector2(10f, 0f);
            tRT.offsetMax = new Vector2(-10f, -2f);

            bossNameText = titleObj.AddComponent<TextMeshProUGUI>();
            bossNameText.fontSize = 16.5f;
            bossNameText.fontStyle = FontStyles.Bold;
            bossNameText.alignment = TextAlignmentOptions.Center;
            bossNameText.color = new Color(1f, 0.82f, 0.28f, 1f);
            bossNameText.text = "BOSS — DALGA 1";

            GameObject sliderObj = new GameObject("BossHealthSlider");
            sliderObj.transform.SetParent(bossHealthBarContainer.transform, false);
            RectTransform sRT = sliderObj.AddComponent<RectTransform>();
            sRT.anchorMin = new Vector2(0.025f, 0.10f);
            sRT.anchorMax = new Vector2(0.975f, 0.54f);
            sRT.offsetMin = Vector2.zero;
            sRT.offsetMax = Vector2.zero;

            Image sBg = sliderObj.AddComponent<Image>();
            sBg.color = new Color(0.18f, 0.05f, 0.07f, 1f);

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderObj.transform, false);
            RectTransform faRT = fillArea.AddComponent<RectTransform>();
            faRT.anchorMin = Vector2.zero;
            faRT.anchorMax = Vector2.one;
            faRT.offsetMin = new Vector2(2f, 2f);
            faRT.offsetMax = new Vector2(-2f, -2f);

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(fillArea.transform, false);
            RectTransform fRT = fillObj.AddComponent<RectTransform>();
            fRT.anchorMin = Vector2.zero;
            fRT.anchorMax = Vector2.one;
            fRT.offsetMin = Vector2.zero;
            fRT.offsetMax = Vector2.zero;

            Image fillImg = fillObj.AddComponent<Image>();
            fillImg.color = new Color(0.88f, 0.14f, 0.22f, 1f);

            bossHealthSlider = sliderObj.AddComponent<Slider>();
            bossHealthSlider.interactable = false;
            bossHealthSlider.transition = Selectable.Transition.None;
            bossHealthSlider.fillRect = fRT;
            bossHealthSlider.targetGraphic = fillImg;
            bossHealthSlider.direction = Slider.Direction.LeftToRight;
            bossHealthSlider.minValue = 0f;
            bossHealthSlider.maxValue = 2200f;
            bossHealthSlider.value = 2200f;

            GameObject valObj = new GameObject("BossHealthValueText");
            valObj.transform.SetParent(sliderObj.transform, false);
            RectTransform vRT = valObj.AddComponent<RectTransform>();
            vRT.anchorMin = Vector2.zero;
            vRT.anchorMax = Vector2.one;
            vRT.offsetMin = Vector2.zero;
            vRT.offsetMax = Vector2.zero;

            bossHealthValueText = valObj.AddComponent<TextMeshProUGUI>();
            bossHealthValueText.fontSize = 14f;
            bossHealthValueText.fontStyle = FontStyles.Bold;
            bossHealthValueText.alignment = TextAlignmentOptions.Center;
            bossHealthValueText.color = Color.white;
            bossHealthValueText.text = "2200 / 2200";
        }
        else
        {
            if (bossNameText == null)
            {
                Transform t = bossHealthBarContainer.transform.Find("BossNameText");
                if (t != null) bossNameText = t.GetComponent<TextMeshProUGUI>();
            }
            if (bossHealthSlider == null)
            {
                bossHealthSlider = bossHealthBarContainer.GetComponentInChildren<Slider>(true);
            }
            if (bossHealthValueText == null && bossHealthSlider != null)
            {
                Transform v = bossHealthSlider.transform.Find("BossHealthValueText");
                if (v != null) bossHealthValueText = v.GetComponent<TextMeshProUGUI>();
            }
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

        // DURUM 1: Yerel oyuncu tamamen ÖLDÜ -> Spectator (Ýzleyici) Kamerasý Modu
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

        // DURUM 2: Yerel oyuncu YERDE KNOCKDOWN -> 30sn Geri Sayým Barý (veya Arkadaþý R Basýyorsa 5sn Dolum Barý)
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

        // DURUM 3: Yerel oyuncu AYAKTA -> Yakýnda Yerde Knockdown Olan Takým Arkadaþý Var mý Kontrol Et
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

            StringBuilder sb = new StringBuilder(512);
            sb.AppendLine($"• <b>{LocalizationManager.Get("UI_SURVIVAL_TIME")}:</b> <color=#7CE8FF>{timeStr}</color>");
            sb.AppendLine($"• <b>{LocalizationManager.Get("TAB_KILLS_LABEL", localPlayer.killCount)}</b> <size=85%>(Team: {totalTeamKills})</size>");
            sb.AppendLine($"• <b>{LocalizationManager.Get("UI_PERSONAL_GOLD", localPlayer.personalGold)}</b> | <b>{LocalizationManager.Get("UI_SHARED_GOLD", GameManager.Instance != null ? GameManager.Instance.sharedGold : 0)}</b>");
            sb.AppendLine($"• <b>{LocalizationManager.Get("TAB_STAT_DMG_MULT")}:</b> <color=#FFE047>x{localPlayer.damageMultiplier:0.00}</color> | <b>{LocalizationManager.Get("TAB_STAT_CRIT_CHANCE")}:</b> <color=#FFE047>%{localPlayer.critChance:0.#}</color>");
            sb.AppendLine($"• <b>{LocalizationManager.Get("TAB_STAT_MAXHP")}:</b> <color=#6BFF8E>{Mathf.CeilToInt(localPlayer.maxHealth)}</color> | <b>{LocalizationManager.Get("TAB_STAT_ARMOR")}:</b> <color=#6BFF8E>{localPlayer.armor:0}</color>");
            gameOverSummaryText.text = sb.ToString();
        }
    }

    public void OnClickPlayAgain()
    {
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

        // 2. SPECTATOR (ÝZLEYÝCÝ) BÝLGÝ YAZISI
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

        // 3. GAME OVER (OYUN SONU) GERÇEK PANELÝ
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

        // Can %35'in altýna düþtüðünde veya yerde Knockdown iken gerçekçi Kalp Atýþý (Lub-Dub) ritmiyle ekran kenarlarý kýzarýr!
        if (localPlayer != null && !localPlayer.isDead && (hpRatio <= lowHealthThresholdRatio || localPlayer.isKnockedDown))
        {
            float severity = localPlayer.isKnockedDown
                ? 0.85f
                : Mathf.Clamp01(1f - (hpRatio / Mathf.Max(0.05f, lowHealthThresholdRatio)));

            // Can azaldýkça kalp atýþý hýzlanýr
            float heartSpeed = Mathf.Lerp(5.5f, 11.0f, severity);
            float t = Time.unscaledTime * heartSpeed;

            // Gerçek kalp atýþý çift vuruþ dalgasý (Lub-Dub)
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
            vigObj.transform.SetAsFirstSibling(); // Diðer UI yazý ve panellerinin altýnda dursun, hiçbir butonu engellemesin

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
                // Ekranýn ortasý (%100 þeffaf), sadece köþeler ve kenarlar yumuþak geçiþli kýrmýzý!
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
        if (GUILayout.Button("SAHNEYE MODERN 'TAB' PANELÝNÝ VE BOSS BARINI KALICI OLUÞTUR / BAÐLA", GUILayout.Height(40)))
        {
            ui.BuildOrLinkPersistentTabPanel();
        }
        GUI.backgroundColor = Color.white;
    }
}
#endif