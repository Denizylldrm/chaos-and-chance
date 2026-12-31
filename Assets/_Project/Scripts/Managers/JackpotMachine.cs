#if UNITY_EDITOR
using UnityEditor;
#endif
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using TMPro;

public enum JackpotRewardType
{
    TeamDamageBoost,           // Sıradan: +%30 Hasar & Geri İtme Gücü
    TeamAttackSpeedBoost,      // Sıradan: +%30 Atak Hızı & +1.5 Hız
    TeamMaxHealthAndHeal,      // Sıradan: +75 Maksimum Can & %100 Tam İyileşme
    TeamArmorAndLifeSteal,     // Ender (Mavi): +35 Zırh & +%8 Can Çalma
    TeamCritBoost,             // Ender (Mavi): +%20 Kritik Şansı & +%50 Kritik Hasar
    TeamMoveAndAirJump,        // Ender (Mavi): +2.2 Hız, +1 Hava Zıplaması & +2 Sekme
    TeamProjectileBarrage,     // Nadir (Mor): +2 Mermi Sayısı, +%30 Boyut & -0.25s Atış Süresi
    TeamPersonalGoldJackpot,   // Nadir (Mor): +200 Kişisel Altın & +%35 Altın Kazancı Çarpanı
    ApocalypseScreenWipe,      // Efsanevi (Sarı): Haritadaki Tüm Düşmanları Yok Eder (Boss'a %40 Hasar) + %40 Elit Hasarı
    GodModeAscensionAndRevive,
    BattleFury, GoldRain, Adrenaline, IronSkin, LifeForce, Precision, Magnetic, Freeze, Frenzy, Giant, Weakness, Fragility, HeavySteps, Poverty, Invasion, Drought, Sluggish, Empowered
}

internal static class JackpotEffects
{
    internal const int Duration = 60;
    internal const int First = (int)JackpotRewardType.BattleFury;
    internal const int Count = (int)JackpotRewardType.Empowered - First + 1;
    private static readonly float[] expires = new float[Count];
    private static int activeCount;

    internal sealed class Effect
    {
        internal readonly JackpotRewardType Type;
        internal readonly JackpotRarity Rarity;
        internal readonly string Modifier;
        private readonly System.Func<Sprite> resolveIcon;
        internal Sprite Icon => resolveIcon();
        internal readonly string Key;

        internal Effect(JackpotRewardType type, JackpotRarity rarity, string modifier, System.Func<Sprite> icon)
        {
            Type = type;
            Rarity = rarity;
            Modifier = modifier;
            resolveIcon = icon;
            Key = "SLOT_" + type;
        }
    }

    internal static readonly Effect[] All =
    {
        new Effect(JackpotRewardType.BattleFury, JackpotRarity.Rare, "+50%", () => UIManager.GetOrCreateProceduralBuffSprite(StoreUpgradeType.DamageMultiplier)),
        new Effect(JackpotRewardType.GoldRain, JackpotRarity.Epic, "×2", () => ChaosChanceUIThemeInstaller.Instance?.personalGoldIcon ?? UIManager.GetOrCreateProceduralBuffSprite(StoreUpgradeType.Luck)),
        new Effect(JackpotRewardType.Adrenaline, JackpotRarity.Common, "+25%", () => UIManager.GetOrCreateProceduralBuffSprite(StoreUpgradeType.MoveSpeed)),
        new Effect(JackpotRewardType.IronSkin, JackpotRarity.Rare, "−25%", () => UIManager.GetOrCreateProceduralBuffSprite(StoreUpgradeType.Armor)),
        new Effect(JackpotRewardType.LifeForce, JackpotRarity.Common, "+1%/s", () => UIManager.GetOrCreateProceduralBuffSprite(StoreUpgradeType.MaxHealthAndHeal)),
        new Effect(JackpotRewardType.Precision, JackpotRarity.Epic, "+20% / +50%", () => UIManager.GetOrCreateProceduralBuffSprite(StoreUpgradeType.CriticalDamage)),
        new Effect(JackpotRewardType.Magnetic, JackpotRarity.Common, "+6 m", () => UIManager.GetOrCreateProceduralBuffSprite(StoreUpgradeType.GoldMagnetRange)),
        new Effect(JackpotRewardType.Freeze, JackpotRarity.Rare, "−35%", () => UIManager.GetOrCreateProceduralBuffSprite(StoreUpgradeType.JumpForce)),
        new Effect(JackpotRewardType.Frenzy, JackpotRarity.Common, "×2", () => UIManager.GetOrCreateProceduralBuffSprite(StoreUpgradeType.AttackSpeedMultiplier)),
        new Effect(JackpotRewardType.Giant, JackpotRarity.Common, "+50%", () => UIManager.GetOrCreateProceduralBuffSprite(StoreUpgradeType.ProjectileSize)),
        new Effect(JackpotRewardType.Weakness, JackpotRarity.Common, "−50%", () => JackpotMachine.GetOrCreateProceduralIconForType(JackpotRewardType.TeamDamageBoost)),
        new Effect(JackpotRewardType.Fragility, JackpotRarity.Common, "+35%", () => ChaosChanceUIThemeInstaller.GetOrCreateKillSkullIconSprite()),
        new Effect(JackpotRewardType.HeavySteps, JackpotRarity.Common, "−25%", () => JackpotMachine.GetOrCreateProceduralIconForType(JackpotRewardType.TeamMoveAndAirJump)),
        new Effect(JackpotRewardType.Poverty, JackpotRarity.Common, "−50%", () => JackpotMachine.GetOrCreateProceduralIconForType(JackpotRewardType.TeamPersonalGoldJackpot)),
        new Effect(JackpotRewardType.Invasion, JackpotRarity.Common, "+40%", () => UIManager.GetOrCreateProceduralBuffSprite(StoreUpgradeType.BonusProjectileCount)),
        new Effect(JackpotRewardType.Drought, JackpotRarity.Common, "−50%", () => UIManager.GetOrCreateProceduralBuffSprite(StoreUpgradeType.LifeSteal)),
        new Effect(JackpotRewardType.Sluggish, JackpotRarity.Common, "−30%", () => JackpotMachine.GetOrCreateProceduralIconForType(JackpotRewardType.TeamAttackSpeedBoost)),
        new Effect(JackpotRewardType.Empowered, JackpotRarity.Common, "+50%", () => JackpotMachine.GetOrCreateProceduralIconForType(JackpotRewardType.TeamArmorAndLifeSteal)),
    };

    internal static bool IsCurse(JackpotRewardType type) => type >= JackpotRewardType.Frenzy;
    internal static bool Active(JackpotRewardType type) => expires[(int)type - First] > 0f;
    internal static float Factor(JackpotRewardType type, float factor) => Active(type) ? factor : 1f;
    internal static float Clock => NetworkManager.Instance && NetworkManager.Instance.isNetworkActive
        ? NetworkManager.Instance.BossClock : Time.time;
    internal static int SecondsLeft(int index) => expires[index] == 0f ? 0 : Mathf.CeilToInt(expires[index] - Clock);

    internal static void Activate(JackpotRewardType type, float start)
    {
        int index = (int)type - First;
        float until = start + Duration;
        if (until <= Clock || until <= expires[index]) return;
        if (expires[index] == 0f)
        {
            activeCount++;
            expires[index] = until;
            if (type == JackpotRewardType.Giant || type == JackpotRewardType.Empowered)
                UpdateEnemies();
        }
        else expires[index] = until;
    }

    internal static void Tick()
    {
        if (activeCount == 0) return;
        float now = Clock;
        bool updateEnemies = false;
        for (int i = 0; i < expires.Length; i++)
        {
            if (expires[i] == 0f || expires[i] > now) continue;
            expires[i] = 0f;
            activeCount--;
            var type = (JackpotRewardType)(First + i);
            if (type == JackpotRewardType.Giant || type == JackpotRewardType.Empowered)
                updateEnemies = true;
        }
        if (updateEnemies) UpdateEnemies();
    }

    internal static void Reset()
    {
        if (activeCount == 0) return;
        System.Array.Clear(expires, 0, expires.Length);
        activeCount = 0;
        UpdateEnemies();
    }

    private static void UpdateEnemies()
    {
        foreach (Enemy enemy in Enemy.ActiveEnemies)
            if (enemy && !enemy.IsDead) enemy.ApplyJackpotModifiers();
    }
}

[System.Serializable]
public class JackpotSymbolDefinition
{
    public string symbolName = "Hasar Jackpotu";
    public string shortBadgeText = "DMG";
    public Sprite iconSprite;
    public Color symbolTint = Color.white;
    public JackpotRarity rarity = JackpotRarity.Common;
    public JackpotRewardType rewardType = JackpotRewardType.TeamDamageBoost;
    public float rewardValue = 0.25f;
    [Tooltip("AÇIKSA: Tüm takıma etki eder ve herkesin ekranında görünür. KAPALIYSA: Sadece kolu çeken oyuncuya etki eder ve sadece onun ekranında görünür.")]
    public bool isTeamReward = true;
}

public class JackpotMachine : MonoBehaviour
{
    [Header("1. Ortak Kasa (Shared Gold) Fiyat ve Etkileşim Ayarları")]
    public int baseSpinCost = 50;
    public int costIncreasePerSpin = 25;
    public float costMultiplierPerSpin = 1.28f;
    public float interactRange = 4.2f;

    [Header("2. Fiziksel Kol (Plane010.001) Animasyon Ayarları")]
    public Transform leverTransform;
    public float leverPullAngle = 58f;
    public float leverPullDownTime = 0.22f;
    public float leverHoldBottomTime = 0.08f;
    public float leverSpringBackTime = 0.30f;
    [Tooltip("Kolun çekilme yönünü ters çevirmek istersen bu tiki aç/kapat")]
    public bool invertLeverPullDirection = false;

    [Header("3. Makara Ekranı Hizalama (Elle Kaydırdığın Yeri Korur!)")]
    [Tooltip("AÇIKSA: Scene ekranında JackpotReels_WorldCanvas objesini elle nereye koyduysan oyunda da orada kalır, asla bozmaz!")]
    public bool keepManualCanvasTransform = true;
    public Vector3 windowFineOffset = Vector3.zero;
    public Vector2 windowSizeScale = new Vector2(1.05f, 1.12f);
    public float hologramHeightOffset = 2.35f;

    [Header("4. Makara Dönüş Süreleri (1. Duran -> 2. Duran -> 3. Duran)")]
    public float firstStopDuration = 1.15f;
    public float secondStopDuration = 1.80f;
    public float thirdStopDuration = 2.45f;

    [Header("5. Özel İkon, Nadirlik Şansları ve Ödül Havuzu")]
    [Tooltip("Sıradan (%52), Ender-Mavi (%30), Nadir-Mor (%13), Efsanevi-Sarı (%5) baz şansları. Mağazadan alınan Şans (Luck) ile katlanır!")]
    public Vector4 baseRarityWeights = new Vector4(52f, 30f, 13f, 5f);
    public List<JackpotSymbolDefinition> symbolPool = new List<JackpotSymbolDefinition>();

    [Header("6. Gökyüzünden Paraşütle İniş (Sky-Drop) Ayarları")]
    [Tooltip("Açıksa Jackpot doğrudan yerde başlamaz; gökyüzünden paraşütle salınarak kendi alanına iner!")]
    public bool enableParachuteSkyDrop = true;
    [Tooltip("Oyun başladıktan kaç saniye sonra gökyüzünden inmeye başlasın? (Hemen test için 1.0 sn, ileride istediğin dakikaya ayarlayabilirsin)")]
    public float skyDropDelaySeconds = 1.0f;
    [Tooltip("Kendi zemin alanının kaç metre yukarısından paraşütle inmeye başlasın?")]
    public float skyDropStartHeight = 36f;
    [Tooltip("Paraşütle aşağı süzülme hızı (Metre/Saniye)")]
    public float parachuteDescentSpeed = 6.2f;
    [Tooltip("İnerken rüzgarla sağa-sola sarkaç salınım açısı (Derece)")]
    public float windPendulumSwayAngle = 6.5f;
    [Tooltip("Paraşüt kubbesinin havada rüzgarla şişip inme (nefes alma) esnekliği")]
    [Range(0f, 0.12f)] public float canopyBreathingIntensity = 0.045f;
    [Tooltip("Yere indikten sonra paraşütün yana devrilip havası sönerek yok olma süresi (Saniye)")]
    public float parachuteCollapseDuration = 2.2f;
    [Tooltip("Paraşüt objesi (Boşsa altındaki veya sahnedeki Parachute objesini otomatik bulur)")]
    public Transform parachuteTransform;
    [Tooltip("Paraşüt prefabı (İsteğe bağlı: Boşsa Assets/_Project/Assets/Parachute/Untitled modelini otomatik bulur)")]
    public GameObject parachutePrefab;

    private int totalSpinsUsed = 0;
    private bool isSpinning = false;
    private bool isWaitingForSkyDrop = false;
    private bool isParachuteDescending = false;

    private Vector3 leverInitialLocalPos;
    private Quaternion leverInitialLocalRot;
    // Circular hub center in the Plane010.001 mesh before its import rotation and scale.
    private static readonly Vector3 LeverHubLocal = new Vector3(-0.01407324f, 0.00431276f, 0.02494146f);
    private Vector3 leverHingeInParentSpace;
    private Vector3 leverPullAxisInParentSpace = Vector3.right;
    private float leverSignedPullAngle = 58f;

    private Bounds machineBodyWorldBounds;
    private bool hasBodyBounds = false;
    private MeshRenderer cachedBodyRenderer;

    // Paraşüt İp Düğümü Menteşesi (İplerin makinenin tepesine değdiği nokta)
    private Transform parachuteRopeKnotPivot;
    private Vector3 parachuteKnotInitialScale = Vector3.one;

    private RectTransform reelCanvasRoot;
    private readonly ReelColumnUI[] reelColumns = new ReelColumnUI[3];
    private const int ITEMS_PER_REEL_STRIP = 7;

    private static readonly int[][] StopOrderVariations = new int[][]
    {
        new int[] { 2, 0, 1 },
        new int[] { 0, 2, 1 },
        new int[] { 0, 1, 2 },
        new int[] { 2, 1, 0 },
        new int[] { 1, 0, 2 },
        new int[] { 1, 2, 0 }
    };
    private int lastUsedVariationIndex = -1;

    private Transform hologramRoot;
    private TextMeshPro hologramText;
    private string currentResultBanner = "";
    private bool rewardShown;
    private float resultBannerTimer = 0f;

    private static readonly Dictionary<JackpotRewardType, Sprite> proceduralSymbolSprites = new Dictionary<JackpotRewardType, Sprite>();
    private static Sprite defaultFrameSprite;
    private static Sprite cylinderShadowSprite;
    private static Material sharedDustMaterial;

    private class ReelColumnUI
    {
        public RectTransform maskRect;
        public RectTransform stripContainer;
        public Image[] slotImages;
        public Image[] slotFrames;
        public TextMeshProUGUI[] slotBadges;
        public float currentScrollOffset;
        public float slotHeight;
    }

    private void Awake()
    {
        EnsureDefaultSymbolPoolIfEmpty();
        InitializeMachineForRuntime();
        RemoveLegacyHologramIfPresent();
        RefreshReelsInitialStaticIcons();
    }

    private void RemoveLegacyHologramIfPresent()
    {
        Transform oldHolo = transform.Find("Jackpot_HologramBanner");
        if (oldHolo != null)
        {
            if (Application.isPlaying) Destroy(oldHolo.gameObject);
            else DestroyImmediate(oldHolo.gameObject);
        }
    }

    private void Start()
    {
        if (Application.isPlaying && enableParachuteSkyDrop)
        {
            StartCoroutine(ParachuteSkyDropMasterRoutine());
        }
    }

    private void OnValidate()
    {
        if (symbolPool == null || symbolPool.Count == 0)
        {
            EnsureDefaultSymbolPoolIfEmpty();
        }
    }

    private void InitializeMachineForRuntime()
    {
        if (symbolPool == null || symbolPool.Count < 10 || symbolPool[8].rewardType != JackpotRewardType.ApocalypseScreenWipe)
        {
            symbolPool.Clear();
            EnsureDefaultSymbolPoolIfEmpty();
        }

        if (symbolPool.Count == JackpotEffects.First)
        {
            foreach (var effect in JackpotEffects.All)
            {
                symbolPool.Add(new JackpotSymbolDefinition
                {
                    rewardType = effect.Type,
                    rarity = effect.Rarity,
                    iconSprite = effect.Icon,
                    isTeamReward = true
                });
            }
        }

        FindAndSetupBodyAndLever(out cachedBodyRenderer);

        Transform existingCanvas = transform.Find("JackpotReels_WorldCanvas");
        if (existingCanvas != null && keepManualCanvasTransform && existingCanvas.localPosition.y > 0.5f)
        {
            Vector3 savedLocalPos = existingCanvas.localPosition;
            Quaternion savedLocalRot = existingCanvas.localRotation;
            Vector3 savedLocalScale = existingCanvas.localScale;

            RebuildReelContentsInsideCanvas(existingCanvas.gameObject);

            reelCanvasRoot.localPosition = savedLocalPos;
            reelCanvasRoot.localRotation = savedLocalRot;
            reelCanvasRoot.localScale = savedLocalScale;
        }
        else
        {
            SetupCollidersAndAutoLocateWindow();
        }

        SetupAndAlignParachuteForDrop();
    }

    private void FindAndSetupBodyAndLever(out MeshRenderer bodyRenderer)
    {
        bodyRenderer = null;
        MeshRenderer[] renderers = GetComponentsInChildren<MeshRenderer>(true);

        foreach (MeshRenderer mr in renderers)
        {
            if (mr == null) continue;
            string trName = mr.transform.name.ToLowerInvariant();
            if (trName.Contains("jackpotreels") || trName.Contains("hologram") ||
                trName.Contains("parachute") || trName.Contains("psphere") || trName.Contains("untitled"))
                continue;

            if (trName.Contains(".001") || trName.Contains("lever") || trName.Contains("handle") || trName.Contains("kol"))
            {
                leverTransform = mr.transform;
            }
            else if (trName.Contains("plane010") || trName.Contains("slot") || bodyRenderer == null)
            {
                bodyRenderer = mr;
            }
        }

        if (leverTransform != null)
        {
            leverInitialLocalPos = leverTransform.localPosition;
            leverInitialLocalRot = leverTransform.localRotation;
            leverHingeInParentSpace = leverInitialLocalPos +
                leverInitialLocalRot * Vector3.Scale(leverTransform.localScale, LeverHubLocal);
            leverPullAxisInParentSpace = leverInitialLocalRot * Vector3.right;
            leverSignedPullAngle = Mathf.Abs(leverPullAngle) * (invertLeverPullDirection ? -1f : 1f);
        }

        if (bodyRenderer != null)
        {
            cachedBodyRenderer = bodyRenderer;
            machineBodyWorldBounds = bodyRenderer.bounds;
            hasBodyBounds = true;

            BoxCollider bodyBoxCol = bodyRenderer.GetComponent<BoxCollider>();
            if (bodyBoxCol == null)
            {
                bodyBoxCol = bodyRenderer.gameObject.AddComponent<BoxCollider>();
                bodyBoxCol.isTrigger = false;
            }

            hologramHeightOffset = (machineBodyWorldBounds.max.y - transform.position.y) + 0.45f;
        }
    }

    // =========================================================================================
    // PARAŞÜT BULMA, BAĞLAMA, CANLI SÜZÜLME VE YERE İNİNCE SÖNEREK YOK OLMA SİSTEMİ
    // =========================================================================================
    [ContextMenu("3. Paraşütü Jackpot'a Otomatik Bağla ve Hizala")]
    public void SetupAndAlignParachuteForDrop()
    {
        if (cachedBodyRenderer == null)
            FindAndSetupBodyAndLever(out cachedBodyRenderer);

        // 1. Önce kendi alt objelerimiz arasında Parachute / pSphere1 / Untitled var mı bak
        if (parachuteTransform == null)
        {
            Transform[] children = GetComponentsInChildren<Transform>(true);
            foreach (Transform ch in children)
            {
                if (ch == null || ch == transform) continue;
                string n = ch.name.ToLowerInvariant();
                if (n.Contains("parachute") || n.Contains("psphere") || n.Contains("untitled"))
                {
                    if (ch.GetComponentInChildren<MeshRenderer>(true) != null)
                    {
                        parachuteTransform = ch;
                        break;
                    }
                }
            }
        }

        // 2. Altımızda yoksa sahnede duran "Parachute" objesini bul (İlk fotoğraftaki gibi sahnede duruyorsa)
        if (parachuteTransform == null)
        {
            GameObject scenePara = GameObject.Find("Parachute");
            if (scenePara == null) scenePara = GameObject.Find("Untitled");
            if (scenePara != null && scenePara.GetComponentInChildren<MeshRenderer>(true) != null)
            {
                parachuteTransform = scenePara.transform;
            }
        }

#if UNITY_EDITOR
        // 3. Editörde prefab atanmamışsa Assets/_Project/Assets/Parachute/Untitled modelini otomatik bul
        if (parachuteTransform == null && parachutePrefab == null)
        {
            string[] guids = AssetDatabase.FindAssets("Untitled t:Model", new[] { "Assets/_Project/Assets/Parachute" });
            if (guids != null && guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                parachutePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
        }
#endif

        // 4. Hâlâ sahnede örnek yoksa ve parachutePrefab doluysa oluştur
        if (parachuteTransform == null && parachutePrefab != null && Application.isPlaying)
        {
            GameObject inst = Instantiate(parachutePrefab, transform);
            inst.name = "Parachute";
            parachuteTransform = inst.transform;
        }

        if (parachuteTransform == null) return;

        // Paraşütte fiziksel Collider varsa kaldır ki oyuncuya veya kameraya engel olmasın
        Collider[] paraCols = parachuteTransform.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < paraCols.Length; i++)
        {
            if (paraCols[i] != null)
            {
                if (Application.isPlaying) Destroy(paraCols[i]);
                else DestroyImmediate(paraCols[i]);
            }
        }

        // Aşağıdan yukarı bakıldığında paraşüt kubbesinin içinin de görünmesi için Two-Sided yap
        MeshRenderer[] paraRends = parachuteTransform.GetComponentsInChildren<MeshRenderer>(true);
        foreach (MeshRenderer mr in paraRends)
        {
            if (mr == null) continue;
            mr.shadowCastingMode = ShadowCastingMode.TwoSided;
            if (Application.isPlaying && mr.material != null && mr.material.HasProperty("_Cull"))
            {
                mr.material.SetInt("_Cull", (int)CullMode.Off);
            }
        }

        // Paraşütün iplerinin en alt ucunu (bounds.min.y) SlotMachine'in tam üst merkezine (bounds.max.y) hizala!
        if (cachedBodyRenderer != null && paraRends.Length > 0)
        {
            Bounds bodyB = cachedBodyRenderer.bounds;
            Bounds paraB = paraRends[0].bounds;
            for (int i = 1; i < paraRends.Length; i++)
            {
                if (paraRends[i] != null) paraB.Encapsulate(paraRends[i].bounds);
            }

            Vector3 ropeBottomTipWorld = new Vector3(paraB.center.x, paraB.min.y, paraB.center.z);
            Vector3 machineRoofCenterWorld = new Vector3(bodyB.center.x, bodyB.max.y - 0.03f, bodyB.center.z);

            // Eğer zaten Parachute_RopeKnotPivot içindeyse önce dışarı al
            Transform existingKnot = transform.Find("Parachute_RopeKnotPivot");
            if (parachuteTransform.parent == existingKnot && existingKnot != null)
            {
                parachuteTransform.SetParent(transform, true);
            }

            // İplerin en alt düğüm noktasını makinenin çatısına tam oturt
            Vector3 shift = machineRoofCenterWorld - ropeBottomTipWorld;
            parachuteTransform.position += shift;

            if (Application.isPlaying)
            {
                if (existingKnot == null)
                {
                    GameObject knotObj = new GameObject("Parachute_RopeKnotPivot");
                    existingKnot = knotObj.transform;
                    existingKnot.SetParent(transform, false);
                }
                existingKnot.position = machineRoofCenterWorld;
                existingKnot.rotation = transform.rotation;
                existingKnot.localScale = Vector3.one;

                parachuteTransform.SetParent(existingKnot, true);
                parachuteRopeKnotPivot = existingKnot;
                parachuteKnotInitialScale = existingKnot.localScale;
            }
            else
            {
                parachuteTransform.SetParent(transform, true);
            }
        }
    }

    private IEnumerator ParachuteSkyDropMasterRoutine()
    {
        // ArenaGenerator tarafından yanlışlıkla bu objenin altına "Ground_Support" eklendiyse gökyüzüne çıkarmadan önce ayır!
        Transform groundSupport = transform.Find("Ground_Support");
        if (groundSupport != null)
        {
            groundSupport.SetParent(transform.parent, true);
        }

        // Makinenin ineceği asıl zemin koordinatını ve rotasyonunu kaydet
        Vector3 targetGroundPos = transform.position;
        Quaternion targetGroundRot = transform.rotation;

        SetupAndAlignParachuteForDrop();

        float startHeight = Mathf.Max(12f, skyDropStartHeight);
        Vector3 skyStartPos = targetGroundPos + Vector3.up * startHeight;

        // Belirlenen aşamaya/süreci (skyDropDelaySeconds) beklerken gökyüzünde gizli tut
        if (skyDropDelaySeconds > 0.05f)
        {
            isWaitingForSkyDrop = true;
            transform.position = skyStartPos;
            SetMachineAndParachuteVisible(false);

            yield return new WaitForSeconds(skyDropDelaySeconds);

            SetMachineAndParachuteVisible(true);
            isWaitingForSkyDrop = false;
        }

        // Gökyüzünden Paraşütle Süzülme Başlıyor!
        isParachuteDescending = true;
        if (parachuteRopeKnotPivot != null)
            parachuteRopeKnotPivot.gameObject.SetActive(true);
        else if (parachuteTransform != null)
            parachuteTransform.gameObject.SetActive(true);

        transform.position = skyStartPos;

        float currentY = skyStartPos.y;
        float elapsed = 0f;
        float randomPhase = Random.Range(0f, 10f);

        while (currentY > targetGroundPos.y + 0.01f)
        {
            float dt = Time.deltaTime;
            elapsed += dt;

            // Yükseklik oranı: 1 (Gökyüzünde) -> 0 (Yere değdi)
            float heightRemaining = currentY - targetGroundPos.y;
            float normalizedHeight = Mathf.Clamp01(heightRemaining / startHeight);

            // Yere son 4 metre kala gerçek paraşüt frenlemesi (Flare etkisi)
            float flareSlowdown = Mathf.Lerp(0.58f, 1.0f, Mathf.Clamp01(heightRemaining / 4.5f));
            float currentFallSpeed = Mathf.Max(2.2f, parachuteDescentSpeed * flareSlowdown);

            currentY = Mathf.MoveTowards(currentY, targetGroundPos.y, currentFallSpeed * dt);

            // 1. RÜZGARDA YATAY SÜZÜLME (Yere yaklaştıkça tam kendi alanının merkezine sıfırlanır)
            float envelope = Mathf.Sin(normalizedHeight * Mathf.PI); // Başta 0, ortada 1, yere inerken 0!
            float driftX = Mathf.Sin(elapsed * 1.35f + randomPhase) * 1.45f * envelope;
            float driftZ = Mathf.Cos(elapsed * 1.05f + randomPhase) * 1.15f * envelope;

            transform.position = new Vector3(targetGroundPos.x + driftX, currentY, targetGroundPos.z + driftZ);

            // 2. MAKİNENİN SARKAÇ (PENDULUM) SALINIMI (Kaskatı inmez, havada ağır yük gibi salınır)
            float swayRoll = Mathf.Sin(elapsed * 2.1f + randomPhase) * windPendulumSwayAngle * Mathf.Clamp01(normalizedHeight * 1.4f);
            float swayPitch = Mathf.Cos(elapsed * 1.65f + randomPhase) * (windPendulumSwayAngle * 0.7f) * Mathf.Clamp01(normalizedHeight * 1.4f);
            float swayYaw = Mathf.Sin(elapsed * 0.85f + randomPhase) * 12f * envelope;

            transform.rotation = targetGroundRot * Quaternion.Euler(swayPitch, swayYaw, swayRoll);

            // 3. PARAŞÜTÜN BAĞIMSIZ ESNEMESİ VE KUBBENİN NEFES ALMASI (Kumaş & Hava Direnci Hissiyatı)
            if (parachuteRopeKnotPivot != null)
            {
                // Paraşüt kubbesi makinenin salınımını hafif gecikmeli takip eder (İpler çatıda sabit kalır!)
                float lagRoll = -Mathf.Cos(elapsed * 2.1f + randomPhase) * 4.5f;
                float lagPitch = Mathf.Sin(elapsed * 1.8f + randomPhase) * 3.8f;
                float gustTwist = Mathf.Sin(elapsed * 3.2f) * 4.0f;
                parachuteRopeKnotPivot.localRotation = Quaternion.Euler(lagPitch, gustTwist, lagRoll);

                // Kubbe içine dolan havayla organik olarak şişip iner
                float breath = Mathf.Sin(elapsed * 4.2f + randomPhase) * canopyBreathingIntensity;
                parachuteRopeKnotPivot.localScale = new Vector3(
                    parachuteKnotInitialScale.x * (1f + breath),
                    parachuteKnotInitialScale.y * (1f - breath * 0.65f),
                    parachuteKnotInitialScale.z * (1f + breath)
                );
            }

            yield return null;
        }

        // =========================================================================================
        // YERE İNİŞ ANI (TOUCHDOWN): Tam Kendi Alanına Oturur, Toz Halkası Çıkarır ve Paraşüt Söner!
        // =========================================================================================
        transform.position = targetGroundPos;
        transform.rotation = targetGroundRot;
        isParachuteDescending = false;

        if (cachedBodyRenderer != null)
            machineBodyWorldBounds = cachedBodyRenderer.bounds;

        AudioManager.PlayLand();
        SpawnLandingDustRingVFX(targetGroundPos);

        // Makine yere değdiğinde hafif bir ağırlık esnemesi yapar
        StartCoroutine(MachineLandingSettleBounceRoutine(targetGroundRot));

        // Paraşüt bir anda yok olmaz! İpler gevşer, yana devrilir, havası söner ve gerçekçi şekilde kaybolur
        Transform activeParaRoot = parachuteRopeKnotPivot != null ? parachuteRopeKnotPivot : parachuteTransform;
        if (activeParaRoot != null)
        {
            StartCoroutine(CollapseAndDeflateParachuteRoutine(activeParaRoot, targetGroundPos.y));
        }
    }

    private IEnumerator MachineLandingSettleBounceRoutine(Quaternion baseRot)
    {
        float duration = 0.28f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duration);
            float tilt = Mathf.Sin(p * Mathf.PI * 2f) * (1f - p) * 2.5f;
            transform.rotation = baseRot * Quaternion.Euler(tilt, 0f, -tilt * 0.7f);
            yield return null;
        }
        transform.rotation = baseRot;
    }

    // YERE İNDİKTEN SONRA PARAŞÜTÜN GERÇEKÇİ SÖNME, YANA DEVRİLME VE KAYBOLMA ANİMASYONU:
    private IEnumerator CollapseAndDeflateParachuteRoutine(Transform paraRoot, float groundY)
    {
        if (paraRoot == null) yield break;

        // Paraşütü makineden ayır ki makine sabit dururken paraşüt bağımsızca yana devrilip sönebilsin
        paraRoot.SetParent(null, true);

        Vector3 startPos = paraRoot.position;
        Quaternion startRot = paraRoot.rotation;
        Vector3 startScale = paraRoot.localScale;

        // Rüzgarın estiği yöne doğru (sağ-öne) 68 derece devrilme açısı
        Vector3 fallDirection = (transform.right * 0.8f + transform.forward * 0.6f).normalized;
        Quaternion fallenRot = Quaternion.AngleAxis(68f, fallDirection) * startRot;

        // İpler gevşediği için paraşüt düğümü zemine ve rüzgar yönüne doğru çöker
        Vector3 endPos = new Vector3(
            startPos.x + transform.forward.x * 0.85f - transform.right.x * 0.65f,
            groundY + 0.12f,
            startPos.z + transform.forward.z * 0.85f - transform.right.z * 0.65f
        );

        // Materyalleri yumuşak sönümleme (Fade) için hazırla
        MeshRenderer[] rends = paraRoot.GetComponentsInChildren<MeshRenderer>(true);
        List<Material> runtimeMats = new List<Material>();
        List<Color> origColors = new List<Color>();

        foreach (MeshRenderer r in rends)
        {
            if (r == null) continue;
            Material m = r.material;
            runtimeMats.Add(m);
            Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : (m.HasProperty("_Color") ? m.color : Color.white);
            origColors.Add(c);
        }

        float duration = Mathf.Max(1.0f, parachuteCollapseDuration);
        float elapsed = 0f;
        bool spawnedClothPuff = false;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // 1. İplerin gevşeyip kubbenin aşağı ve yana doğru devrilmesi (Ease-In-Out)
            float fallCurve = Mathf.SmoothStep(0f, 1f, Mathf.Pow(t, 0.85f));
            paraRoot.position = Vector3.Lerp(startPos, endPos, fallCurve);
            paraRoot.rotation = Quaternion.Slerp(startRot, fallenRot, fallCurve);

            // 2. KUBBENİN HAVASININ SÖNMESİ (Deflation):
            // İlk %40'ta kubbe yere vurunca yanlara hafif yayılır (1.10x), ardından büzüşüp kağıt gibi yassılaşır (Y -> 0.03)!
            float billowOut = Mathf.Sin(t * Mathf.PI) * 0.12f;
            float crumpleXZ = Mathf.Lerp(1f, 0.32f, Mathf.Pow(t, 1.6f)) + billowOut;
            float deflateY = Mathf.Lerp(1f, 0.02f, Mathf.Pow(t, 1.15f));

            paraRoot.localScale = new Vector3(
                startScale.x * crumpleXZ,
                startScale.y * deflateY,
                startScale.z * crumpleXZ
            );

            // Kubbe yere serilirken hafif bir rüzgar/kumaş dumanı çıkar
            if (!spawnedClothPuff && t >= 0.55f)
            {
                spawnedClothPuff = true;
                SpawnLandingDustRingVFX(paraRoot.position);
            }

            // 3. Son aşamada (%60 -> %100) rengini karartıp şeffaflaştırarak izsiz yok et
            if (t > 0.55f)
            {
                float fadeT = (t - 0.55f) / 0.45f;
                float alpha = 1f - fadeT;
                for (int i = 0; i < runtimeMats.Count; i++)
                {
                    Material m = runtimeMats[i];
                    if (m == null) continue;
                    Color c = Color.Lerp(origColors[i], new Color(0.2f, 0.2f, 0.2f, 0f), fadeT * 0.7f);
                    c.a = alpha;
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                    if (m.HasProperty("_Color")) m.SetColor("_Color", c);
                }
            }

            yield return null;
        }

        Destroy(paraRoot.gameObject);
    }

    private void SetMachineAndParachuteVisible(bool visible)
    {
        Renderer[] allRends = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < allRends.Length; i++)
        {
            if (allRends[i] != null && (hologramRoot == null || !allRends[i].transform.IsChildOf(hologramRoot)))
                allRends[i].enabled = visible;
        }

        if (reelCanvasRoot != null)
            reelCanvasRoot.gameObject.SetActive(visible);

        Collider[] allCols = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < allCols.Length; i++)
        {
            if (allCols[i] != null)
                allCols[i].enabled = visible;
        }
    }

    private void SpawnLandingDustRingVFX(Vector3 centerPos)
    {
        GameObject dustObj = new GameObject("VFX_JackpotLandingDust");
        dustObj.transform.position = centerPos + Vector3.up * 0.2f;

        ParticleSystem ps = dustObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
        main.gravityModifier = -0.15f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.92f, 0.90f, 0.85f, 0.80f),
            new Color(0.72f, 0.70f, 0.66f, 0.65f)
        );

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 28) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.85f;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.35f, 1.3f), new Keyframe(1f, 0f));
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        var renderer = dustObj.GetComponent<ParticleSystemRenderer>();
        if (sharedDustMaterial == null)
        {
            Shader sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            sharedDustMaterial = new Material(sh);
        }
        renderer.sharedMaterial = sharedDustMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;

        ps.Play();
        Destroy(dustObj, 1.1f);
    }

    // =========================================================================================
    // MAKARA PENCERESİ VE KOL HİZALAMA SİSTEMİ
    // =========================================================================================
    [ContextMenu("Makaraları Kirazlı Pencereye Şimdi Otomatik Oturt")]
    public void SetupCollidersAndAutoLocateWindow()
    {
        EnsureDefaultSymbolPoolIfEmpty();
        FindAndSetupBodyAndLever(out MeshRenderer bodyRenderer);

        if (bodyRenderer == null) return;

        Transform existing = transform.Find("JackpotReels_WorldCanvas");

        // Elle ortaladığın yeri asla sıfırlamaz!
        if (existing != null && keepManualCanvasTransform && existing.localPosition.sqrMagnitude > 0.001f)
        {
            Vector3 lockedLocalPos = existing.localPosition;
            Quaternion lockedLocalRot = existing.localRotation;
            Vector3 lockedLocalScale = existing.localScale;

            RebuildReelContentsInsideCanvas(existing.gameObject);

            reelCanvasRoot.localPosition = lockedLocalPos;
            reelCanvasRoot.localRotation = lockedLocalRot;
            reelCanvasRoot.localScale = lockedLocalScale;

            RefreshReelsInitialStaticIcons();
            return;
        }

        Bounds worldB = bodyRenderer.bounds;
        Vector3 minL = transform.InverseTransformPoint(worldB.min);
        Vector3 maxL = transform.InverseTransformPoint(worldB.max);
        Vector3 localMin = Vector3.Min(minL, maxL);
        Vector3 localMax = Vector3.Max(minL, maxL);
        Vector3 localSize = localMax - localMin;
        Vector3 localCenter = (localMin + localMax) * 0.5f;

        float leverSideSign = -1f;
        if (leverTransform != null)
        {
            MeshRenderer lr = leverTransform.GetComponent<MeshRenderer>();
            if (lr != null)
            {
                Vector3 levLocal = transform.InverseTransformPoint(lr.bounds.center);
                leverSideSign = (levLocal.x >= localCenter.x) ? 1f : -1f;
            }
        }

        float windowLocalX = localCenter.x + (leverSideSign * localSize.x * 0.048f) + windowFineOffset.x;
        float windowLocalY = localMin.y + (localSize.y * 0.748f) + windowFineOffset.y;
        float windowLocalZ = localMin.z + (localSize.z * 0.115f) + windowFineOffset.z;

        Vector2 fullWindowSize = new Vector2(
            localSize.x * 0.475f * Mathf.Max(0.2f, windowSizeScale.x),
            localSize.y * 0.278f * Mathf.Max(0.2f, windowSizeScale.y)
        );

        GameObject canvasObj;
        if (existing != null)
        {
            canvasObj = existing.gameObject;
        }
        else
        {
            canvasObj = new GameObject("JackpotReels_WorldCanvas", typeof(RectTransform), typeof(Canvas));
            canvasObj.transform.SetParent(transform, false);
        }

        RebuildReelContentsInsideCanvas(canvasObj);

        float pixelWidth = 360f;
        float pixelHeight = 210f;

        reelCanvasRoot.anchorMin = new Vector2(0.5f, 0.5f);
        reelCanvasRoot.anchorMax = new Vector2(0.5f, 0.5f);
        reelCanvasRoot.pivot = new Vector2(0.5f, 0.5f);
        reelCanvasRoot.localPosition = new Vector3(windowLocalX, windowLocalY, windowLocalZ);
        reelCanvasRoot.localEulerAngles = Vector3.zero;
        reelCanvasRoot.localScale = new Vector3(
            fullWindowSize.x / pixelWidth,
            fullWindowSize.y / pixelHeight,
            0.001f
        );

        RefreshReelsInitialStaticIcons();
    }

    private void RebuildReelContentsInsideCanvas(GameObject canvasObj)
    {
        for (int i = canvasObj.transform.childCount - 1; i >= 0; i--)
        {
            GameObject ch = canvasObj.transform.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(ch);
            else DestroyImmediate(ch);
        }

        Canvas c = canvasObj.GetComponent<Canvas>();
        if (c == null) c = canvasObj.AddComponent<Canvas>();
        c.renderMode = RenderMode.WorldSpace;
        c.sortingOrder = 30;

        reelCanvasRoot = canvasObj.GetComponent<RectTransform>();
        float pixelWidth = 360f;
        float pixelHeight = 210f;
        reelCanvasRoot.sizeDelta = new Vector2(pixelWidth, pixelHeight);

        GameObject backdropObj = new GameObject("WindowSolidBackdrop");
        backdropObj.transform.SetParent(reelCanvasRoot, false);
        RectTransform bdRT = backdropObj.AddComponent<RectTransform>();
        bdRT.anchorMin = Vector2.zero;
        bdRT.anchorMax = Vector2.one;
        bdRT.offsetMin = new Vector2(-10f, -10f);
        bdRT.offsetMax = new Vector2(10f, 10f);
        Image bdImg = backdropObj.AddComponent<Image>();
        bdImg.color = new Color(0.14f, 0.13f, 0.12f, 1f);

        float colWidth = 112f;
        float colSpacing = 8f;
        float slotH = 98f;

        for (int r = 0; r < 3; r++)
        {
            GameObject colObj = new GameObject($"ReelWindow_{r + 1}");
            colObj.transform.SetParent(reelCanvasRoot, false);
            RectTransform colRT = colObj.AddComponent<RectTransform>();
            float posX = (r - 1) * (colWidth + colSpacing);
            colRT.anchoredPosition = new Vector2(posX, 0f);
            colRT.sizeDelta = new Vector2(colWidth, pixelHeight);

            Image drumBg = colObj.AddComponent<Image>();
            drumBg.color = new Color(0.89f, 0.85f, 0.76f, 1f);

            colObj.AddComponent<RectMask2D>();

            GameObject stripObj = new GameObject("SpinStrip");
            stripObj.transform.SetParent(colObj.transform, false);
            RectTransform stripRT = stripObj.AddComponent<RectTransform>();
            stripRT.anchoredPosition = Vector2.zero;
            stripRT.sizeDelta = new Vector2(colWidth, pixelHeight);

            ReelColumnUI reelCol = new ReelColumnUI
            {
                maskRect = colRT,
                stripContainer = stripRT,
                slotImages = new Image[ITEMS_PER_REEL_STRIP],
                slotFrames = new Image[ITEMS_PER_REEL_STRIP],
                slotBadges = new TextMeshProUGUI[ITEMS_PER_REEL_STRIP],
                slotHeight = slotH,
                currentScrollOffset = 0f
            };

            for (int i = 0; i < ITEMS_PER_REEL_STRIP; i++)
            {
                GameObject itemObj = new GameObject($"SlotItem_{i}");
                itemObj.transform.SetParent(stripRT, false);
                RectTransform itemRT = itemObj.AddComponent<RectTransform>();
                itemRT.sizeDelta = new Vector2(colWidth - 8f, slotH - 8f);

                Image frameImg = itemObj.AddComponent<Image>();
                frameImg.sprite = GetOrCreateDefaultFrameSprite();
                frameImg.color = Color.white;

                GameObject iconObj = new GameObject("IconSprite");
                iconObj.transform.SetParent(itemObj.transform, false);
                RectTransform iconRT = iconObj.AddComponent<RectTransform>();
                iconRT.anchorMin = new Vector2(0.16f, 0.28f);
                iconRT.anchorMax = new Vector2(0.84f, 0.92f);
                iconRT.offsetMin = Vector2.zero;
                iconRT.offsetMax = Vector2.zero;

                Image iconImg = iconObj.AddComponent<Image>();
                iconImg.preserveAspect = true;

                GameObject badgeObj = new GameObject("BadgeLabel");
                badgeObj.transform.SetParent(itemObj.transform, false);
                RectTransform bRT = badgeObj.AddComponent<RectTransform>();
                bRT.anchorMin = new Vector2(0.02f, 0.02f);
                bRT.anchorMax = new Vector2(0.98f, 0.28f);
                bRT.offsetMin = Vector2.zero;
                bRT.offsetMax = Vector2.zero;

                TextMeshProUGUI badgeTmp = badgeObj.AddComponent<TextMeshProUGUI>();
                badgeTmp.fontSize = 13.5f;
                badgeTmp.fontStyle = FontStyles.Bold;
                badgeTmp.alignment = TextAlignmentOptions.Center;
                badgeTmp.color = new Color(0.12f, 0.10f, 0.08f, 1f);
                badgeTmp.enableAutoSizing = true;
                badgeTmp.fontSizeMin = 7f;
                badgeTmp.fontSizeMax = 13.5f;
                badgeTmp.overflowMode = TextOverflowModes.Truncate;
                LocalizationManager.EnsureFontSupportForText(badgeTmp);
                badgeTmp.textWrappingMode = TextWrappingModes.Normal;

                reelCol.slotFrames[i] = frameImg;
                reelCol.slotImages[i] = iconImg;
                reelCol.slotBadges[i] = badgeTmp;
            }

            GameObject shadeObj = new GameObject("CylinderDepthShadow");
            shadeObj.transform.SetParent(colObj.transform, false);
            RectTransform shadeRT = shadeObj.AddComponent<RectTransform>();
            shadeRT.anchorMin = Vector2.zero;
            shadeRT.anchorMax = Vector2.one;
            shadeRT.offsetMin = Vector2.zero;
            shadeRT.offsetMax = Vector2.zero;
            Image shadeImg = shadeObj.AddComponent<Image>();
            shadeImg.sprite = GetOrCreateCylinderShadowSprite();
            shadeImg.color = Color.white;
            shadeImg.raycastTarget = false;

            reelColumns[r] = reelCol;
            UpdateReelSlotPositions(reelCol, 0f);
        }

        GameObject paylineObj = new GameObject("CenterPayline");
        paylineObj.transform.SetParent(reelCanvasRoot, false);
        RectTransform plRT = paylineObj.AddComponent<RectTransform>();
        plRT.anchoredPosition = Vector2.zero;
        plRT.sizeDelta = new Vector2(pixelWidth, 3.5f);
        Image plImg = paylineObj.AddComponent<Image>();
        plImg.color = new Color(0.85f, 0.15f, 0.12f, 0.45f);
        plImg.raycastTarget = false;
    }

    [ContextMenu("Makara Yazı Yönünü Ters Çevir (Flip 180)")]
    public void FlipReelCanvas180()
    {
        Transform existing = transform.Find("JackpotReels_WorldCanvas");
        if (existing != null)
        {
            existing.Rotate(0f, 180f, 0f, Space.Self);
        }
    }

    private void ApplyLeverPoseAtAngle(float pullRatio01)
    {
        if (leverTransform == null) return;

        float currentAngle = leverSignedPullAngle * pullRatio01;
        Quaternion qDelta = Quaternion.AngleAxis(currentAngle, leverPullAxisInParentSpace);

        leverTransform.localPosition = leverHingeInParentSpace + qDelta * (leverInitialLocalPos - leverHingeInParentSpace);
        leverTransform.localRotation = qDelta * leverInitialLocalRot;
    }

    // =========================================================================================
    // 10 ÖZELLİK, 4 NADİRLİK RENGİ VE ŞANS (LUCK) BAĞLANTISI
    // =========================================================================================
    [ContextMenu("10 Varsayılan Jackpot Ödülünü Otomatik Doldur")]
    public void EnsureDefaultSymbolPoolIfEmpty()
    {
        if (symbolPool != null && symbolPool.Count >= 10 && symbolPool[8].rewardType == JackpotRewardType.ApocalypseScreenWipe)
            return;

        symbolPool = new List<JackpotSymbolDefinition>
        {
            new JackpotSymbolDefinition {
                symbolName = "TAM ŞİFA & +75 MAKSİMUM CAN",
                shortBadgeText = "+75 CAN",
                symbolTint = new Color(0.12f, 0.62f, 0.22f),
                rarity = JackpotRarity.Common,
                rewardType = JackpotRewardType.TeamMaxHealthAndHeal,
                rewardValue = 75f
            },
            new JackpotSymbolDefinition {
                symbolName = "TAKIM HASAR TAKVİYESİ (+%30 Hasar & İtme)",
                shortBadgeText = "+%30 HASAR",
                symbolTint = new Color(0.78f, 0.16f, 0.16f),
                rarity = JackpotRarity.Common,
                rewardType = JackpotRewardType.TeamDamageBoost,
                rewardValue = 0.30f
            },
            new JackpotSymbolDefinition {
                symbolName = "SERİ TETİK (+%30 Atak Hızı & +1.5 Hız)",
                shortBadgeText = "+%30 HIZ",
                symbolTint = new Color(0.82f, 0.45f, 0.05f),
                rarity = JackpotRarity.Common,
                rewardType = JackpotRewardType.TeamAttackSpeedBoost,
                rewardValue = 0.30f
            },
            new JackpotSymbolDefinition {
                symbolName = "ÇELİK KALE (+35 Zırh & +%8 Can Çalma)",
                shortBadgeText = "ZIRH & VAMPİR",
                symbolTint = new Color(0.95f, 0.98f, 1f),
                rarity = JackpotRarity.Rare,
                rewardType = JackpotRewardType.TeamArmorAndLifeSteal,
                rewardValue = 35f
            },
            new JackpotSymbolDefinition {
                symbolName = "KESKİN İSABET (+%20 Kritik Şans & +%50 Kritik Hasar)",
                shortBadgeText = "KRİTİK GÜÇ",
                symbolTint = new Color(1f, 0.92f, 0.55f),
                rarity = JackpotRarity.Rare,
                rewardType = JackpotRewardType.TeamCritBoost,
                rewardValue = 20f
            },
            new JackpotSymbolDefinition {
                symbolName = "FIRTINA ADIM (+2.2 Hız, +1 Hava Zıplaması & +2 Sekme)",
                shortBadgeText = "HIZ & SEKME",
                symbolTint = new Color(0.85f, 1f, 0.95f),
                rarity = JackpotRarity.Rare,
                rewardType = JackpotRewardType.TeamMoveAndAirJump,
                rewardValue = 2.2f
            },
            new JackpotSymbolDefinition {
                symbolName = "MERMİ TUFANI (+2 Mermi, +%30 Boyut & -0.25s Süre)",
                shortBadgeText = "+2 MERMİ",
                symbolTint = new Color(1f, 0.92f, 1f),
                rarity = JackpotRarity.Epic,
                rewardType = JackpotRewardType.TeamProjectileBarrage,
                rewardValue = 2f
            },
            new JackpotSymbolDefinition {
                symbolName = "ALTIN MİLYARDERİ (+200 Altın & +%35 Altın Çarpanı)",
                shortBadgeText = "+200 ALTIN",
                symbolTint = new Color(1f, 0.92f, 0.35f),
                rarity = JackpotRarity.Epic,
                rewardType = JackpotRewardType.TeamPersonalGoldJackpot,
                isTeamReward = false,
                rewardValue = 200f
            },
            new JackpotSymbolDefinition {
                symbolName = "KIYAMET İNFAZCISI (Tüm Düşmanları Yok Eder + %40 Elit Hasarı)",
                shortBadgeText = "KIYAMET!",
                symbolTint = new Color(0.55f, 0.05f, 0.08f),
                rarity = JackpotRarity.Legendary,
                rewardType = JackpotRewardType.ApocalypseScreenWipe,
                rewardValue = 0.40f
            },
            new JackpotSymbolDefinition {
                symbolName = "TANRISAL YÜKSELİŞ (Diriliş + %65 Hasar, %40 Hız, +1 Mermi, +100 Can)",
                shortBadgeText = "TANRISAL GÜÇ",
                symbolTint = new Color(0.15f, 0.10f, 0.05f),
                rarity = JackpotRarity.Legendary,
                rewardType = JackpotRewardType.GodModeAscensionAndRevive,
                rewardValue = 0.65f
            }
        };
    }

    public int GetCurrentSpinCost()
    {
        if (totalSpinsUsed <= 0) return baseSpinCost;
        float mult = Mathf.Max(1.34f, costMultiplierPerSpin);
        float raw = (baseSpinCost * Mathf.Pow(mult, totalSpinsUsed)) + (totalSpinsUsed * costIncreasePerSpin * 0.6f);
        return Mathf.RoundToInt(raw);
    }

    private bool wasShowingLocalPrompt = false;

    private void Update()
    {
        if (isWaitingForSkyDrop)
        {
            if (wasShowingLocalPrompt)
            {
                UIManager.SetJackpotInteractPrompt(false);
                wasShowingLocalPrompt = false;
            }
            return;
        }

        if (resultBannerTimer > 0f)
        {
            resultBannerTimer -= Time.deltaTime;
            if (resultBannerTimer <= 0f)
                currentResultBanner = "";
        }

        PlayerStats localPlayer = FindLocalPlayer();
        bool isNear = false;

        if (localPlayer != null && !localPlayer.IsIncapacitated)
        {
            Vector3 checkOrigin = transform.position;
            checkOrigin.y = localPlayer.transform.position.y;
            float dist = Vector3.Distance(checkOrigin, localPlayer.transform.position);

            if (dist <= interactRange)
            {
                isNear = true;
                if (!isSpinning && !isParachuteDescending && Input.GetKeyDown(KeyCode.E) && !UIManager.IsGamePausedOrModalOpen)
                {
                    TryStartJackpotSpin(localPlayer);
                }
            }
        }

        if (isNear && !isParachuteDescending)
        {
            wasShowingLocalPrompt = true;
            if (isSpinning)
            {
                UIManager.SetJackpotInteractPrompt(!rewardShown, customStatus: "<color=#FFE047>" + LocalizationManager.Get("SLOT_SPIN") + "</color>");
            }
            else if (!string.IsNullOrEmpty(currentResultBanner) && resultBannerTimer > 0f)
            {
                UIManager.SetJackpotInteractPrompt(!rewardShown, customStatus: currentResultBanner);
            }
            else
            {
                GetLuckModifiedRarityChances(localPlayer, out float cPct, out float rPct, out float ePct, out float lPct);
                int cost = GetCurrentSpinCost();
                // Hem Singleplayer hem Multiplayer'da Ortak Kasa (sharedGold) miktarını baz al:
                int availableGold = GameManager.Instance != null ? GameManager.Instance.sharedGold : 0;
                float myLuck = TeamLuck(localPlayer);
                UIManager.SetJackpotInteractPrompt(true, cost, availableGold, cPct, rPct, ePct, lPct, myLuck, cursePct: CurseChance(myLuck));
            }
        }
        else if (wasShowingLocalPrompt)
        {
            UIManager.SetJackpotInteractPrompt(false);
            wasShowingLocalPrompt = false;
        }
    }

    internal void TryStartJackpotSpin(PlayerStats spinner)
    {
        if (isSpinning || isParachuteDescending || isWaitingForSkyDrop || GameManager.Instance == null) return;

        if (!spinner || spinner.IsIncapacitated) return;
        Vector3 offset = spinner.transform.position - transform.position;
        offset.y = 0f;
        if (offset.sqrMagnitude > interactRange * interactRange) return;
        var network = NetworkManager.Instance;
        if (network && network.isNetworkActive && !network.isRoomHost)
        {
            network.RequestJackpot(transform.position);
            return;
        }

        int cost = GetCurrentSpinCost();

        // Hem Singleplayer hem Multiplayer'da SADECE Ortak Kasa (sharedGold) ile çekilir!
        if (!GameManager.Instance.TrySpendSharedGold(cost, $"Jackpot Spin #{totalSpinsUsed + 1}"))
        {
            AudioManager.PlayUIHover();
            rewardShown = false;
            currentResultBanner = $"<color=#FF8B79>{LocalizationManager.Get("SLOT_FUNDS")}  {GameManager.Instance.sharedGold} / {cost}</color>";
            resultBannerTimer = 2.0f;
            return;
        }

        totalSpinsUsed++;
        if (spinner != null && spinner.isLocalPlayer)
            AchievementService.RecordSlotSpin();
        AudioManager.PlayStorePurchase();

        int winningSymbolIndex = PickWeightedSymbolIndex(spinner);
        if (network && network.isNetworkActive)
            network.BroadcastJackpot("JPOTSTART", winningSymbolIndex, spinner.playerSlotIndex, totalSpinsUsed, transform.position);
        StartCoroutine(SpinJackpotRoutine(winningSymbolIndex, spinner, false));
    }

    private static float TeamLuck(PlayerStats spinner)
    {
        float effectiveLuck = spinner != null ? Mathf.Max(0f, spinner.luck) : 0f;
        for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
        {
            PlayerStats p = PlayerStats.ActivePlayers[i];
            if (p != null && !p.isDead)
                effectiveLuck = Mathf.Max(effectiveLuck, p.luck);
        }

        return Mathf.Min(60f, effectiveLuck);
    }

    private static float CurseChance(float luck) => 25f - luck * 0.25f;

    public void GetLuckModifiedRarityChances(PlayerStats spinner, out float commonPct, out float rarePct, out float epicPct, out float legendaryPct)
    {
        float effectiveLuck = TeamLuck(spinner);
        float wCommon = Mathf.Max(12f, baseRarityWeights.x - (effectiveLuck * 0.85f));
        float wRare = baseRarityWeights.y + (effectiveLuck * 0.90f);
        float wEpic = baseRarityWeights.z + (effectiveLuck * 0.75f);
        float wLeg = baseRarityWeights.w + (effectiveLuck * 0.25f);

        float total = wCommon + wRare + wEpic + wLeg;
        float beneficial = 100f - CurseChance(effectiveLuck);
        commonPct = wCommon / total * beneficial;
        rarePct = wRare / total * beneficial;
        epicPct = wEpic / total * beneficial;
        legendaryPct = wLeg / total * beneficial;
    }

    private int PickWeightedSymbolIndex(PlayerStats spinner)
    {
        EnsureDefaultSymbolPoolIfEmpty();
        if (symbolPool == null || symbolPool.Count == 0) return 0;

        GetLuckModifiedRarityChances(spinner, out float cPct, out float rPct, out float ePct, out float lPct);

        float roll = Random.Range(0f, 100f);
        if (roll >= cPct + rPct + ePct + lPct)
            return Random.Range((int)JackpotRewardType.Frenzy, symbolPool.Count);
        JackpotRarity rolledRarity;
        if (roll < lPct)
            rolledRarity = JackpotRarity.Legendary;
        else if (roll < lPct + ePct)
            rolledRarity = JackpotRarity.Epic;
        else if (roll < lPct + ePct + rPct)
            rolledRarity = JackpotRarity.Rare;
        else
            rolledRarity = JackpotRarity.Common;

        List<int> candidates = new List<int>();
        for (int i = 0; i < symbolPool.Count; i++)
        {
            if (symbolPool[i].rarity == rolledRarity && !JackpotEffects.IsCurse(symbolPool[i].rewardType))
                candidates.Add(i);
        }

        if (candidates.Count == 0)
            return Random.Range(0, (int)JackpotRewardType.Frenzy);

        return candidates[Random.Range(0, candidates.Count)];
    }

    private Coroutine remoteSpin;
    private int resolvedSpin;

    private IEnumerator SpinJackpotRoutine(int winningSymbolIdx, PlayerStats spinner, bool visualOnly)
    {
        isSpinning = true;
        rewardShown = false;
         resultBannerTimer = thirdStopDuration + leverPullDownTime + 1.5f;

        if (leverTransform != null)
        {
            float t = 0f;
            while (t < leverPullDownTime)
            {
                t += Time.deltaTime;
                float p = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.01f, leverPullDownTime)));
                ApplyLeverPoseAtAngle(p);
                yield return null;
            }
            ApplyLeverPoseAtAngle(1f);
            AudioManager.PlayUIClick();

            if (leverHoldBottomTime > 0f)
                yield return new WaitForSeconds(leverHoldBottomTime);

            StartCoroutine(SpringLeverBackUpRoutine());
        }

        int varIdx = Random.Range(0, StopOrderVariations.Length);
        if (varIdx == lastUsedVariationIndex && StopOrderVariations.Length > 1)
            varIdx = (varIdx + 1) % StopOrderVariations.Length;
        lastUsedVariationIndex = varIdx;

        int[] stopOrder = StopOrderVariations[varIdx];

        float[] stopTimeForReel = new float[3];
        stopTimeForReel[stopOrder[0]] = firstStopDuration;
        stopTimeForReel[stopOrder[1]] = secondStopDuration;
        stopTimeForReel[stopOrder[2]] = thirdStopDuration;

        int lockedWinningSymbolIdx = Mathf.Clamp(winningSymbolIdx, 0, Mathf.Max(0, symbolPool.Count - 1));
        JackpotSymbolDefinition wonSymbol = symbolPool[lockedWinningSymbolIdx];

 
        bool[] reelStopped = { false, false, false };
        float[] reelSpeeds = { 2150f, 2350f, 2250f };
        float elapsed = 0f;
        float nextTickSoundTime = 0f;

        while (!reelStopped[0] || !reelStopped[1] || !reelStopped[2])
        {
            float dt = Time.deltaTime;
            elapsed += dt;

            if (Time.time >= nextTickSoundTime)
            {
                AudioManager.PlayUIHover();
                nextTickSoundTime = Time.time + 0.07f;
            }

            for (int r = 0; r < 3; r++)
            {
                if (reelStopped[r]) continue;

                ReelColumnUI col = reelColumns[r];
                if (col == null) { reelStopped[r] = true; continue; }

                if (elapsed < stopTimeForReel[r])
                {
                    col.currentScrollOffset += reelSpeeds[r] * dt;
                    if (col.currentScrollOffset >= col.slotHeight)
                    {
                        col.currentScrollOffset -= col.slotHeight;
                        ShiftAndRandomizeReelStrip(col, -1);
                    }
                    UpdateReelSlotPositions(col, col.currentScrollOffset);
                }
                else
                {
                    reelStopped[r] = true;
                    SetCenterSlotToWinningSymbol(col, lockedWinningSymbolIdx);
                    col.currentScrollOffset = 0f;
                    UpdateReelSlotPositions(col, 0f);
                    AudioManager.PlayUIClick();
                    StartCoroutine(BounceReelOnStopRoutine(col));

                    if (r == stopOrder[0])
                    {
                        string rHex = GetRarityColorHex(wonSymbol.rarity);
                     }
                }
            }

            yield return null;
        }

        if (visualOnly) yield break;
        currentResultBanner = "";
        resultBannerTimer = 0f;
        ApplyJackpotReward(wonSymbol, spinner, wonSymbol.isTeamReward);
        if (spinner != null && spinner.isLocalPlayer)
        {
            if (wonSymbol.rarity == JackpotRarity.Legendary)
                AchievementService.RecordLegendarySlotHit();
            else if (wonSymbol.rarity == JackpotRarity.Epic)
                AchievementService.RecordLuckyResult();
        }
        if (!JackpotEffects.IsCurse(wonSymbol.rewardType)) SpawnJackpotRaritySparks(wonSymbol.rarity);
        AudioManager.PlayStorePurchase();
        string rarityHex = JackpotEffects.IsCurse(wonSymbol.rewardType) ? "#FF737D" : GetRarityColorHex(wonSymbol.rarity);


        // 3. Kişisel ödülse veya yerel oyuncu çektiyse (veya takım ödülüyse) ekranda göster
        if (wonSymbol.isTeamReward || (spinner != null && spinner.isLocalPlayer))
        {
            string pName = spinner != null ? spinner.playerDisplayName : "";
            rewardShown = true;
            ShowResult(wonSymbol, pName);
        }

        // 4. Multiplayer'da diğer oyunculara bildir (Takım ödülüyse onların ekranında da çıkar, kişisel ise sadece kıvılcım görürler)
        if (NetworkManager.Instance && NetworkManager.Instance.isNetworkActive)
            NetworkManager.Instance.BroadcastJackpot("JPOT", lockedWinningSymbolIdx, spinner ? spinner.playerSlotIndex : 0, totalSpinsUsed, transform.position);

        currentResultBanner = $"<size=115%><b><color={rarityHex}>JACKPOT  {RewardText(wonSymbol)}</color></b></size>";
        resultBannerTimer = 4.5f;

        yield return new WaitForSeconds(0.35f);
        isSpinning = false;
    }

    private IEnumerator SpringLeverBackUpRoutine()
    {
        if (leverTransform == null) yield break;
        float t = 0f;
        while (t < leverSpringBackTime)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / Mathf.Max(0.01f, leverSpringBackTime));
            float overshoot = 1f - Mathf.Cos(p * Mathf.PI * 2.5f) * Mathf.Exp(-p * 5f);
            float currentRatio = Mathf.LerpUnclamped(1f, 0f, overshoot);
            ApplyLeverPoseAtAngle(currentRatio);
            yield return null;
        }
        leverTransform.localPosition = leverInitialLocalPos;
        leverTransform.localRotation = leverInitialLocalRot;
    }

    private IEnumerator BounceReelOnStopRoutine(ReelColumnUI col)
    {
        if (col == null) yield break;
        float duration = 0.20f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duration);
            float bounceOffset = Mathf.Sin(p * Mathf.PI) * (-col.slotHeight * 0.26f);
            UpdateReelSlotPositions(col, bounceOffset);
            yield return null;
        }
        UpdateReelSlotPositions(col, 0f);
    }

    private void ApplyJackpotRewardToAllPlayers(JackpotSymbolDefinition symbol, PlayerStats spinner)
    {
        if (symbol == null) return;

        if (symbol.rewardType == JackpotRewardType.ApocalypseScreenWipe)
        {
            List<Enemy> snapshot = new List<Enemy>(Enemy.ActiveEnemies);
            for (int i = 0; i < snapshot.Count; i++)
            {
                Enemy e = snapshot[i];
                if (e == null) continue;
                if (e.isBoss)
                    e.TakeDamage(e.maxHealth * 0.40f, spinner, true);
                else if (e.isElite)
                    e.TakeDamage(e.maxHealth * 0.75f, spinner, true);
                else
                    e.TakeDamage(e.currentHealth + 99999f, spinner, true);
            }

            for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
            {
                PlayerStats p = PlayerStats.ActivePlayers[i];
                if (p != null && !p.isDead)
                {
                    p.eliteDamageMultiplier += symbol.rewardValue;
                    p.damageMultiplier += 0.25f;
                }
            }
            return;
        }

        if (symbol.rewardType == JackpotRewardType.GodModeAscensionAndRevive)
        {
            PlayerStats.ReviveAllFallenPlayersFromJackpot(1.0f);
            for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
            {
                PlayerStats p = PlayerStats.ActivePlayers[i];
                if (p == null || p.isDead) continue;
                p.AddMaxHealthAndHeal(100f);
                p.HealMissingHealthOnly(p.maxHealth);
                p.damageMultiplier += 0.65f;
                p.attackSpeedMultiplier += 0.40f;
                p.bonusProjectileCount += 1;
                p.critChance = Mathf.Min(100f, p.critChance + 15f);
            }
            return;
        }

        for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
        {
            PlayerStats p = PlayerStats.ActivePlayers[i];
            if (p == null || p.isDead) continue;

            switch (symbol.rewardType)
            {
                case JackpotRewardType.TeamDamageBoost:
                    p.damageMultiplier += symbol.rewardValue;
                    p.knockbackForce = Mathf.Min(16f, p.knockbackForce + 2.5f);
                    break;
                case JackpotRewardType.TeamAttackSpeedBoost:
                    p.attackSpeedMultiplier += symbol.rewardValue;
                    p.moveSpeed = Mathf.Min(22f, p.moveSpeed + 1.5f);
                    break;
                case JackpotRewardType.TeamMaxHealthAndHeal:
                    p.AddMaxHealthAndHeal(symbol.rewardValue);
                    p.HealMissingHealthOnly(p.maxHealth);
                    break;
                case JackpotRewardType.TeamArmorAndLifeSteal:
                    p.armor += symbol.rewardValue;
                    p.lifeStealPercent += 8f;
                    p.UpdateMitigationDisplay();
                    break;
                case JackpotRewardType.TeamCritBoost:
                    p.critChance = Mathf.Min(100f, p.critChance + symbol.rewardValue);
                    p.critDamageMultiplier += 0.50f;
                    break;
                case JackpotRewardType.TeamMoveAndAirJump:
                    p.moveSpeed = Mathf.Min(22f, p.moveSpeed + symbol.rewardValue);
                    p.bonusAirJumps += 1;
                    p.ricochetUpgradeCount += 1;
                    break;
                case JackpotRewardType.TeamProjectileBarrage:
                    p.bonusProjectileCount += Mathf.Max(1, Mathf.RoundToInt(symbol.rewardValue));
                    p.projectileSizeMultiplier = Mathf.Min(3.5f, p.projectileSizeMultiplier + 0.30f);
                    p.fireCooldownReduction += 0.25f;
                    break;
                case JackpotRewardType.TeamPersonalGoldJackpot:
                    p.AddPersonalGold(Mathf.RoundToInt(symbol.rewardValue));
                    p.goldGainMultiplier += 0.35f;
                    break;
            }
        }
    }

    internal void ReceiveJackpot(bool start, int index, PlayerStats spinner, int sequence, float time)
    {
        if (index < 0 || index >= symbolPool.Count || sequence <= resolvedSpin || sequence < totalSpinsUsed) return;
        if (start)
        {
            if (sequence == totalSpinsUsed) return;
            totalSpinsUsed = sequence;
            if (remoteSpin != null) StopCoroutine(remoteSpin);
            remoteSpin = StartCoroutine(SpinJackpotRoutine(index, spinner, true));
            return;
        }

        totalSpinsUsed = resolvedSpin = sequence;
        if (remoteSpin != null) StopCoroutine(remoteSpin);
        remoteSpin = null;
        if (leverTransform) ApplyLeverPoseAtAngle(0f);
        isSpinning = false;
        foreach (var column in reelColumns)
        {
            if (column == null) continue;
            SetCenterSlotToWinningSymbol(column, index);
            column.currentScrollOffset = 0f;
            UpdateReelSlotPositions(column, 0f);
        }

        var symbol = symbolPool[index];
        if (!JackpotEffects.IsCurse(symbol.rewardType)) SpawnJackpotRaritySparks(symbol.rarity);
        AudioManager.PlayStorePurchase();
        if (spinner && spinner.isLocalPlayer)
        {
            AchievementService.RecordSlotSpin();
            if (symbol.rarity == JackpotRarity.Legendary) AchievementService.RecordLegendarySlotHit();
            else if (symbol.rarity == JackpotRarity.Epic) AchievementService.RecordLuckyResult();
        }
        if (!symbol.isTeamReward && (!spinner || !spinner.isLocalPlayer)) return;
        if ((int)symbol.rewardType >= JackpotEffects.First) JackpotEffects.Activate(symbol.rewardType, time);
        else ApplyJackpotReward(symbol, spinner, symbol.isTeamReward);
        rewardShown = true;
        ShowResult(symbol, spinner ? spinner.playerDisplayName : "");
    }

    private static void ShowResult(JackpotSymbolDefinition symbol, string player)
    {
        Sprite icon = symbol.iconSprite ? symbol.iconSprite : GetOrCreateProceduralIconForType(symbol.rewardType);
        UIManager.ShowJackpotRewardScreenBanner(RewardText(symbol), symbol.rarity, symbol.isTeamReward, player, icon, JackpotEffects.IsCurse(symbol.rewardType));
    }

    private static string RewardText(JackpotSymbolDefinition symbol)
    {
        if ((int)symbol.rewardType >= JackpotEffects.First)
        {
            var effect = JackpotEffects.All[(int)symbol.rewardType - JackpotEffects.First];
            string modifier = effect.Modifier;
            switch (effect.Type)
            {
                case JackpotRewardType.Adrenaline:
                    modifier += $" {Label("TAB_STAT_MOVE_SPEED")} / {Label("TAB_STAT_ATK_SPEED")}";
                    break;
                case JackpotRewardType.Precision:
                    modifier = $"+20% {Label("TAB_STAT_CRIT_CHANCE")} / +50% {Label("SLOT_CRIT")}";
                    break;
                case JackpotRewardType.Drought:
                    modifier += $" {Label("SLOT_HEAL")} / {Label("TAB_STAT_LIFESTEAL")}";
                    break;
            }
            return $"{LocalizationManager.Get(effect.Key)}  {modifier}  ·  {JackpotEffects.Duration}s";
        }
        if (LocalizationManager.CurrentLanguage == "TR") return symbol.symbolName;
        string Label(string key) => LocalizationManager.Get(key);
        switch (symbol.rewardType)
        {
            case JackpotRewardType.TeamDamageBoost:
                return $"+30% {Label("TAB_STAT_DMG_MULT")}  ·  {Label("SLOT_KNOCK")}";
            case JackpotRewardType.TeamAttackSpeedBoost:
                return $"+30% {Label("TAB_STAT_ATK_SPEED")}  ·  +1.5 {Label("TAB_STAT_MOVE_SPEED")}";
            case JackpotRewardType.TeamMaxHealthAndHeal:
                return $"{Label("SLOT_HEAL")}  ·  +75 {Label("TAB_STAT_MAXHP")}";
            case JackpotRewardType.TeamArmorAndLifeSteal:
                return $"+35 {Label("TAB_STAT_ARMOR_UNIT")}  ·  +8% {Label("TAB_STAT_LIFESTEAL")}";
            case JackpotRewardType.TeamCritBoost:
                return $"+20% {Label("TAB_STAT_CRIT_CHANCE")}  ·  +50% {Label("SLOT_CRIT")}";
            case JackpotRewardType.TeamMoveAndAirJump:
                return $"+2.2 {Label("TAB_STAT_MOVE_SPEED")}  ·  +1 {Label("SLOT_JUMP")}  ·  +2 {Label("TAB_STAT_BOUNCE_UNIT")}";
            case JackpotRewardType.TeamProjectileBarrage:
                return $"+2 {Label("TAB_STAT_PROJ_COUNT")}  ·  +30% {Label("SLOT_SIZE")}  ·  -0.25s {Label("SLOT_COOLDOWN")}";
            case JackpotRewardType.TeamPersonalGoldJackpot:
                return $"+200  ·  +35% {Label("SLOT_GOLD_GAIN")}";
            case JackpotRewardType.ApocalypseScreenWipe:
                return $"{Label("SLOT_WIPE")}  ·  +40% {Label("SLOT_ELITE")}";
            case JackpotRewardType.GodModeAscensionAndRevive:
                return $"{Label("SLOT_REVIVE")}  ·  +65% {Label("TAB_STAT_DMG_MULT")}  ·  +40% {Label("TAB_STAT_MOVE_SPEED")}\n+1 {Label("TAB_STAT_PROJ_COUNT")}  ·  +100 {Label("TAB_STAT_MAXHP")}";
            default:
                return symbol.symbolName;
        }
    }

    private void ApplyJackpotReward(JackpotSymbolDefinition symbol, PlayerStats spinner, bool isTeamReward)
    {
        if (symbol == null) return;
        if ((int)symbol.rewardType >= JackpotEffects.First)
        {
            JackpotEffects.Activate(symbol.rewardType, JackpotEffects.Clock);
            return;
        }

        if (symbol.rewardType == JackpotRewardType.ApocalypseScreenWipe)
        {
            List<Enemy> snapshot = new List<Enemy>(Enemy.ActiveEnemies);
            for (int i = 0; i < snapshot.Count; i++)
            {
                Enemy e = snapshot[i];
                if (e == null) continue;
                if (e.isBoss)
                    e.TakeDamage(e.maxHealth * 0.40f, spinner, true);
                else if (e.isElite)
                    e.TakeDamage(e.maxHealth * 0.75f, spinner, true);
                else
                    e.TakeDamage(e.currentHealth + 99999f, spinner, true);
            }

            for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
            {
                PlayerStats p = PlayerStats.ActivePlayers[i];
                if (p == null || p.isDead) continue;
                if (!isTeamReward && p != spinner) continue;

                p.eliteDamageMultiplier += symbol.rewardValue;
                p.damageMultiplier += 0.25f;
            }
            return;
        }

        if (symbol.rewardType == JackpotRewardType.GodModeAscensionAndRevive)
        {
            PlayerStats.ReviveAllFallenPlayersFromJackpot(1.0f);
            for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
            {
                PlayerStats p = PlayerStats.ActivePlayers[i];
                if (p == null || p.isDead) continue;
                if (!isTeamReward && p != spinner) continue;

                p.AddMaxHealthAndHeal(100f);
                p.HealMissingHealthOnly(p.maxHealth);
                p.damageMultiplier += 0.65f;
                p.attackSpeedMultiplier += 0.40f;
                p.bonusProjectileCount += 1;
                p.critChance = Mathf.Min(100f, p.critChance + 15f);
            }
            return;
        }

        for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
        {
            PlayerStats p = PlayerStats.ActivePlayers[i];
            if (p == null || p.isDead) continue;

            // Kişisel ödülse sadece kolu çeken oyuncuya uygula!
            if (!isTeamReward && p != spinner) continue;

            switch (symbol.rewardType)
            {
                case JackpotRewardType.TeamDamageBoost:
                    p.damageMultiplier += symbol.rewardValue;
                    p.knockbackForce = Mathf.Min(16f, p.knockbackForce + 2.5f);
                    break;
                case JackpotRewardType.TeamAttackSpeedBoost:
                    p.attackSpeedMultiplier += symbol.rewardValue;
                    p.moveSpeed = Mathf.Min(22f, p.moveSpeed + 1.5f);
                    break;
                case JackpotRewardType.TeamMaxHealthAndHeal:
                    p.AddMaxHealthAndHeal(symbol.rewardValue);
                    p.HealMissingHealthOnly(p.maxHealth);
                    break;
                case JackpotRewardType.TeamArmorAndLifeSteal:
                    p.armor += symbol.rewardValue;
                    p.lifeStealPercent += 8f;
                    p.UpdateMitigationDisplay();
                    break;
                case JackpotRewardType.TeamCritBoost:
                    p.critChance = Mathf.Min(100f, p.critChance + symbol.rewardValue);
                    p.critDamageMultiplier += 0.50f;
                    break;
                case JackpotRewardType.TeamMoveAndAirJump:
                    p.moveSpeed = Mathf.Min(22f, p.moveSpeed + symbol.rewardValue);
                    p.bonusAirJumps += 1;
                    p.ricochetUpgradeCount += 1;
                    break;
                case JackpotRewardType.TeamProjectileBarrage:
                    p.bonusProjectileCount += Mathf.Max(1, Mathf.RoundToInt(symbol.rewardValue));
                    p.projectileSizeMultiplier = Mathf.Min(3.5f, p.projectileSizeMultiplier + 0.30f);
                    p.fireCooldownReduction += 0.25f;
                    break;
                case JackpotRewardType.TeamPersonalGoldJackpot:
                    p.AddPersonalGold(Mathf.RoundToInt(symbol.rewardValue));
                    p.goldGainMultiplier += 0.35f;
                    break;
            }
        }
    }

    private void SpawnJackpotRaritySparks(JackpotRarity rarity)
    {
        GameObject sparksObj = new GameObject($"VFX_JackpotSparks_{rarity}");

        // Makinenin hemen arkasında ve gövdenin üst kısmında konumlandır
        Vector3 backPos = transform.position + (Vector3.up * 1.85f) - (transform.forward * 0.55f);
        if (cachedBodyRenderer != null)
        {
            Bounds b = cachedBodyRenderer.bounds;
            backPos = new Vector3(b.center.x, b.min.y + (b.size.y * 0.72f), b.center.z) - (transform.forward * (b.extents.z + 0.15f));
        }

        sparksObj.transform.position = backPos;
        sparksObj.transform.rotation = Quaternion.LookRotation((Vector3.up * 1.35f) - (transform.forward * 0.45f));

        Color primarySpark;
        Color secondarySpark;
        float minLife, maxLife;
        float minSpeed, maxSpeed;
        float minSize, maxSize;
        float coneAngle;
        float stretchLength;
        ParticleSystem.Burst[] bursts;

        switch (rarity)
        {
            case JackpotRarity.Rare: // Ender (Mavi): Orta yoğunlukta 2 dalga
                primarySpark = new Color(0.18f, 0.68f, 1.00f, 1f);
                secondarySpark = new Color(0.65f, 0.92f, 1.00f, 1f);
                minLife = 0.50f; maxLife = 0.95f;
                minSpeed = 7.5f; maxSpeed = 14.0f;
                minSize = 0.11f; maxSize = 0.24f;
                coneAngle = 30f;
                stretchLength = 2.4f;
                bursts = new ParticleSystem.Burst[]
                {
                    new ParticleSystem.Burst(0.00f, 60),
                    new ParticleSystem.Burst(0.16f, 35)
                };
                break;

            case JackpotRarity.Epic: // Nadir (Mor): Yüksek yoğunlukta 3 dalga
                primarySpark = new Color(0.75f, 0.22f, 1.00f, 1f);
                secondarySpark = new Color(0.95f, 0.65f, 1.00f, 1f);
                minLife = 0.65f; maxLife = 1.20f;
                minSpeed = 9.5f; maxSpeed = 18.0f;
                minSize = 0.14f; maxSize = 0.30f;
                coneAngle = 38f;
                stretchLength = 2.8f;
                bursts = new ParticleSystem.Burst[]
                {
                    new ParticleSystem.Burst(0.00f, 110),
                    new ParticleSystem.Burst(0.15f, 75),
                    new ParticleSystem.Burst(0.30f, 55)
                };
                CameraController.TriggerShake(0.12f, 0.14f);
                break;

            case JackpotRarity.Legendary: // Efsanevi (Altın Sarısı): Devasa 4 dalgalı altın patlaması!
                primarySpark = new Color(1.00f, 0.84f, 0.10f, 1f);
                secondarySpark = new Color(1.00f, 0.98f, 0.70f, 1f);
                minLife = 0.85f; maxLife = 1.60f;
                minSpeed = 12.0f; maxSpeed = 24.0f;
                minSize = 0.18f; maxSize = 0.38f;
                coneAngle = 48f;
                stretchLength = 3.4f;
                bursts = new ParticleSystem.Burst[]
                {
                    new ParticleSystem.Burst(0.00f, 240),
                    new ParticleSystem.Burst(0.14f, 180),
                    new ParticleSystem.Burst(0.28f, 150),
                    new ParticleSystem.Burst(0.44f, 110)
                };
                CameraController.TriggerShake(0.24f, 0.28f);
                break;

            default: // Sıradan (Common - Gri): Sakin ve mütevazı tek dalga
                primarySpark = new Color(0.76f, 0.78f, 0.82f, 1f);
                secondarySpark = new Color(0.94f, 0.95f, 0.97f, 1f);
                minLife = 0.35f; maxLife = 0.68f;
                minSpeed = 5.0f; maxSpeed = 9.5f;
                minSize = 0.08f; maxSize = 0.16f;
                coneAngle = 22f;
                stretchLength = 1.9f;
                bursts = new ParticleSystem.Burst[]
                {
                    new ParticleSystem.Burst(0.00f, 28)
                };
                break;
        }

        ParticleSystem ps = sparksObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.maxParticles = 1200;
        main.startLifetime = new ParticleSystem.MinMaxCurve(minLife, maxLife);
        main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.gravityModifier = 1.75f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new ParticleSystem.MinMaxGradient(primarySpark, secondarySpark);

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(bursts);

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = coneAngle;
        shape.radius = rarity == JackpotRarity.Legendary ? 0.42f : 0.28f;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var renderer = sparksObj.GetComponent<ParticleSystemRenderer>();
        if (sharedDustMaterial == null)
        {
            Shader sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            sharedDustMaterial = new Material(sh);
        }
        renderer.sharedMaterial = sharedDustMaterial;

        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = 0.06f;
        renderer.lengthScale = stretchLength;
        renderer.shadowCastingMode = ShadowCastingMode.Off;

        ps.Play();
        Destroy(sparksObj, 2.5f);
    }

    private void RefreshReelsInitialStaticIcons()
    {
        if (symbolPool == null || symbolPool.Count == 0) EnsureDefaultSymbolPoolIfEmpty();

        for (int r = 0; r < 3; r++)
        {
            if (reelColumns[r] == null) continue;
            for (int i = 0; i < ITEMS_PER_REEL_STRIP; i++)
            {
                int symIdx = (r + i) % Mathf.Max(1, symbolPool.Count);
                AssignSymbolToSlotVisual(reelColumns[r], i, symIdx);
            }
            UpdateReelSlotPositions(reelColumns[r], 0f);
        }
    }

    private void ShiftAndRandomizeReelStrip(ReelColumnUI col, int forcedCenterSymbolIdx)
    {
        for (int i = 0; i < ITEMS_PER_REEL_STRIP - 1; i++)
        {
            col.slotImages[i].sprite = col.slotImages[i + 1].sprite;
            col.slotImages[i].color = col.slotImages[i + 1].color;
            col.slotFrames[i].color = col.slotFrames[i + 1].color;
            col.slotBadges[i].text = col.slotBadges[i + 1].text;
            col.slotBadges[i].color = col.slotBadges[i + 1].color;
        }

        int randSym = forcedCenterSymbolIdx >= 0
            ? forcedCenterSymbolIdx
            : Random.Range(0, Mathf.Max(1, symbolPool.Count));

        AssignSymbolToSlotVisual(col, ITEMS_PER_REEL_STRIP - 1, randSym);
    }

    private void SetCenterSlotToWinningSymbol(ReelColumnUI col, int winningSymbolIdx)
    {
        int centerSlot = ITEMS_PER_REEL_STRIP / 2;
        for (int i = 0; i < ITEMS_PER_REEL_STRIP; i++)
        {
            if (i == centerSlot)
            {
                AssignSymbolToSlotVisual(col, i, winningSymbolIdx);
            }
            else
            {
                int otherIdx = (winningSymbolIdx + i + 1) % Mathf.Max(1, symbolPool.Count);
                AssignSymbolToSlotVisual(col, i, otherIdx);
            }
        }
    }

    private void AssignSymbolToSlotVisual(ReelColumnUI col, int slotIdx, int symbolIdx)
    {
        if (symbolPool == null || symbolPool.Count == 0) return;
        JackpotSymbolDefinition sym = symbolPool[Mathf.Clamp(symbolIdx, 0, symbolPool.Count - 1)];

        bool curse = JackpotEffects.IsCurse(sym.rewardType);
        col.slotFrames[slotIdx].color = curse ? new Color(0.54f, 0.06f, 0.14f) : GetRarityFrameColor(sym.rarity);
        var badge = col.slotBadges[slotIdx];
        badge.text = (int)sym.rewardType >= JackpotEffects.First
            ? LocalizationManager.Get(JackpotEffects.All[(int)sym.rewardType - JackpotEffects.First].Key)
            : sym.shortBadgeText;
        bool darkBg = curse || sym.rarity == JackpotRarity.Rare || sym.rarity == JackpotRarity.Epic;
        col.slotBadges[slotIdx].color = darkBg ? Color.white : new Color(0.12f, 0.10f, 0.08f, 1f);

        if (sym.iconSprite != null)
        {
            col.slotImages[slotIdx].sprite = sym.iconSprite;
            col.slotImages[slotIdx].color = curse ? new Color(1f, 0.78f, 0.72f)
                : darkBg || sym.rewardType == JackpotRewardType.GoldRain ? Color.white : new Color(0.13f, 0.12f, 0.16f);
        }
        else
        {
            col.slotImages[slotIdx].sprite = GetOrCreateProceduralIconForType(sym.rewardType);
            col.slotImages[slotIdx].color = sym.symbolTint;
        }
    }

    private void UpdateReelSlotPositions(ReelColumnUI col, float scrollOffset)
    {
        int centerIndex = ITEMS_PER_REEL_STRIP / 2;
        for (int i = 0; i < ITEMS_PER_REEL_STRIP; i++)
        {
            RectTransform rt = col.slotFrames[i].GetComponent<RectTransform>();
            float yPos = ((i - centerIndex) * col.slotHeight) - scrollOffset;
            rt.anchoredPosition = new Vector2(0f, yPos);
        }
    }

    private void BuildTopHologramBanner()
    {
        Transform oldHolo = transform.Find("Jackpot_HologramBanner");
        if (oldHolo != null)
        {
            if (Application.isPlaying) Destroy(oldHolo.gameObject);
            else DestroyImmediate(oldHolo.gameObject);
        }

        GameObject holoObj = new GameObject("Jackpot_HologramBanner");
        holoObj.transform.SetParent(transform, false);

        hologramText = holoObj.AddComponent<TextMeshPro>();
        hologramRoot = holoObj.transform;
        hologramRoot.localPosition = new Vector3(0f, hologramHeightOffset, 0f);

        hologramText.fontSize = 2.4f;
        hologramText.alignment = TextAlignmentOptions.Center;
        hologramText.textWrappingMode = TextWrappingModes.NoWrap;
        hologramText.isOverlay = true;
        hologramText.sortingOrder = 65;

        LocalizationManager.EnsureFontSupportForText(hologramText);
        holoObj.SetActive(false);
    }

    private void UpdateHologramBanner(bool show)
    {
        if (hologramRoot == null) return;
        if (hologramRoot.gameObject.activeSelf != show)
            hologramRoot.gameObject.SetActive(show);

        if (!show) return;

        hologramRoot.position = transform.position + Vector3.up * hologramHeightOffset;
        if (Camera.main != null)
        {
            Vector3 dir = hologramRoot.position - Camera.main.transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
                hologramRoot.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        if (isParachuteDescending)
        {
            hologramText.text = "<size=85%><b><color=#7CE8FF>★ JACKPOT PARAŞÜTLE İNİYOR... ★</color></b></size>";
            return;
        }

        if (!string.IsNullOrEmpty(currentResultBanner))
        {
            hologramText.text = currentResultBanner;
        }
        else
        {
            PlayerStats lp = FindLocalPlayer();
            GetLuckModifiedRarityChances(lp, out float cPct, out float rPct, out float ePct, out float lPct);
            int cost = GetCurrentSpinCost();
            int shared = GameManager.Instance != null ? GameManager.Instance.sharedGold : 0;
            string col = shared >= cost ? "#FFE047" : "#FF6B6B";
            float myLuck = TeamLuck(lp);
            float curse = CurseChance(myLuck);
            string luckLine = $"<size=56%><color=#F2E8D1>{cPct:0.##}%</color> | <color=#55B8FF>{rPct:0.##}%</color> | <color=#D46BFF>{ePct:0.##}%</color> | <color=#FFD700>{lPct:0.##}%</color> | <color=#FF737D>{LocalizationManager.Get("SLOT_CURSE")} {curse:0.##}%</color></size>";
            hologramText.text = $"<size=72%><color=#7CE8FF>JACKPOT</color></size>  <color=#6BFF8E>{LocalizationManager.Get("SLOT_LUCK")} +{myLuck:0.#}</color>\n{luckLine}\n<b><color={col}>[E] {LocalizationManager.Get("SLOT_PULL")} — {cost} {LocalizationManager.Get("SLOT_GOLD")}</color></b>";
        }
    }

    private PlayerStats FindLocalPlayer()
    {
        for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
        {
            PlayerStats p = PlayerStats.ActivePlayers[i];
            if (p != null && p.isLocalPlayer) return p;
        }
        return PlayerStats.ActivePlayers.Count > 0 ? PlayerStats.ActivePlayers[0] : null;
    }

    private Color GetRarityFrameColor(JackpotRarity rarity)
    {
        return rarity switch
        {
            JackpotRarity.Legendary => new Color(1.00f, 0.80f, 0.14f, 0.98f), // Efsanevi: Sarı
            JackpotRarity.Epic => new Color(0.64f, 0.22f, 0.90f, 0.96f), // Nadir: Mor
            JackpotRarity.Rare => new Color(0.16f, 0.54f, 0.95f, 0.96f), // Ender: Mavi
            _ => new Color(0.95f, 0.91f, 0.82f, 0.98f)  // Sıradan: Eskitilmiş Parşömen / Beyaz
        };
    }

    private string GetRarityColorHex(JackpotRarity rarity)
    {
        return rarity switch
        {
            JackpotRarity.Legendary => "#FFD700",
            JackpotRarity.Epic => "#C864FF",
            JackpotRarity.Rare => "#4DA6FF",
            _ => "#F5ECD7"
        };
    }

    internal static Sprite GetOrCreateProceduralIconForType(JackpotRewardType type)
    {
        if (proceduralSymbolSprites.TryGetValue(type, out Sprite cached) && cached != null)
            return cached;

        int res = 64;
        Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        Color clear = new Color(1f, 1f, 1f, 0f);

        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float nx = (x - 31.5f) / 28f;
                float ny = (y - 31.5f) / 28f;
                float dist = Mathf.Sqrt(nx * nx + ny * ny);
                bool fill = false;

                switch (type)
                {
                    case JackpotRewardType.TeamDamageBoost:
                        fill = (Mathf.Abs(nx - ny) < 0.18f && dist < 0.85f) || (Mathf.Abs(nx + ny) < 0.18f && dist < 0.85f);
                        break;
                    case JackpotRewardType.TeamAttackSpeedBoost:
                        fill = Mathf.Abs(nx - (ny * 0.45f) - (ny > 0 ? 0.15f : -0.15f)) < 0.22f && Mathf.Abs(ny) < 0.85f;
                        break;
                    case JackpotRewardType.TeamMaxHealthAndHeal:
                        fill = (Mathf.Abs(nx) < 0.24f && Mathf.Abs(ny) < 0.78f) || (Mathf.Abs(ny) < 0.24f && Mathf.Abs(nx) < 0.78f);
                        break;
                    case JackpotRewardType.TeamArmorAndLifeSteal:
                        fill = Mathf.Abs(nx) < (0.75f - (ny < 0 ? -ny * 0.65f : 0f)) && ny < 0.70f && ny > -0.85f;
                        break;
                    case JackpotRewardType.TeamCritBoost:
                        fill = (dist > 0.46f && dist < 0.68f) || (Mathf.Abs(nx) < 0.10f && dist < 0.88f) || (Mathf.Abs(ny) < 0.10f && dist < 0.88f);
                        break;
                    case JackpotRewardType.TeamMoveAndAirJump:
                        fill = (Mathf.Abs(ny - (0.35f - Mathf.Abs(nx) * 0.85f)) < 0.18f || Mathf.Abs(ny - (-0.15f - Mathf.Abs(nx) * 0.85f)) < 0.18f) && Mathf.Abs(nx) < 0.72f;
                        break;
                    case JackpotRewardType.TeamPersonalGoldJackpot:
                        fill = (Mathf.Abs(nx) + Mathf.Abs(ny)) < 0.82f;
                        break;
                    case JackpotRewardType.ApocalypseScreenWipe:
                        float angle = Mathf.Atan2(ny, nx);
                        float spikes = 0.55f + 0.30f * Mathf.Cos(angle * 8f);
                        fill = dist < spikes;
                        break;
                    case JackpotRewardType.GodModeAscensionAndRevive:
                        fill = (ny > -0.55f && ny < 0.45f && Mathf.Abs(nx) < 0.75f) &&
                               (ny < -0.15f || (ny - (-0.15f)) < (0.60f - Mathf.Abs(Mathf.Abs(nx) - 0.35f) * 1.4f));
                        break;
                    default:
                        fill = Vector2.Distance(new Vector2(nx, ny), new Vector2(0f, 0.38f)) < 0.30f ||
                               Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.36f, -0.28f)) < 0.30f ||
                               Vector2.Distance(new Vector2(nx, ny), new Vector2(0.36f, -0.28f)) < 0.30f;
                        break;
                }

                tex.SetPixel(x, y, fill ? Color.white : clear);
            }
        }

        tex.Apply();
        Sprite spr = Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f));
        proceduralSymbolSprites[type] = spr;
        return spr;
    }

    private static Sprite GetOrCreateDefaultFrameSprite()
    {
        if (defaultFrameSprite != null) return defaultFrameSprite;
        int res = 64;
        Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                bool border = x < 3 || x >= res - 3 || y < 3 || y >= res - 3;
                tex.SetPixel(x, y, border ? new Color(0.45f, 0.38f, 0.28f, 0.65f) : new Color(1f, 1f, 1f, 1f));
            }
        }
        tex.Apply();
        defaultFrameSprite = Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f));
        return defaultFrameSprite;
    }

    private static Sprite GetOrCreateCylinderShadowSprite()
    {
        if (cylinderShadowSprite != null) return cylinderShadowSprite;
        int w = 16, h = 64;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < h; y++)
        {
            float ny = (y / (float)(h - 1)) * 2f - 1f;
            float shadowAlpha = Mathf.Pow(Mathf.Abs(ny), 2.0f) * 0.75f;
            Color c = new Color(0.08f, 0.06f, 0.04f, shadowAlpha);
            for (int x = 0; x < w; x++) tex.SetPixel(x, y, c);
        }
        tex.Apply();
        cylinderShadowSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        return cylinderShadowSprite;
    }

    private void SpawnJackpotSparks(JackpotRarity rarity)
    {
        GameObject sparksObj = new GameObject("VFX_JackpotSparks");
        // Makinenin arkası ve biraz üstünden yukarı/geriye doğru
        sparksObj.transform.position = transform.position + Vector3.up * 2.2f - transform.forward * 0.6f;
        sparksObj.transform.rotation = Quaternion.LookRotation(Vector3.up - (transform.forward * 0.5f));

        ParticleSystem ps = sparksObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(8f, 15f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
        main.gravityModifier = 1.6f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        // Nadirliğe Göre Kıvılcım Rengi
        Color sparkColor = Color.white;
        switch (rarity)
        {
            case JackpotRarity.Common: sparkColor = new Color(0.85f, 0.85f, 0.85f, 1f); break; // Gri-Beyaz Dumanımsı
            case JackpotRarity.Rare: sparkColor = new Color(0.2f, 0.6f, 1f, 1f); break;        // Mavi
            case JackpotRarity.Epic: sparkColor = new Color(0.7f, 0.2f, 1f, 1f); break;        // Mor
            case JackpotRarity.Legendary: sparkColor = new Color(1f, 0.85f, 0.1f, 1f); break;  // Sarı
        }
        main.startColor = new ParticleSystem.MinMaxGradient(sparkColor, Color.white);

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 40) }); // 40 adet fışkıran kıvılcım

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 25f; // Dar açılı fışkırma
        shape.radius = 0.3f;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var renderer = sparksObj.GetComponent<ParticleSystemRenderer>();
        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        renderer.sharedMaterial = new Material(sh);

        // Kıvılcımların hıza göre uzaması (Stretch)
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.cameraVelocityScale = 0f;
        renderer.velocityScale = 0.06f;
        renderer.lengthScale = 2.2f;

        ps.Play();
        Destroy(sparksObj, 2f);
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(JackpotMachine))]
public class JackpotMachineEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        JackpotMachine jm = (JackpotMachine)target;

        EditorGUILayout.Space(12);
        GUI.backgroundColor = new Color(0.2f, 0.85f, 0.35f);
        if (GUILayout.Button("1. MAKARALARI PENCEREYE OTOMATİK OTURT / YENİLE", GUILayout.Height(36)))
        {
            jm.SetupCollidersAndAutoLocateWindow();
            EditorUtility.SetDirty(jm);
        }

        GUI.backgroundColor = new Color(0.35f, 0.75f, 1f);
        if (GUILayout.Button("2. YAZILAR TERS İSE 180 DERECE ÇEVİR (FLIP)", GUILayout.Height(32)))
        {
            jm.FlipReelCanvas180();
            EditorUtility.SetDirty(jm);
        }

        GUI.backgroundColor = new Color(1f, 0.78f, 0.22f);
        if (GUILayout.Button("3. PARAŞÜTÜ JACKPOT'A OTOMATİK BAĞLA VE HİZALA", GUILayout.Height(36)))
        {
            jm.SetupAndAlignParachuteForDrop();
            EditorUtility.SetDirty(jm);
        }
        GUI.backgroundColor = Color.white;
    }
}
#endif