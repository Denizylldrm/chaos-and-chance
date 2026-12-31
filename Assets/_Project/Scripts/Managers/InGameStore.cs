using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using TMPro;

public enum StoreUpgradeType
{
    ExtraSkillPrefab,
    BonusProjectileCount,
    DamageMultiplier,
    Armor,
    LifeSteal,
    JumpForce,
    Luck,
    AttackSpeedMultiplier,
    MoveSpeed,
    MaxHealthAndHeal,
    ProjectileSize,
    ProjectileSpeed,
    GoldMagnetRange,
    CriticalDamage
}

public class InGameStore : MonoBehaviour
{
    private static readonly List<InGameStore> ActiveStores = new List<InGameStore>();

    [Header("1. Ana Geliþtirme / Yetenek Türü")]
    public StoreUpgradeType upgradeType = StoreUpgradeType.BonusProjectileCount;
    public float upgradeAmount = 1f;

    [Header("2. Ýkincil (Yan / Kombo) Özellik Ayarlarý")]
    public float secondaryUpgradeAmount = 30f;
    public float secondaryIncreasePerPurchase = 15f;
    public float projectileFlightSpeedBonus = 0.35f;
    [Tooltip("Açýksa Kritik Hasar butonu atýþ süresini +sn olarak arttýrýr. Kapalýysa -sn olarak düþürür.")]
    public bool critCooldownIsPenalty = true;

    [Header("Maðaza Fiyat ve Orantýlý Artýþ Ayarlarý (Kiþisel Altýn)")]
    public string itemName = "+1 Mermi & +Can";
    public string itemNameKey = "";
    public int cost = 35;
    public int costIncreasePerPurchase = 18;
    public float proportionalCostMultiplier = 1.24f;
    public GameObject skillPrefabToGive;
    public float interactRange = 2.5f;
    public bool showOnlyClosestHologram = true;

    [Header("Kiþi Baþý Satýn Alma Sýnýrý (Varsayýlan: Sýnýrsýz)")]
    public bool isSingleUse = false;
    public int maxPurchasesPerPlayer = 999999;

    [Header("Küçük Buton ve Sabit Hologram Ayarlarý")]
    public bool autoFormatAsSmallButton = true;
    public Vector3 buttonScale = new Vector3(0.32f, 0.07f, 0.32f);
    public float hologramRiseHeight = 1.80f;
    public Color hologramColor = new Color(0.08f, 0.55f, 0.78f, 0.78f);

    [Header("Görsel Referanslar")]
    public TextMeshPro storeText;
    public Transform rotatingDisplayModel;
    public float displayRotateSpeed = 90f;
    public bool billboardTextToCamera = true;

    private readonly Dictionary<PlayerStats, int> playerPurchaseCounts = new Dictionary<PlayerStats, int>();
    private bool hasInitializedDefaults = false;

    private Transform hologramRoot;
    private Transform plateTop;
    private SpriteRenderer plateIcon;
    private float pressedUntil;
    private MarketSafeZone parentSafeZone;
    private string uniqueStoreKey;

    private int lastRenderedBoughtCount = -1;
    private int lastRenderedCost = -1;
    private bool lastRenderedCanAfford = false;
    private PlayerStats lastRenderedPlayer = null;
    private string lastRenderedLang = "";

    private const float CARD_WIDTH = 1.94f;
    private const float CARD_HEIGHT = 1.15f;
    private const float MIN_RISE_HEIGHT = 1.80f;

    private void Awake()
    {
        AutoDetectCritButtonFromName();
        ApplyBalancedStartingEconomyCosts();
        switch (upgradeType)
        {
            case StoreUpgradeType.ProjectileSize:
                secondaryUpgradeAmount = 0.12f;
                break;
            case StoreUpgradeType.CriticalDamage:
                secondaryUpgradeAmount = 0.04f;
                break;
            case StoreUpgradeType.BonusProjectileCount:
                secondaryUpgradeAmount = 20f;
                secondaryIncreasePerPurchase = 5f;
                break;
            case StoreUpgradeType.DamageMultiplier:
                secondaryUpgradeAmount = 0.12f;
                break;
            case StoreUpgradeType.MaxHealthAndHeal:
                secondaryUpgradeAmount = 6f;
                break;
            case StoreUpgradeType.LifeSteal:
                upgradeAmount = 4f;
                secondaryUpgradeAmount = 0.15f;
                break;
        }

        uniqueStoreKey = $"{upgradeType}_{gameObject.name}";
        parentSafeZone = FindAssociatedSafeZone();

        if (storeText == null)
            storeText = GetComponentInChildren<TextMeshPro>(true);

        if (!hasInitializedDefaults)
            EnsureSecondaryDefaultsIfZero();

        if (hologramRiseHeight < MIN_RISE_HEIGHT)
            hologramRiseHeight = MIN_RISE_HEIGHT;

        if (proportionalCostMultiplier < 1.05f)
            proportionalCostMultiplier = 1.24f;

        if (autoFormatAsSmallButton)
            transform.localScale = buttonScale;

        SetupHologramProjector();
    }

    private void OnValidate()
    {
        AutoDetectCritButtonFromName();
        EnsureSecondaryDefaultsIfZero();
    }

    private void AutoDetectCritButtonFromName()
    {
        string lowerName = gameObject.name.ToLowerInvariant();
        if (lowerName.Contains("crit") && upgradeType == StoreUpgradeType.GoldMagnetRange)
        {
            upgradeType = StoreUpgradeType.CriticalDamage;
            upgradeAmount = 0.35f;
            secondaryUpgradeAmount = 0.08f;
            secondaryIncreasePerPurchase = 0f;
            itemName = "+%35 Kritik Hasar & +0.08sn Atýþ Süresi";
            cost = 35;
            costIncreasePerPurchase = 20;
        }
    }

    // Erken oyunda oyuncunun 3-5 düþman keserek ilk geliþtirmelerini alabilmesini saðlayan MegaBonk fiyat dengesi
    private void ApplyBalancedStartingEconomyCosts()
    {
        proportionalCostMultiplier = 1.32f;
        switch (upgradeType)
        {
            case StoreUpgradeType.MaxHealthAndHeal:
                cost = 24; costIncreasePerPurchase = 12; break;
            case StoreUpgradeType.GoldMagnetRange:
                cost = 25; costIncreasePerPurchase = 15; break;
            case StoreUpgradeType.MoveSpeed:
                cost = 26; costIncreasePerPurchase = 15; break;
            case StoreUpgradeType.Armor:
                cost = 28; costIncreasePerPurchase = 16; break;
            case StoreUpgradeType.Luck:
                cost = 30; costIncreasePerPurchase = 18; break;
            case StoreUpgradeType.AttackSpeedMultiplier:
                cost = 32; costIncreasePerPurchase = 18; break;
            case StoreUpgradeType.ProjectileSize:
                cost = 40; costIncreasePerPurchase = 22; break;
            case StoreUpgradeType.DamageMultiplier:
                cost = 35; costIncreasePerPurchase = 20; break;
            case StoreUpgradeType.CriticalDamage:
                cost = 29; costIncreasePerPurchase = 16; break;
            case StoreUpgradeType.JumpForce:
                cost = 36; costIncreasePerPurchase = 20; break;
            case StoreUpgradeType.LifeSteal:
                cost = 38; costIncreasePerPurchase = 22; break;
            case StoreUpgradeType.BonusProjectileCount:
                cost = 60; costIncreasePerPurchase = 32; break;
            case StoreUpgradeType.ExtraSkillPrefab:
                cost = 40; costIncreasePerPurchase = 25; break;
        }
    }

    private MarketSafeZone FindAssociatedSafeZone()
    {
        MarketSafeZone zone = GetComponentInParent<MarketSafeZone>();
        if (zone != null) return zone;

        if (transform.root != null)
        {
            zone = transform.root.GetComponentInChildren<MarketSafeZone>(true);
            if (zone != null) return zone;
        }

        float bestDist = float.MaxValue;
        for (int i = 0; i < MarketSafeZone.ActiveZones.Count; i++)
        {
            MarketSafeZone candidate = MarketSafeZone.ActiveZones[i];
            if (candidate == null) continue;
            float d = Vector3.Distance(transform.position, candidate.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                zone = candidate;
            }
        }
        return zone;
    }

    private void OnEnable()
    {
        if (!ActiveStores.Contains(this))
            ActiveStores.Add(this);
    }

    private void OnDisable()
    {
        ActiveStores.Remove(this);
        if (hologramRoot != null)
            hologramRoot.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (hologramRoot != null)
            Destroy(hologramRoot.gameObject);
    }

    private static Material plateMaterial;
    private static Mesh plateMesh;

    private void SetupHologramProjector()
    {
        hologramRoot = new GameObject($"Hologram_{gameObject.name}").transform;
        hologramRoot.position = transform.position + Vector3.up * hologramRiseHeight;
        hologramRoot.gameObject.SetActive(false);
        var theme = ChaosChanceUIThemeInstaller.Instance;
        if (theme && theme.settingsPanelFrameOnly)
            AddSprite(hologramRoot, theme.settingsPanelFrameOnly, new Vector2(CARD_WIDTH, CARD_HEIGHT), 50);

        if (storeText == null)
            storeText = new GameObject("HologramText").AddComponent<TextMeshPro>();
        storeText.transform.SetParent(hologramRoot, false);
        storeText.transform.localPosition = new Vector3(0f, 0f, -0.012f);
        storeText.transform.localRotation = Quaternion.identity;
        storeText.transform.localScale = Vector3.one;
        storeText.fontSize = 1.6f;
        storeText.enableAutoSizing = true;
        storeText.fontSizeMin = 0.82f;
        storeText.fontSizeMax = 1.6f;
        storeText.alignment = TextAlignmentOptions.Center;
        storeText.textWrappingMode = TextWrappingModes.NoWrap;
        storeText.overflowMode = TextOverflowModes.Ellipsis;
        storeText.isOverlay = false;
        storeText.sortingOrder = 60;
        storeText.rectTransform.sizeDelta = new Vector2(CARD_WIDTH * 0.86f, CARD_HEIGHT * 0.77f);
        LocalizationManager.EnsureFontSupportForText(storeText);
        var renderer = storeText.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        SetupPlate();
    }

    private static SpriteRenderer AddSprite(Transform parent, Sprite sprite, Vector2 size, int order)
    {
        var image = new GameObject("Emblem").AddComponent<SpriteRenderer>();
        image.transform.SetParent(parent, false);
        image.sprite = sprite;
        image.sortingOrder = order;
        Vector3 bounds = sprite.bounds.size;
        image.transform.localScale = new Vector3(size.x / bounds.x, size.y / bounds.y, 1f);
        return image;
    }

    private void SetupPlate()
    {
        var cylinder = GetComponent<MeshRenderer>();
        if (!cylinder) return;
        if (!plateMesh)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plateMesh = cube.GetComponent<MeshFilter>().sharedMesh;
            Destroy(cube);
        }
        if (!plateMaterial)
        {
            plateMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            plateMaterial.SetFloat("_Metallic", 0.45f);
            plateMaterial.SetFloat("_Smoothness", 0.32f);
        }
        cylinder.enabled = false;
        AddPlateLayer("Base", new Vector3(1.12f, 1.08f, 1.12f), -0.70f, new Color(0.11f, 0.10f, 0.09f));
        AddPlateLayer("Rim", new Vector3(1.04f, 0.18f, 1.04f), -0.07f, new Color(0.65f, 0.46f, 0.23f));
        plateTop = AddPlateLayer("Face", new Vector3(0.94f, 0.32f, 0.94f), 0.18f, new Color(0.16f, 0.19f, 0.23f));
        var icon = UIManager.GetOrCreateProceduralBuffSprite(upgradeType);
        plateIcon = AddSprite(plateTop, icon, new Vector2(0.65f, 0.65f), 1);
        plateIcon.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        plateIcon.transform.localPosition = new Vector3(0f, 0.55f, 0f);
    }

    private Transform AddPlateLayer(string label, Vector3 size, float y, Color color)
    {
        var layer = new GameObject(label);
        layer.transform.SetParent(transform, false);
        layer.transform.localPosition = Vector3.up * y;
        layer.transform.localScale = size;
        layer.AddComponent<MeshFilter>().sharedMesh = plateMesh;
        var renderer = layer.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = plateMaterial;
        var properties = new MaterialPropertyBlock();
        properties.SetColor("_BaseColor", color);
        renderer.SetPropertyBlock(properties);
        return layer.transform;
    }

    private void UpdatePlate(PlayerStats viewer, bool nearby)
    {
        if (!plateIcon) return;
        int level = GetPurchaseCount(viewer);
        bool sold = level >= PurchaseLimit;
        bool affordable = viewer && viewer.personalGold >= GetCurrentCostForPlayer(level);
        Color state = sold ? new Color(0.52f, 0.54f, 0.57f) : !affordable ? new Color(1f, 0.47f, 0.37f) :
            nearby ? new Color(1f, 0.86f, 0.45f) : new Color(0.86f, 0.9f, 0.96f);
        float press = Mathf.Clamp01((pressedUntil - Time.unscaledTime) / 0.22f);
        plateTop.localPosition = Vector3.up * (0.18f - 0.15f * press);
        plateIcon.color = Color.Lerp(state, Color.white, press);
    }

    private void EnsureSecondaryDefaultsIfZero()
    {
        hasInitializedDefaults = true;

        if (upgradeType == StoreUpgradeType.GoldMagnetRange)
        {
            if (upgradeAmount <= 0.5f) upgradeAmount = 3f;
            if (secondaryUpgradeAmount <= 0.01f) secondaryUpgradeAmount = 8f;
            return;
        }

        if (upgradeType == StoreUpgradeType.CriticalDamage)
        {
            if (upgradeAmount <= 0.05f || upgradeAmount >= 2.5f) upgradeAmount = 0.35f;
            if (secondaryUpgradeAmount <= 0.01f) secondaryUpgradeAmount = 0.08f;
            return;
        }

        if (secondaryUpgradeAmount != 0f) return;

        switch (upgradeType)
        {
            case StoreUpgradeType.BonusProjectileCount:
                secondaryUpgradeAmount = 30f;
                secondaryIncreasePerPurchase = 15f;
                break;
            case StoreUpgradeType.ProjectileSize:
                secondaryUpgradeAmount = 0.40f;
                projectileFlightSpeedBonus = 0.35f;
                break;
            case StoreUpgradeType.Luck:
                secondaryUpgradeAmount = 1f;
                break;
            case StoreUpgradeType.JumpForce:
                secondaryUpgradeAmount = 1f;
                break;
            case StoreUpgradeType.Armor:
                secondaryUpgradeAmount = 0.25f;
                break;
            case StoreUpgradeType.LifeSteal:
                secondaryUpgradeAmount = 0.30f;
                break;
            case StoreUpgradeType.DamageMultiplier:
                secondaryUpgradeAmount = 0.20f;
                break;
            case StoreUpgradeType.AttackSpeedMultiplier:
                secondaryUpgradeAmount = 0.10f;
                break;
            case StoreUpgradeType.MoveSpeed:
                secondaryUpgradeAmount = 0.15f;
                break;
            case StoreUpgradeType.MaxHealthAndHeal:
                secondaryUpgradeAmount = 10f;
                break;
        }
    }

    [ContextMenu("Bu Butonun Ýkili Özellik Deðerlerini Otomatik Doldur")]
    public void ApplyRecommendedDualPreset()
    {
        itemNameKey = "";
        isSingleUse = false;
        maxPurchasesPerPlayer = 999999;
        ApplyBalancedStartingEconomyCosts();

        switch (upgradeType)
        {
            case StoreUpgradeType.BonusProjectileCount:
                itemName = "+1 Mermi"; upgradeAmount = 1f; secondaryUpgradeAmount = 30f; secondaryIncreasePerPurchase = 15f; break;
            case StoreUpgradeType.ProjectileSize:
                itemName = "+%25 Boyut"; upgradeAmount = 0.25f; secondaryUpgradeAmount = 0.40f; secondaryIncreasePerPurchase = 0f; projectileFlightSpeedBonus = 0.35f; break;
            case StoreUpgradeType.Luck:
                itemName = "+10 Þans (Jackpot)"; upgradeAmount = 10f; secondaryUpgradeAmount = 1f; secondaryIncreasePerPurchase = 0f; break;
            case StoreUpgradeType.JumpForce:
                itemName = "+Zýplama Kuvveti"; upgradeAmount = 1.2f; secondaryUpgradeAmount = 1f; secondaryIncreasePerPurchase = 0f; break;
            case StoreUpgradeType.Armor:
                itemName = "+15 Zýrh"; upgradeAmount = 15f; secondaryUpgradeAmount = 0.25f; secondaryIncreasePerPurchase = 0f; break;
            case StoreUpgradeType.LifeSteal:
                itemName = "+%5 Can Çalma"; upgradeAmount = 5f; secondaryUpgradeAmount = 0.30f; secondaryIncreasePerPurchase = 0f; break;
            case StoreUpgradeType.DamageMultiplier:
                itemName = "+%25 Hasar"; upgradeAmount = 0.25f; secondaryUpgradeAmount = 0.20f; secondaryIncreasePerPurchase = 0f; break;
            case StoreUpgradeType.AttackSpeedMultiplier:
                itemName = "+%25 Atak Hýzý"; upgradeAmount = 0.25f; secondaryUpgradeAmount = 0.10f; secondaryIncreasePerPurchase = 0f; break;
            case StoreUpgradeType.MoveSpeed:
                itemName = "+1.5 Hýz"; upgradeAmount = 1.5f; secondaryUpgradeAmount = 0.15f; secondaryIncreasePerPurchase = 0f; break;
            case StoreUpgradeType.MaxHealthAndHeal:
                itemName = "+40 Maksimum Can"; upgradeAmount = 40f; secondaryUpgradeAmount = 10f; secondaryIncreasePerPurchase = 0f; break;
            case StoreUpgradeType.GoldMagnetRange:
                itemName = "+3m Altýn Çekim Gücü & +%8 Kritik Þansý"; upgradeAmount = 3f; secondaryUpgradeAmount = 8f; secondaryIncreasePerPurchase = 0f; break;
            case StoreUpgradeType.CriticalDamage:
                itemName = "+%35 Kritik Hasar & +0.08sn Atýþ Süresi"; upgradeAmount = 0.35f; secondaryUpgradeAmount = 0.08f; secondaryIncreasePerPurchase = 0f; critCooldownIsPenalty = true; break;
        }
    }

    [ContextMenu("Buton ve Yazý Boyutunu Küçült (Otomatik Ayarla)")]
    public void ApplySmallButtonAndTextFormatting()
    {
        transform.localScale = buttonScale;
    }

    public int GetCurrentCostForPlayer(int boughtCount)
    {
        if (boughtCount <= 0) return cost;

        float mult = Mathf.Max(1.15f, proportionalCostMultiplier);
        float rawCost = (cost * Mathf.Pow(mult, boughtCount)) + (boughtCount * costIncreasePerPurchase * 0.55f);
        return Mathf.Max(cost + (boughtCount * 8), Mathf.RoundToInt(rawCost));
    }

    private void LateUpdate()
    {
        if (rotatingDisplayModel != null)
        {
            rotatingDisplayModel.Rotate(Vector3.up * displayRotateSpeed * Time.deltaTime, Space.World);
        }

        PlayerStats localPlayer = FindActiveLocalPlayer();
        bool shouldShowHologram = false;

        if (localPlayer != null && !localPlayer.isDead)
        {
            Vector3 playerPos = localPlayer.transform.position;
            float sqrDist = (transform.position - playerPos).sqrMagnitude;
            float maxRangeSqr = interactRange * interactRange;

            if (sqrDist <= maxRangeSqr)
            {
                if (parentSafeZone == null) parentSafeZone = FindAssociatedSafeZone();
                bool insideCabinOrNoCabin = (parentSafeZone == null || !parentSafeZone.hasCabinInteriorBounds || parentSafeZone.IsPlayerInsideCabinRoom(playerPos));

                if (insideCabinOrNoCabin)
                {
                    float distance = Mathf.Sqrt(sqrDist);
                    shouldShowHologram = !showOnlyClosestHologram || IsClosestStoreToPlayer(playerPos, distance);
                }
            }

            if (shouldShowHologram)
            {
                int boughtCount = GetPurchaseCount(localPlayer);
                int currentCostForPlayer = GetCurrentCostForPlayer(boughtCount);

                if (Input.GetKeyDown(KeyCode.E) && !UIManager.IsGamePausedOrModalOpen)
                {
                    TryBuyUpgradeForPlayer(localPlayer, currentCostForPlayer, boughtCount);
                    boughtCount = GetPurchaseCount(localPlayer);
                    currentCostForPlayer = GetCurrentCostForPlayer(boughtCount);
                }

                UpdateHologramTextIfNeeded(localPlayer, boughtCount, currentCostForPlayer);
            }
        }

        UpdatePlate(localPlayer, shouldShowHologram);
        UpdateStaticHologramTransform(shouldShowHologram);
    }

    private bool IsClosestStoreToPlayer(Vector3 playerPos, float myDist)
    {
        for (int i = 0; i < ActiveStores.Count; i++)
        {
            InGameStore other = ActiveStores[i];
            if (other == null || other == this || !other.gameObject.activeInHierarchy) continue;

            float otherDist = Vector3.Distance(other.transform.position, playerPos);
            if (otherDist < myDist - 0.05f)
                return false;
        }
        return true;
    }

    private void UpdateStaticHologramTransform(bool show)
    {
        if (hologramRoot == null) return;

        if (!show)
        {
            if (hologramRoot.gameObject.activeSelf)
                hologramRoot.gameObject.SetActive(false);
            return;
        }

        if (!hologramRoot.gameObject.activeSelf)
        {
            hologramRoot.gameObject.SetActive(true);
            LocalizationManager.EnsureFontSupportForText(storeText);
        }

        hologramRoot.localScale = Vector3.one;

        float effectiveRise = Mathf.Max(MIN_RISE_HEIGHT, hologramRiseHeight) + 0.32f;
        Vector3 targetHoloPos = transform.position + Vector3.up * effectiveRise;

        Camera mainCam = Camera.main;
        if (billboardTextToCamera && mainCam != null)
        {
            Vector3 dirFromCam = targetHoloPos - mainCam.transform.position;
            dirFromCam.y = 0f;
            if (dirFromCam.sqrMagnitude > 0.0001f)
            {
                hologramRoot.rotation = Quaternion.LookRotation(dirFromCam.normalized, Vector3.up);
            }
        }

        if (parentSafeZone == null) parentSafeZone = FindAssociatedSafeZone();
        if (parentSafeZone != null)
        {
            targetHoloPos = parentSafeZone.ClampHologramInsideCabin(targetHoloPos, hologramRoot.right, CARD_WIDTH * 0.5f);
        }

        hologramRoot.position = targetHoloPos;

    }

    private void UpdateHologramTextIfNeeded(PlayerStats viewer, int boughtCount, int currentCost)
    {
        if (storeText == null) return;

        bool soldOut = boughtCount >= PurchaseLimit;
        bool canAfford = !soldOut && viewer != null && viewer.personalGold >= currentCost;
        string curLang = LocalizationManager.CurrentLanguage;

        if (lastRenderedPlayer == viewer &&
            lastRenderedBoughtCount == boughtCount &&
            lastRenderedCost == currentCost &&
            lastRenderedCanAfford == canAfford &&
            lastRenderedLang == curLang)
            return;

        lastRenderedPlayer = viewer;
        lastRenderedBoughtCount = boughtCount;
        lastRenderedCost = currentCost;
        lastRenderedCanAfford = canAfford;
        lastRenderedLang = curLang;

        LocalizationManager.EnsureFontSupportForText(storeText);

        GetDualSkillLines(boughtCount, out string line1, out string line2);
        string levelHeader = $"<size=80%><color=#EBC77F>{LocalizationManager.Get("STORE_LEVEL_HEADER", boughtCount)} / {PurchaseLimit}</color></size>";
        string secondLineBlock = string.IsNullOrEmpty(line2) ? "" : $"\n{line2}";
        string buyLine = soldOut ? LocalizationManager.Get("STORE_SOLD_OUT") : LocalizationManager.Get("STORE_ACTION_BUY", currentCost);
        if (!soldOut && !canAfford)
            buyLine = $"{LocalizationManager.Get("SLOT_FUNDS")}  ·  {currentCost}";
        string priceColor = soldOut ? "#C5CBD4" : canAfford ? "#FFE047" : "#FF8F7E";

        storeText.text = $"{levelHeader}\n<b><color=#FFFFFF>{line1}</color></b>{secondLineBlock}\n<size=75%><color={priceColor}>{buyLine}</color></size>";
    }

    private void GetDualSkillLines(int boughtCount, out string primaryLine, out string secondaryLine)
    {
        EnsureSecondaryDefaultsIfZero();
        float currentSec = secondaryUpgradeAmount + (boughtCount * secondaryIncreasePerPurchase);

        switch (upgradeType)
        {
            case StoreUpgradeType.BonusProjectileCount:
                primaryLine = LocalizationManager.Get("STORE_PRI_PROJ_COUNT", Mathf.RoundToInt(upgradeAmount));
                secondaryLine = $"<color=#6BFF8E>{LocalizationManager.Get("STORE_SEC_PROJ_COUNT", Mathf.RoundToInt(currentSec))}</color>";
                break;
            case StoreUpgradeType.ProjectileSize:
                primaryLine = LocalizationManager.Get("STORE_PRI_PROJ_SIZE", Mathf.RoundToInt(upgradeAmount * 100f));
                secondaryLine = $"<color=#6BFF8E>{LocalizationManager.Get("STORE_SEC_PROJ_SIZE", currentSec.ToString("0.##"), Mathf.RoundToInt(projectileFlightSpeedBonus * 100f))}</color>";
                break;
            case StoreUpgradeType.Luck:
                primaryLine = LocalizationManager.Get("STORE_PRI_LUCK", Mathf.RoundToInt(upgradeAmount));
                secondaryLine = $"<color=#6BFF8E>{LocalizationManager.Get("STORE_SEC_LUCK", Mathf.RoundToInt(currentSec))}</color>";
                break;
            case StoreUpgradeType.JumpForce:
                int nextLvl = boughtCount + 1;
                int bounces = nextLvl == 1 ? 1 : (nextLvl == 2 ? 2 : (nextLvl == 3 ? 4 : 4 + (nextLvl - 3) * 2));
                primaryLine = LocalizationManager.Get("STORE_PRI_JUMP", upgradeAmount.ToString("0.#"));
                secondaryLine = $"<color=#6BFF8E>{LocalizationManager.Get("STORE_SEC_JUMP", bounces)}</color>";
                break;
            case StoreUpgradeType.Armor:
                primaryLine = LocalizationManager.Get("STORE_PRI_ARMOR", Mathf.RoundToInt(upgradeAmount));
                secondaryLine = $"<color=#6BFF8E>{LocalizationManager.Get("STORE_SEC_ARMOR", Mathf.RoundToInt(currentSec * 100f))}</color>";
                break;
            case StoreUpgradeType.LifeSteal:
                primaryLine = LocalizationManager.Get("STORE_PRI_LIFESTEAL", Mathf.RoundToInt(upgradeAmount));
                secondaryLine = $"<color=#FFB84D>{LocalizationManager.Get("STORE_SEC_LIFESTEAL", Mathf.RoundToInt(currentSec * 100f))}</color>";
                break;
            case StoreUpgradeType.DamageMultiplier:
                primaryLine = LocalizationManager.Get("STORE_PRI_DAMAGE", Mathf.RoundToInt(upgradeAmount * 100f));
                secondaryLine = $"<color=#6BFF8E>{LocalizationManager.Get("STORE_SEC_DAMAGE", Mathf.RoundToInt(currentSec * 100f))}</color>";
                break;
            case StoreUpgradeType.AttackSpeedMultiplier:
                primaryLine = LocalizationManager.Get("STORE_PRI_ATKSPEED", Mathf.RoundToInt(upgradeAmount * 100f));
                secondaryLine = $"<color=#FF7676>{LocalizationManager.Get("STORE_SEC_ATKSPEED", Mathf.RoundToInt(currentSec * 100f))}</color>";
                break;
            case StoreUpgradeType.MoveSpeed:
                primaryLine = LocalizationManager.Get("STORE_PRI_MOVESPEED", upgradeAmount.ToString("0.#"));
                secondaryLine = $"<color=#FF7676>{LocalizationManager.Get("STORE_SEC_MOVESPEED", Mathf.RoundToInt(currentSec * 100f))}</color>";
                break;
            case StoreUpgradeType.MaxHealthAndHeal:
                float armorPenalty = Mathf.Abs(secondaryUpgradeAmount);
                primaryLine = LocalizationManager.Get("STORE_PRI_MAXHP", Mathf.RoundToInt(upgradeAmount));
                secondaryLine = $"<color=#FF7676>{LocalizationManager.Get("STORE_SEC_MAXHP", Mathf.RoundToInt(armorPenalty))}</color>";
                break;
            case StoreUpgradeType.GoldMagnetRange:
                float critChanceVal = currentSec > 1f ? currentSec : currentSec * 100f;
                primaryLine = LocalizationManager.Get("STORE_PRI_MAGNET", upgradeAmount.ToString("0.#"));
                secondaryLine = $"<color=#6BFF8E>{LocalizationManager.Get("STORE_SEC_MAGNET_CRIT", Mathf.RoundToInt(critChanceVal))}</color>";
                break;
            case StoreUpgradeType.CriticalDamage:
                float critDmgPct = upgradeAmount <= 3f ? upgradeAmount * 100f : upgradeAmount;
                float cdSec = Mathf.Abs(currentSec);
                primaryLine = LocalizationManager.Get("STORE_PRI_CRITDMG", Mathf.RoundToInt(critDmgPct));
                if (critCooldownIsPenalty)
                    secondaryLine = $"<color=#FF7676>{LocalizationManager.Get("STORE_SEC_CRITDMG_PENALTY", cdSec.ToString("0.##"))}</color>";
                else
                    secondaryLine = $"<color=#6BFF8E>{LocalizationManager.Get("STORE_SEC_CRITDMG_BONUS", cdSec.ToString("0.##"))}</color>";
                break;
            default:
                primaryLine = !string.IsNullOrEmpty(itemNameKey) ? LocalizationManager.Get(itemNameKey) : itemName;
                secondaryLine = "";
                break;
        }
    }

    private PlayerStats FindActiveLocalPlayer()
    {
        if (GameManager.Instance != null && PlayerStats.ActivePlayers.Count > 1)
        {
            int targetSlot = GameManager.Instance.activeLocalPlayerSlot;
            for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
            {
                PlayerStats p = PlayerStats.ActivePlayers[i];
                if (p != null && p.playerSlotIndex == targetSlot && p.isLocalPlayer)
                    return p;
            }
        }

        for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
        {
            PlayerStats p = PlayerStats.ActivePlayers[i];
            if (p != null && p.isLocalPlayer)
                return p;
        }

        return PlayerStats.ActivePlayers.Count > 0 ? PlayerStats.ActivePlayers[0] : null;
    }

    private int PurchaseLimit => isSingleUse ? 1 : Mathf.Max(0, maxPurchasesPerPlayer);

    private int GetPurchaseCount(PlayerStats player)
    {
        if (player == null) return 0;

        int dictCount = playerPurchaseCounts.TryGetValue(player, out int count) ? count : 0;
        int statsCount = player.GetPersonalUpgradeLevel(uniqueStoreKey);
        return Mathf.Max(dictCount, statsCount);
    }

    private void SetPurchaseCount(PlayerStats player, int newCount)
    {
        if (player == null) return;
        playerPurchaseCounts[player] = newCount;
        player.SetPersonalUpgradeLevel(uniqueStoreKey, newCount);
        player.SetUpgradeTypeLevel(upgradeType, newCount);
    }

    private bool CheckIfPlayerHasItem(GameObject playerObj, out OrbitSkill existingOrbit)
    {
        existingOrbit = null;
        if (skillPrefabToGive == null) return false;

        foreach (Transform child in playerObj.transform)
        {
            if (child.name.Contains(skillPrefabToGive.name))
            {
                existingOrbit = child.GetComponent<OrbitSkill>();
                return true;
            }
        }
        return false;
    }

    // MAÐAZA SATIN ALIMI: Ortak kasadan deðil, sadece oyuncunun kendi Kiþisel Altýnýndan (personalGold) harcar!
    private void TryBuyUpgradeForPlayer(PlayerStats buyer, int finalCost, int boughtCountBeforeBuy)
    {
        if (buyer == null || boughtCountBeforeBuy >= PurchaseLimit) return;

        GetDualSkillLines(boughtCountBeforeBuy, out string l1, out _);
        string transactionReason = $"Store ({buyer.assignedPlayerTag} -> {l1} [Lv.{boughtCountBeforeBuy + 1}])";

        if (buyer.TrySpendPersonalGold(finalCost, transactionReason))
        {
            pressedUntil = Time.unscaledTime + 0.22f;
            AudioManager.PlayStorePurchase();
            ApplyUpgradeToSinglePlayer(buyer, boughtCountBeforeBuy);
            SetPurchaseCount(buyer, boughtCountBeforeBuy + 1);
            if (buyer.isLocalPlayer)
                AchievementService.RecordUpgrade();
            lastRenderedBoughtCount = -1;
        }
    }

    private void ApplyUpgradeToSinglePlayer(PlayerStats buyer, int boughtCountBeforeBuy)
    {
        EnsureSecondaryDefaultsIfZero();
        float currentSecondaryVal = secondaryUpgradeAmount + (boughtCountBeforeBuy * secondaryIncreasePerPurchase);
        float physicalScaleDamping = boughtCountBeforeBuy < 5 ? 1f : (1f / (1f + (boughtCountBeforeBuy - 4) * 0.45f));

        switch (upgradeType)
        {
            case StoreUpgradeType.ExtraSkillPrefab:
                if (skillPrefabToGive != null)
                {
                    if (CheckIfPlayerHasItem(buyer.gameObject, out OrbitSkill existingOrbit) && existingOrbit != null)
                    {
                        existingOrbit.damage += 12f;
                        existingOrbit.rotationSpeed += 25f;
                    }
                    else
                    {
                        Instantiate(skillPrefabToGive, buyer.transform.position, Quaternion.identity, buyer.transform);
                    }
                    if (NetworkManager.Instance != null && buyer.isLocalPlayer)
                    {
                        NetworkManager.Instance.BroadcastAuraSkillEquipped(buyer.playerSlotIndex);
                    }
                }
                break;
            case StoreUpgradeType.BonusProjectileCount:
                buyer.bonusProjectileCount += Mathf.Max(1, Mathf.RoundToInt(upgradeAmount));
                buyer.HealMissingHealthOnly(currentSecondaryVal);
                break;
            case StoreUpgradeType.ProjectileSize:
                buyer.projectileSizeMultiplier = Mathf.Min(3.5f, buyer.projectileSizeMultiplier + (upgradeAmount * physicalScaleDamping));
                buyer.fireCooldownReduction += currentSecondaryVal;
                buyer.projectileSpeedMultiplier += projectileFlightSpeedBonus * physicalScaleDamping;
                buyer.knockbackForce = Mathf.Min(16f, buyer.knockbackForce + (1.8f * physicalScaleDamping));
                break;
            case StoreUpgradeType.Luck:
                buyer.luck += upgradeAmount;
                buyer.bonusAirJumps += Mathf.Max(1, Mathf.RoundToInt(currentSecondaryVal));
                break;
            case StoreUpgradeType.JumpForce:
                buyer.jumpForce = Mathf.Min(13.5f, buyer.jumpForce + (upgradeAmount * physicalScaleDamping));
                buyer.ricochetUpgradeCount += Mathf.Max(1, Mathf.RoundToInt(currentSecondaryVal));
                break;
            case StoreUpgradeType.Armor:
                buyer.armor += upgradeAmount;
                buyer.eliteDamageMultiplier += currentSecondaryVal;
                buyer.UpdateMitigationDisplay();
                break;
            case StoreUpgradeType.LifeSteal:
                buyer.lifeStealPercent += upgradeAmount;
                buyer.eliteSpawnBonusMultiplier += currentSecondaryVal;
                break;
            case StoreUpgradeType.DamageMultiplier:
                buyer.damageMultiplier += upgradeAmount;
                buyer.goldGainMultiplier += currentSecondaryVal;
                buyer.knockbackForce = Mathf.Min(16f, buyer.knockbackForce + (0.85f * physicalScaleDamping));
                break;
            case StoreUpgradeType.AttackSpeedMultiplier:
                buyer.attackSpeedMultiplier += upgradeAmount;
                buyer.enemySpeedIncreaseBonus += currentSecondaryVal * physicalScaleDamping;
                break;
            case StoreUpgradeType.MoveSpeed:
                buyer.moveSpeed = Mathf.Min(22f, buyer.moveSpeed + (upgradeAmount * physicalScaleDamping));
                buyer.enemyDamageIncreaseBonus += currentSecondaryVal * physicalScaleDamping;
                break;
            case StoreUpgradeType.MaxHealthAndHeal:
                buyer.AddMaxHealthAndHeal(upgradeAmount);
                buyer.armor = Mathf.Max(-65f, buyer.armor - Mathf.Abs(secondaryUpgradeAmount));
                buyer.UpdateMitigationDisplay();
                break;
            case StoreUpgradeType.ProjectileSpeed:
                buyer.projectileSpeedMultiplier += upgradeAmount * physicalScaleDamping;
                break;
            case StoreUpgradeType.GoldMagnetRange:
                buyer.bonusGoldMagnetRange += upgradeAmount;
                float addedCritChance = currentSecondaryVal > 1f ? currentSecondaryVal : (currentSecondaryVal * 100f);
                buyer.critChance = Mathf.Min(100f, buyer.critChance + addedCritChance);
                break;
            case StoreUpgradeType.CriticalDamage:
                float addedCritDmg = upgradeAmount <= 3f ? upgradeAmount : (upgradeAmount * 0.01f);
                buyer.critDamageMultiplier += addedCritDmg;
                float cdDelta = Mathf.Abs(currentSecondaryVal);
                if (critCooldownIsPenalty)
                    buyer.fireCooldownReduction -= cdDelta;
                else
                    buyer.fireCooldownReduction += cdDelta;
                break;
        }
    }
}