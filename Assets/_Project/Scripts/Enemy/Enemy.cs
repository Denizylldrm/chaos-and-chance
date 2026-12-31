using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Enemy : MonoBehaviour
{
    public static readonly List<Enemy> ActiveEnemies = new List<Enemy>();
    public static readonly List<Enemy> ActiveBosses = new List<Enemy>();

    private static readonly Dictionary<PlayerStats, int> playerKillsWithoutPersonalGold = new Dictionary<PlayerStats, int>();

    // =========================================================================================
    // UNREAL TARZI SÜRÜ OPTİMİZASYONU: SPATIAL HASH GRID & SIFIR-GC VFX HAVUZU
    // =========================================================================================
    private const float SPATIAL_CELL_SIZE = 2.2f;
    private static readonly Dictionary<long, List<Enemy>> spatialGrid = new Dictionary<long, List<Enemy>>(256);
    private static readonly Stack<List<Enemy>> listPool = new Stack<List<Enemy>>(256);
    private static int lastSpatialGridFrame = -1;
    private static int globalEnemyCounter = 0;

    private static ParticleSystem sharedBloodNormalPS;
    private static ParticleSystem sharedBloodCritPS;
    private static ParticleSystem sharedDeathSmokePS;
    private static ParticleSystem sharedShieldBlockSparkPS;

    [Header("Elit, Boss, Kalkanlı Tank ve Hazine Goblini Ayarları")]
    public bool isElite = false;
    public bool isBoss = false;
    [SerializeField] private BossAttack.Kind bossAbility;
    [SerializeField] private AnimationClip bossAttackClip;
    [SerializeField, Min(0)] private int bossContactFrame;
    [SerializeField] private GameObject bossOrbPrefab;
    internal BossAttack SpecialAttack { get; private set; }
    public bool isShieldedTank = false;
    public bool isTreasureGoblin = false;
    [HideInInspector] public int bossWaveNumber = 1;

    [Tooltip("İstersen buraya Boss'un 2D resmini (Sprite) sürükle. Boş bırakırsan aşağıdaki 3D kamera ayarlarıyla yüzünü otomatik çeker!")]
    public Sprite customBossPortrait;
    [Range(0.1f, 1.2f)] public float bossPortraitHeightRatio = 0.82f;
    [Range(0.2f, 2.5f)] public float bossPortraitDistanceMult = 0.65f;
    [Range(-35f, 35f)] public float bossPortraitPitch = 6f;
    [Range(-180f, 180f)] public float bossPortraitYawOffset = 0f;

    [Header("Kalkanlı Tank & Hazine Goblini Parametreleri")]
    [Tooltip("Kalkanlı Tank önden gelen mermi/kılıç hasarının yüzde kaçını bloklar? (0.65 = %65 Azaltır)")]
    public float frontShieldBlockMitigation = 0.65f;
    [Tooltip("Hazine Goblini kaç saniye içinde öldürülmezse toprağa gömülüp kaçar?")]
    public float goblinEscapeTime = 15f;
    private float goblinRemainingTimer = 15f;
    private bool isGoblinBurrowing = false;

    [Header("Sürü Görsel & Fiziksel Varyasyon Ayarları")]
    public bool enableSwarmVariation = true;
    public Vector2 scaleVariationRange = new Vector2(0.88f, 1.15f);
    public Vector2 animSpeedVariationRange = new Vector2(0.86f, 1.16f);

    [Header("Enemy Options")]
    [SerializeField] private float moveSpeed = 4f;
    public float maxHealth = 50f;
    public float currentHealth;

    [Header("Zırh Ayarları")]
    public float armor = 0f;
    [SerializeField] private float armorConstantK = 100f;
    [SerializeField] private float damageMitigationPercent;

    [Header("Saldırı Ayarları")]
    public float attackDamage = 15f;
    [SerializeField] private float attackRange = 1.6f;
    [SerializeField] private float attackCooldown = 1f;
    private float nextAttackTime = 0f;

    [Header("Sürü Merdiveni (Üst Üste Çıkma) & Duvar Tırmanışı Ayarları")]
    public float stackDetectionRadius = 1.35f;
    public float baseClimbSpeed = 6.2f;
    public float ledgeVaultBoost = 1.65f;

    [Header("Loot ve MegaBonk Tarzı Çift Altın Ayarları")]
    [Tooltip("Kişisel Mağaza Altını Prefabı (Gold_Personal)")]
    public GameObject personalGoldPrefab;
    [Tooltip("Ortak Kasa Jackpot Altını Prefabı (Gold_Shared)")]
    public GameObject sharedGoldPrefab;
    [HideInInspector][SerializeField] private GameObject gold;

    public GameObject damagePopUpPrefab;
    [Range(0.10f, 1f)] public float sharedJackpotDropChance = 0.85f;
    public int baseSharedJackpotGoldDrop = 12;
    [Range(0.10f, 1f)] public float personalGoldDropChance = 0.55f;
    public int basePersonalGoldDrop = 8;

    [Header("Target Player Tags")]
    [SerializeField] private string[] playerTags = { "Player1", "Player2", "Player3", "Player4" };

    public static string ForcedTargetTag = "";

    private Transform currentTarget;
    private PlayerStats currentTargetStats;
    private PlayerStats lastAttacker;
    private float nextTargetSearchTime = 0f;
    private Rigidbody rb;
    private Collider[] myColliders;
    private Animator cachedAnimator;
    [SerializeField] private Transform projectileAimAnchor;
    private Transform bossHips;
    private Transform bossChest;
    private CapsuleCollider bossCapsule;
    private bool isDead = false;
    internal FlyingEnemy Flight { get; private set; }
    internal float MoveSpeed { get => moveSpeed; set => moveSpeed = value; }
    internal bool IsDead => isDead;
    private bool hasInitialized = false;
    private int spawnedDifficultyLevel = 0;
    private int myTickSlot = 0;

    private float accumulatedPopupDamage = 0f;
    private bool accumulatedCritFlag = false;
    private float nextPopupTime = 0f;

    // Magma Yanma (Burn DoT) Değişkenleri
    private float burnRemainingTime = 0f;
    private float burnTickTimer = 0f;
    private float burnDamagePerTick = 0f;
    private PlayerStats burnAttacker;

    private Vector3 wanderDirection = Vector3.forward;
    private float nextWanderChangeTime = 0f;

    // Tırmanma ve Kenar Aşma Değişkenleri
    private float currentVerticalClimbVel = 0f;
    private float stuckAgainstWallTimer = 0f;
    private Vector3 lastCheckedPos;
    private float nextWallCheckTime = 0f;
    private bool isBlockedByWallInFront = false;
    private bool wasClimbingWallLastTick = false;
    private float ledgeVaultTimer = 0f;
    private Vector3 ledgeVaultDirection = Vector3.zero;

    [Header("Vuruş Hissiyatı (Hit Flash & Knockback)")]
    [SerializeField] private float hitFlashDuration = 0.08f;
    private Renderer[] cachedRenderers;
    private AnimatorCullingMode defaultCulling;
    private bool bodyVisible = true;
    private static readonly Plane[] viewPlanes = new Plane[6];
    private static int viewFrame = -1;
    private static Camera viewCamera;
    private static Vector3 viewPosition;

    private static void RefreshView()
    {
        if (viewFrame == Time.frameCount) return;
        viewFrame = Time.frameCount;
        viewCamera = Camera.main;
        if (!viewCamera) return;
        viewPosition = viewCamera.transform.position;
        GeometryUtility.CalculateFrustumPlanes(viewCamera, viewPlanes);
    }

    internal static bool NearCamera(Vector3 point)
    {
        RefreshView();
        return !viewCamera || (point - viewPosition).sqrMagnitude <= 60f * 60f;
    }

    internal static bool InView(Vector3 point, float padding)
    {
        RefreshView();
        if (!viewCamera) return true;
        for (int i = 0; i < viewPlanes.Length; i++)
            if (viewPlanes[i].GetDistanceToPoint(point) < -padding) return false;
        return true;
    }

    internal bool BodyInView()
    {
        Vector3 point = transform.position;
        RefreshView();
        if (!viewCamera) return true;
        float distance = (point - viewPosition).sqrMagnitude;
        if (Flight && distance > 60f * 60f) return false;
        // Keep nearby shadows and animation across quick camera turns.
        return distance < 15f * 15f || InView(point, isBoss ? 7f : 4f);
    }

    private void LateUpdate()
    {
        if (!Flight) SetBodyVisible(BodyInView());
    }

    private void SetBodyVisible(bool show)
    {
        if (show == bodyVisible) return;
        bodyVisible = show;
        foreach (var part in cachedRenderers)
            if (part) part.forceRenderingOff = !show;
        if (cachedAnimator && SpecialAttack == null)
            cachedAnimator.cullingMode = show ? defaultCulling : AnimatorCullingMode.CullCompletely;
    }
    private Color[] originalBaseColors;
    private Color assignedVariantEmission = Color.black;
    private MaterialPropertyBlock hitFlashPropBlock;
    private Coroutine hitFlashCoroutine;
    private Vector3 currentKnockbackVelocity = Vector3.zero;

    private static Material sharedVfxMaterial;
    private static Material sharedEyeGlowMaterial;
    private static Material sharedTankShieldMaterial;

    // Klon ordusu hissini yok eden 5 farklı kemik tonu paleti
    private static readonly Color[] BoneColorPalette = new Color[]
    {
        new Color(0.92f, 0.90f, 0.84f, 1f), // 1. Klasik Fildişi Kemik
        new Color(0.76f, 0.64f, 0.52f, 1f), // 2. Paslı / Topraklı Antik Kemik
        new Color(0.68f, 0.82f, 0.95f, 1f), // 3. Soğuk Buzul Mavisi İskelet
        new Color(0.55f, 0.56f, 0.60f, 1f), // 4. Koyu Kül / Kömür İskelet
        new Color(0.88f, 0.66f, 0.64f, 1f)  // 5. Kızıl / Kanlı Kemik
    };

    private void Awake()
    {
        myTickSlot = (globalEnemyCounter++) & 3;

        rb = GetComponent<Rigidbody>();
        Flight = GetComponent<FlyingEnemy>();
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        rb.interpolation = RigidbodyInterpolation.None;
        currentHealth = maxHealth;
        hasInitialized = true;
        lastCheckedPos = transform.position;

        myColliders = GetComponentsInChildren<Collider>(true);
        cachedAnimator = GetComponentInChildren<Animator>();
        if (cachedAnimator) defaultCulling = cachedAnimator.cullingMode;
        cachedRenderers = GetComponentsInChildren<Renderer>(true);
        originalBaseColors = new Color[cachedRenderers.Length];

        for (int i = 0; i < cachedRenderers.Length; i++)
        {
            if (cachedRenderers[i] != null && cachedRenderers[i].sharedMaterial != null)
            {
                Material mat = cachedRenderers[i].sharedMaterial;
                mat.enableInstancing = true;
                if (mat.HasProperty("_BaseColor")) originalBaseColors[i] = mat.GetColor("_BaseColor");
                else if (mat.HasProperty("_Color")) originalBaseColors[i] = mat.GetColor("_Color");
                else originalBaseColors[i] = Color.white;
            }
            else
            {
                originalBaseColors[i] = Color.white;
            }
        }

        if (sharedJackpotDropChance < 0.75f) sharedJackpotDropChance = 0.85f;
        if (baseSharedJackpotGoldDrop < 10) baseSharedJackpotGoldDrop = 12;
        if (personalGoldDropChance < 0.45f || personalGoldDropChance > 0.65f) personalGoldDropChance = 0.55f;
        if (basePersonalGoldDrop > 10 || basePersonalGoldDrop < 6) basePersonalGoldDrop = 8;

        if (!isElite)
        {
            string lowerName = gameObject.name.ToLowerInvariant();
            if (lowerName.Contains("big") || lowerName.Contains("buyuk") || lowerName.Contains("büyük") ||
                lowerName.Contains("elite") || lowerName.Contains("elit") || lowerName.Contains("boss") ||
                transform.root.localScale.x > 1.35f)
            {
                isElite = true;
            }
        }

        if (isBoss)
        {
            isElite = true;
            RegisterAsBoss();
        }

        if (!Flight) ApplySwarmVisualAndPhysicalVariation();
        PickNewWanderDirection();
    }

    private void Start()
    {
        ApplyJackpotModifiers();
        // Boss'ların ve kendi özel dokusu olan düşmanların orijinal rengini ASLA mora boyama!
        if (isBoss || isTreasureGoblin || isShieldedTank) return;

        if (isElite && transform.localScale.x < 1.25f)
        {
            transform.localScale *= Random.Range(1.22f, 1.35f);
        }
    }

    // =========================================================================================
    // 1. SÜRÜ VARYASYONU, ELİT PARLAYAN GÖZLER, KALKANLI TANK VE HAZİNE GOBLİNİ KURULUMU
    // =========================================================================================
    private void ApplySwarmVisualAndPhysicalVariation()
    {
        if (!enableSwarmVariation) return;

        // A) Animasyon hızını ve başlangıç karesini rastgeleleştir
        if (cachedAnimator != null)
        {
            float randSpeed = Random.Range(animSpeedVariationRange.x, animSpeedVariationRange.y);
            cachedAnimator.speed = randSpeed;
            AnimatorStateInfo st = cachedAnimator.GetCurrentAnimatorStateInfo(0);
            cachedAnimator.Play(st.fullPathHash, 0, Random.Range(0f, 1f));
        }

        if (isBoss || isTreasureGoblin || isShieldedTank) return;

        // B) Boyut Varyasyonu (Orijinal materyal/doku renklerini bozmadan!)
        if (isElite)
        {
            if (transform.localScale.x < 1.25f)
                transform.localScale *= Random.Range(1.22f, 1.35f);
        }
        else
        {
            float randScale = Random.Range(scaleVariationRange.x, scaleVariationRange.y);
            transform.localScale *= randScale;
            moveSpeed *= Random.Range(0.90f, 1.12f);

            // Sadece "skeleton / iskelet" isimli modellerde kemik tonu varyasyonu uygula; zombi ve diğer modelleri boyama!
            string lowerName = gameObject.name.ToLowerInvariant();
            if (lowerName.Contains("skel") || lowerName.Contains("iskelet"))
            {
                Color chosenBoneTint = BoneColorPalette[Random.Range(0, BoneColorPalette.Length)];
                ApplyTintToAllRenderers(chosenBoneTint, Color.black);
            }
        }
    }

    private void ApplyTintToAllRenderers(Color baseTint, Color emissionTint)
    {
        assignedVariantEmission = emissionTint;
        if (cachedRenderers == null) return;
        for (int i = 0; i < cachedRenderers.Length; i++)
        {
            originalBaseColors[i] = baseTint;
        }
        ResetHitFlashVisuals();
    }

    private void ApplyEliteVisualAuraAndEyes(Color bodyColor, Color eyeGlowColor)
    {
        // Kırmızı dış küreler tamamen kaldırıldı; sadece kaliteli gövde rengi ve hafif iç parlama uygulanır
        ApplyTintToAllRenderers(bodyColor, eyeGlowColor * 0.14f);

        Transform oldEyes = transform.Find("Elite_GlowingEyes");
        if (oldEyes != null) Destroy(oldEyes.gameObject);
    }

    // 2. KALKANLI / ZIRHLI TANK KURULUMU (Geniş/Kilolu, Yavaş, Önden %55 Hasar Bloklar)
    public void SetupAsShieldedTank()
    {
        if (isBoss || isTreasureGoblin) return;
        isShieldedTank = true;
        isElite = true;
        ApplyJackpotModifiers();

        // Biraz daha geniş ve kilolu/ağır görünüm
        Vector3 s = transform.localScale;
        transform.localScale = new Vector3(s.x * 1.38f, s.y * 1.15f, s.z * 1.38f);

        maxHealth *= 1.45f;
        currentHealth = maxHealth;
        armor += 35f;
        frontShieldBlockMitigation = 0.55f;
        moveSpeed = Mathf.Clamp(moveSpeed * 0.72f, 2.3f, 4.5f);
        UpdateMitingationDisplay();

        // Koyu çelik zırh rengi (Önündeki mavi kutu tamamen kaldırıldı!)
        ApplyEliteVisualAuraAndEyes(new Color(0.35f, 0.45f, 0.58f, 1f), Color.black);

        Transform oldShield = transform.Find("Tank_FrontShieldVisual");
        if (oldShield != null) Destroy(oldShield.gameObject);
    }

    // 3. HAZİNE GOBLİNİ (ALTIN HIRSIZI) KURULUMU (Saf Altın, Çok Hızlı Kaçar, 15sn Ömrü Var)
    public void SetupAsTreasureGoblin()
    {
        isTreasureGoblin = true;
        ApplyJackpotModifiers();
        isElite = true;
        isShieldedTank = false;
        goblinRemainingTimer = goblinEscapeTime;
        isGoblinBurrowing = false;

        transform.localScale = Vector3.one * 1.12f;
        maxHealth = Mathf.Max(160f, maxHealth * 2.6f);
        currentHealth = maxHealth;
        moveSpeed = 8.2f; // Çok hızlı kaçar!
        attackDamage = 0f; // Oyuncuya asla saldırmaz

        if (cachedAnimator != null) cachedAnimator.speed = 1.45f;

        // Parlak Saf Altın Renk & Altın Emisyon
        ApplyTintToAllRenderers(new Color(1.00f, 0.84f, 0.12f, 1f), new Color(1.2f, 0.85f, 0.05f, 1f));
    }

    private float jackpotHealth = 1f;
    private float jackpotSize = 1f;
    internal float JackpotSpeed => isBoss || isTreasureGoblin ? 1f
        : JackpotEffects.Factor(JackpotRewardType.Frenzy, 2f) * JackpotEffects.Factor(JackpotRewardType.Freeze, 0.65f);

    internal void ApplyJackpotModifiers()
    {
        bool eligible = !isBoss && !isTreasureGoblin;
        float health = eligible ? JackpotEffects.Factor(JackpotRewardType.Empowered, 1.5f) : 1f;
        float size = eligible && !isElite && !isShieldedTank && !Flight
            ? JackpotEffects.Factor(JackpotRewardType.Giant, 1.5f) : 1f;
        if (health != jackpotHealth)
        {
            float ratio = health / jackpotHealth;
            maxHealth *= ratio;
            currentHealth *= ratio;
            jackpotHealth = health;
        }
        if (size != jackpotSize)
        {
            transform.localScale *= size / jackpotSize;
            jackpotSize = size;
        }
    }

    private void OnEnable()
    {
        isDead = false;
        if (Flight)
        {
            currentTarget = null;
            currentTargetStats = lastAttacker = burnAttacker = null;
            nextTargetSearchTime = nextPopupTime = accumulatedPopupDamage = burnDamagePerTick = 0f;
            accumulatedCritFlag = false;
            isRepositioning = false;
        }
        currentVerticalClimbVel = 0f;
        stuckAgainstWallTimer = 0f;
        ledgeVaultTimer = 0f;

        if (!Flight) IgnoreCollisionsWithOtherEnemies();

        if (!ActiveEnemies.Contains(this))
            ActiveEnemies.Add(this);

        if (isBoss && !ActiveBosses.Contains(this))
            ActiveBosses.Add(this);

        if (isBoss)
            SpecialAttack = BossAttack.Create(this, bossAbility, cachedAnimator, bossAttackClip, bossContactFrame, bossOrbPrefab);
    }

    private void IgnoreCollisionsWithOtherEnemies()
    {
        if (myColliders == null || myColliders.Length == 0) return;

        for (int i = 0; i < ActiveEnemies.Count; i++)
        {
            Enemy other = ActiveEnemies[i];
            if (other == null || other == this || other.myColliders == null) continue;

            for (int a = 0; a < myColliders.Length; a++)
            {
                Collider colA = myColliders[a];
                if (colA == null || colA.isTrigger) continue;

                for (int b = 0; b < other.myColliders.Length; b++)
                {
                    Collider colB = other.myColliders[b];
                    if (colB == null || colB.isTrigger) continue;
                    Physics.IgnoreCollision(colA, colB, true);
                }
            }
        }
    }

    private void OnDisable()
    {
        ActiveEnemies.Remove(this);
        if (jackpotSize != 1f) transform.localScale /= jackpotSize;
        if (jackpotHealth != 1f)
        {
            maxHealth /= jackpotHealth;
            currentHealth /= jackpotHealth;
        }
        jackpotHealth = jackpotSize = 1f;
        SpecialAttack?.Dispose();
        SpecialAttack = null;
        ActiveBosses.Remove(this);
        NetworkManager.UnregisterEnemy(this);
        if (!Flight)
        {
            SetBodyVisible(true);
            ResetHitFlashVisuals();
        }
        currentKnockbackVelocity = Vector3.zero;
        burnRemainingTime = 0f;
    }

    private static long GetCellKey(int cx, int cz)
    {
        return ((long)cx << 32) ^ (uint)cz;
    }

    private static void RebuildSpatialGridIfNeeded()
    {
        int currentFrame = Time.frameCount;
        if (lastSpatialGridFrame == currentFrame) return;
        lastSpatialGridFrame = currentFrame;

        foreach (var kvp in spatialGrid)
        {
            kvp.Value.Clear();
            listPool.Push(kvp.Value);
        }
        spatialGrid.Clear();

        int count = ActiveEnemies.Count;
        for (int i = 0; i < count; i++)
        {
            Enemy e = ActiveEnemies[i];
            if (e == null || e.isDead) continue;

            Vector3 p = e.transform.position;
            int cx = Mathf.FloorToInt(p.x / SPATIAL_CELL_SIZE);
            int cz = Mathf.FloorToInt(p.z / SPATIAL_CELL_SIZE);
            long key = GetCellKey(cx, cz);

            if (!spatialGrid.TryGetValue(key, out List<Enemy> cellList))
            {
                cellList = listPool.Count > 0 ? listPool.Pop() : new List<Enemy>(12);
                spatialGrid[key] = cellList;
            }
            cellList.Add(e);
        }
    }

    public Vector3 ProjectileAimPoint(float normalHeight)
    {
        if (projectileAimAnchor != null) return projectileAimAnchor.position;
        if (!isBoss) return transform.position + Vector3.up * normalHeight;

        if (bossHips == null && cachedAnimator != null && cachedAnimator.isInitialized && cachedAnimator.isHuman)
        {
            bossHips = cachedAnimator.GetBoneTransform(HumanBodyBones.Hips);
            bossChest = cachedAnimator.GetBoneTransform(HumanBodyBones.Chest);
        }

        if (bossHips != null && bossChest != null)
            return Vector3.Lerp(bossHips.position, bossChest.position, 0.5f);
        if (bossCapsule != null) return bossCapsule.transform.TransformPoint(bossCapsule.center);
        return transform.position + Vector3.up * normalHeight;
    }

    public bool AimRayHitsBoss(Ray ray, float maxDistance)
    {
        return bossCapsule != null && bossCapsule.Raycast(ray, out _, maxDistance);
    }

    public void RegisterAsBoss()
    {
        isBoss = true;
        isElite = true;
        ApplyJackpotModifiers();
        bossCapsule = GetComponent<CapsuleCollider>();
        if (!ActiveBosses.Contains(this))
            ActiveBosses.Add(this);
    }

    public void InitializeDifficulty(float extraHealth, float extraDamage, float extraArmor, float extraSpeed)
    {
        maxHealth = Mathf.Max(18f, maxHealth / jackpotHealth + extraHealth);
        jackpotHealth = 1f;
        currentHealth = maxHealth;
        attackDamage = Mathf.Max(6f, attackDamage + extraDamage);
        armor = Mathf.Max(0f, armor + extraArmor);
        moveSpeed = Mathf.Clamp(moveSpeed + extraSpeed, 2.6f, 8.8f);
        ApplyJackpotModifiers();
        UpdateMitingationDisplay();
    }

    public void InitializeBossStats(int waveNumber, float targetMaxHealth, float targetDamage, float targetArmor, float targetSpeed)
    {
        bossWaveNumber = Mathf.Max(1, waveNumber);
        RegisterAsBoss();

        maxHealth = Mathf.Max(500f, targetMaxHealth);
        currentHealth = maxHealth;
        attackDamage = Mathf.Max(25f, targetDamage);
        armor = Mathf.Clamp(targetArmor, 0f, 350f);
        moveSpeed = Mathf.Clamp(targetSpeed, 3.2f, 9.2f);

        // DEV BOSS SALDIRI MENZİLİ: Boss'un kendi CapsuleCollider yarıçapını ölçer ve
        // fiziksel gövdesinin 2.2 metre dışından oyuncuya rahatça vurabilmesini garanti eder!
        float bodyRadius = 1.5f;
        CapsuleCollider cap = GetComponent<CapsuleCollider>();
        if (cap != null)
        {
            bodyRadius = cap.radius * Mathf.Max(transform.localScale.x, transform.localScale.z);
        }
        attackRange = Mathf.Max(attackRange, bodyRadius + 2.2f);

        if (rb != null) rb.mass = Mathf.Max(rb.mass, 80f);

        UpdateMitingationDisplay();
    }

    public void SetDifficultyLevelContext(int diffLevel)
    {
        spawnedDifficultyLevel = Mathf.Max(0, diffLevel);
    }

    public void OnValidate()
    {
        UpdateMitingationDisplay();
        if (Application.isPlaying && hasInitialized && currentHealth <= 0f && !isDead)
        {
            Die();
        }
    }

    private void UpdateMitingationDisplay()
    {
        if (armorConstantK <= 0f) armorConstantK = 100f;
        float mitigation = CalculateMitigation();
        damageMitigationPercent = Mathf.Round(mitigation * 100f);
    }

    public float CalculateMitigation()
    {
        if (armor >= 0f)
            return armor / (armor + armorConstantK);
        else
            return -(-armor / (-armor + armorConstantK));
    }

    private void FixedUpdate()
    {
        if (isDead || isGoblinBurrowing) return;
        if (Flight && NetworkManager.Instance && NetworkManager.Instance.isNetworkActive && !NetworkManager.Instance.isRoomHost)
        {
            Flight.Step(null);
            return;
        }

        // FixedUpdate içinde RebuildSpatialGridIfNeeded(); satırının hemen üstüne ekle:
        if (burnRemainingTime > 0f)
        {
            burnRemainingTime -= Time.fixedDeltaTime;
            burnTickTimer -= Time.fixedDeltaTime;
            if (burnTickTimer <= 0f)
            {
                burnTickTimer = 0.5f; // Saniyede 2 kez hafif yanma tiki vurur
                ProcessBurnTickDamage();
            }
        }

        RebuildSpatialGridIfNeeded();

        if (currentKnockbackVelocity.sqrMagnitude > 0.01f)
        {
            currentKnockbackVelocity = Vector3.Lerp(currentKnockbackVelocity, Vector3.zero, 14f * Time.fixedDeltaTime);
        }
        else
        {
            currentKnockbackVelocity = Vector3.zero;
        }

        // Hazine Goblini Süre Kontrolü (15 saniye dolarsa toprağa gömülüp kaçar!)
        if (isTreasureGoblin)
        {
            goblinRemainingTimer -= Time.fixedDeltaTime;
            if (goblinRemainingTimer <= 0f)
            {
                StartCoroutine(GoblinBurrowAndEscapeRoutine());
                return;
            }
        }

        if (Time.time >= nextTargetSearchTime ||
            currentTarget == null ||
            (currentTargetStats != null && (currentTargetStats.IsIncapacitated || currentTargetStats.isInSafeZone)))
        {
            UpdateTarget();
            nextTargetSearchTime = Time.time + 0.18f + (myTickSlot * 0.03f);
        }

        if (Flight)
        {
            Flight.Step(currentTargetStats);
            return;
        }

        if (SpecialAttack != null)
        {
            if (SpecialAttack.Step(currentTargetStats, rb))
            {
                nextAttackTime = Time.time + attackCooldown;
                return;
            }

            if (NetworkManager.Instance != null && NetworkManager.Instance.isNetworkActive && !NetworkManager.Instance.isRoomHost)
                return;
        }

        if (currentTarget != null)
        {
            if (isTreasureGoblin)
            {
                FleeFromTargetAsGoblin();
            }
            else
            {
                MoveTorwardsTarget();
                TryAttackTarget();
            }
        }
        else
        {
            WanderWhenNoTarget();
        }
    }

    private void FleeFromTargetAsGoblin()
    {
        Vector3 myPos = transform.position;
        Vector3 awayFromPlayer = myPos - currentTarget.position;
        awayFromPlayer.y = 0f;

        if (awayFromPlayer.sqrMagnitude < 0.01f) awayFromPlayer = transform.forward;
        awayFromPlayer.Normalize();

        // Harita sınırlarına (-165m / +165m) çok yaklaştıysa merkeze doğru kıvrılarak kaçsın ki köşede sıkışmasın
        if (Mathf.Abs(myPos.x) > 155f || Mathf.Abs(myPos.z) > 155f)
        {
            Vector3 toArenaCenter = new Vector3(-myPos.x, 0f, -myPos.z).normalized;
            awayFromPlayer = Vector3.Lerp(awayFromPlayer, toArenaCenter, 0.65f).normalized;
        }

        awayFromPlayer = AvoidSafeZones(awayFromPlayer);

        CheckWallAndLedgeState(myPos, awayFromPlayer, out bool footHit, out bool chestHit, out float ledgeTopY);
        float finalY = rb.linearVelocity.y;

        if ((footHit || wasClimbingWallLastTick) && !chestHit && ledgeTopY > -900f)
        {
            TriggerInstantLedgeMantle(awayFromPlayer, ledgeTopY);
            finalY = 4.2f;
        }
        else if (footHit || chestHit)
        {
            finalY = baseClimbSpeed * 1.35f;
            wasClimbingWallLastTick = true;
        }
        else
        {
            wasClimbingWallLastTick = false;
        }

        Vector3 vel = (awayFromPlayer * moveSpeed) + currentKnockbackVelocity;
        rb.linearVelocity = new Vector3(vel.x, finalY, vel.z);

        if (awayFromPlayer.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(awayFromPlayer), 14f * Time.fixedDeltaTime);
        }
    }

    private System.Collections.IEnumerator GoblinBurrowAndEscapeRoutine()
    {
        isGoblinBurrowing = true;
        rb.linearVelocity = Vector3.zero;
        rb.isKinematic = true;

        SpawnDeathExplosionVFX();

        Vector3 startScale = transform.localScale;
        Vector3 startPos = transform.position;
        float t = 0f;
        while (t < 0.65f)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / 0.65f);
            transform.position = startPos + Vector3.down * (p * 1.5f);
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, p);
            transform.Rotate(Vector3.up * (720f * Time.deltaTime));
            yield return null;
        }

        ActiveEnemies.Remove(this);
        Destroy(transform.root.gameObject);
    }

    // =========================================================================================
    // KESİNTİSİZ KENAR AŞMA (LEDGE MANTLE) & SÜRÜ TIRMANIŞI
    // =========================================================================================
    private void MoveTorwardsTarget()
    {
        if (currentTarget == null) return;

        Vector3 myPos = transform.position;
        Vector3 targetPos = currentTarget.position;
        Vector3 toTarget = targetPos - myPos;
        float heightDiffToTarget = targetPos.y - myPos.y;

        Vector3 flatToTarget = new Vector3(toTarget.x, 0f, toTarget.z);
        float flatDist = flatToTarget.magnitude;
        Vector3 desiredDir = flatDist > 0.001f ? (flatToTarget / flatDist) : transform.forward;
        // A large capsule can land on the player and keep pushing into them,
        // leaving the boss permanently too high to start its special.
        if (isBoss && bossCapsule && heightDiffToTarget < -0.65f && flatDist < bossCapsule.bounds.extents.x)
        {
            rb.linearVelocity = -desiredDir * moveSpeed + Vector3.up * rb.linearVelocity.y;
            return;
        }

        desiredDir = AvoidSafeZones(desiredDir);

        CheckWallAndLedgeState(myPos, desiredDir, out bool footHitWall, out bool chestHitWall, out float ledgeTopY);
        isBlockedByWallInFront = footHitWall || chestHitWall;

        bool isActivelyClimbingOrVaulting = wasClimbingWallLastTick || ledgeVaultTimer > 0f || isBlockedByWallInFront;

        if (!isActivelyClimbingOrVaulting && flatDist <= attackRange * 0.7f && Mathf.Abs(heightDiffToTarget) < 0.65f && currentKnockbackVelocity.sqrMagnitude < 0.1f)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            return;
        }

        CalculateSwarmSeparationAndClimbing(myPos, desiredDir, heightDiffToTarget, out Vector3 separationVec, out float crowdClimbBoostY, out int nearbyCrowdCount);

        if (Time.time >= nextWallCheckTime)
        {
            nextWallCheckTime = Time.time + 0.06f + (myTickSlot * 0.01f);
            float movedHoriz = Vector2.Distance(new Vector2(myPos.x, myPos.z), new Vector2(lastCheckedPos.x, lastCheckedPos.z));
            lastCheckedPos = myPos;

            if ((heightDiffToTarget > 0.5f || isBlockedByWallInFront) && movedHoriz < 0.15f)
                stuckAgainstWallTimer += 0.12f;
            else if (!isBlockedByWallInFront)
                stuckAgainstWallTimer = Mathf.Max(0f, stuckAgainstWallTimer - 0.15f);
        }

        bool needsToScaleWall = isBlockedByWallInFront || (stuckAgainstWallTimer >= 0.18f && heightDiffToTarget > 0.4f);

        float effectiveSpeed = moveSpeed * JackpotSpeed * PlayerStats.GetGlobalEnemySpeedMultiplier();
        float finalVelY = rb.linearVelocity.y;

        if ((wasClimbingWallLastTick || footHitWall) && !chestHitWall && ledgeTopY > -900f)
        {
            TriggerInstantLedgeMantle(desiredDir, ledgeTopY);
            finalVelY = 4.2f;
            effectiveSpeed *= ledgeVaultBoost * 1.35f;
        }
        else if (ledgeVaultTimer > 0f)
        {
            ledgeVaultTimer -= Time.fixedDeltaTime;
            desiredDir = ledgeVaultDirection;
            effectiveSpeed *= ledgeVaultBoost * 1.25f;
            finalVelY = Mathf.Max(finalVelY, 1.2f);
            separationVec = Vector3.zero;
        }
        else if (needsToScaleWall)
        {
            float swarmMultiplier = 1f + Mathf.Min(6, nearbyCrowdCount) * 0.25f;
            float targetClimbSpeed = Mathf.Max(baseClimbSpeed * 1.25f, (baseClimbSpeed * swarmMultiplier) + crowdClimbBoostY);
            currentVerticalClimbVel = Mathf.Lerp(currentVerticalClimbVel, targetClimbSpeed, 18f * Time.fixedDeltaTime);
            finalVelY = currentVerticalClimbVel;

            effectiveSpeed *= 0.85f;
            wasClimbingWallLastTick = true;
        }
        else if (wasClimbingWallLastTick)
        {
            TriggerInstantLedgeMantle(desiredDir, myPos.y + 0.25f);
            finalVelY = 3.5f;
            effectiveSpeed *= ledgeVaultBoost * 1.25f;
        }
        else if (crowdClimbBoostY > 0.1f && !(isBoss && flatDist <= attackRange && heightDiffToTarget <= 0.65f))
        {
            float maxAllowedStackY = Mathf.Max(targetPos.y + 2.8f, myPos.y);
            if (myPos.y < maxAllowedStackY)
            {
                currentVerticalClimbVel = Mathf.Lerp(currentVerticalClimbVel, crowdClimbBoostY, 14f * Time.fixedDeltaTime);
                finalVelY = Mathf.Max(finalVelY, currentVerticalClimbVel);
            }
        }
        else
        {
            currentVerticalClimbVel = Mathf.Lerp(currentVerticalClimbVel, 0f, 12f * Time.fixedDeltaTime);
        }

        Vector3 horizontalMove = (desiredDir * effectiveSpeed) + separationVec + currentKnockbackVelocity;
        rb.linearVelocity = new Vector3(horizontalMove.x, finalVelY, horizontalMove.z);

        Vector3 lookDir = new Vector3(desiredDir.x, 0f, desiredDir.z);
        if (lookDir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(lookDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 12f * Time.fixedDeltaTime);
        }
    }

    private void TriggerInstantLedgeMantle(Vector3 forwardDir, float surfaceY)
    {
        wasClimbingWallLastTick = false;
        stuckAgainstWallTimer = 0f;
        ledgeVaultTimer = 0.32f;
        ledgeVaultDirection = forwardDir.normalized;

        Vector3 pos = transform.position;
        float targetY = Mathf.Max(pos.y + 0.18f, surfaceY + 0.08f);
        Vector3 mantlePos = new Vector3(pos.x, targetY, pos.z) + (ledgeVaultDirection * 0.42f);
        transform.position = mantlePos;
    }

    private void CheckWallAndLedgeState(Vector3 myPos, Vector3 dir, out bool footHit, out bool chestHit, out float ledgeTopY)
    {
        footHit = false;
        chestHit = false;
        ledgeTopY = -999f;

        float checkDist = isBoss ? 2.2f : (isElite ? 1.65f : 1.25f);
        Vector3 footOrigin = myPos + Vector3.up * 0.15f;
        Vector3 chestOrigin = myPos + Vector3.up * 0.95f;

        if (Physics.Raycast(footOrigin, dir, out RaycastHit fHit, checkDist, ~0, QueryTriggerInteraction.Ignore))
        {
            if (fHit.collider != null && fHit.normal.y < 0.55f &&
                fHit.collider.GetComponentInParent<PlayerStats>() == null &&
                fHit.collider.GetComponentInParent<Enemy>() == null)
            {
                footHit = true;
            }
        }

        if (Physics.Raycast(chestOrigin, dir, out RaycastHit cHit, checkDist, ~0, QueryTriggerInteraction.Ignore))
        {
            if (cHit.collider != null && cHit.normal.y < 0.55f &&
                cHit.collider.GetComponentInParent<PlayerStats>() == null &&
                cHit.collider.GetComponentInParent<Enemy>() == null)
            {
                chestHit = true;
            }
        }

        if ((footHit || wasClimbingWallLastTick) && !chestHit)
        {
            Vector3 probeTop = myPos + (dir * 0.75f) + (Vector3.up * 2.2f);
            if (Physics.Raycast(probeTop, Vector3.down, out RaycastHit groundHit, 3.0f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (groundHit.collider != null && groundHit.normal.y > 0.65f &&
                    groundHit.collider.GetComponentInParent<Enemy>() == null)
                {
                    ledgeTopY = groundHit.point.y;
                }
            }
        }
    }

    private void CalculateSwarmSeparationAndClimbing(Vector3 myPos, Vector3 desiredDir, float heightDiffToTarget, out Vector3 separationForce, out float climbBoostY, out int nearbyCount)
    {
        separationForce = Vector3.zero;
        climbBoostY = 0f;
        nearbyCount = 0;

        int cx = Mathf.FloorToInt(myPos.x / SPATIAL_CELL_SIZE);
        int cz = Mathf.FloorToInt(myPos.z / SPATIAL_CELL_SIZE);

        float personalSpace = isBoss ? 1.85f : (isElite ? 1.25f : 0.78f);
        float stackRadius = isBoss ? 2.4f : stackDetectionRadius;
        float stackRadiusSqr = stackRadius * stackRadius;

        int enemiesInFrontCount = 0;
        int checkedNeighbors = 0;

        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dz = -1; dz <= 1; dz++)
            {
                long key = GetCellKey(cx + dx, cz + dz);
                if (!spatialGrid.TryGetValue(key, out List<Enemy> cellEnemies)) continue;

                int cellCount = cellEnemies.Count;
                for (int i = 0; i < cellCount; i++)
                {
                    Enemy other = cellEnemies[i];
                    if (other == null || other == this || other.isDead) continue;

                    Vector3 diff = myPos - other.transform.position;
                    if (Mathf.Abs(diff.y) > 2.2f) continue;

                    float horizSqr = (diff.x * diff.x) + (diff.z * diff.z);
                    if (horizSqr > stackRadiusSqr || horizSqr < 0.0001f) continue;

                    nearbyCount++;
                    float horizDist = Mathf.Sqrt(horizSqr);
                    Vector3 horizDirFromOther = new Vector3(diff.x, 0f, diff.z) / horizDist;

                    if (horizDist < personalSpace)
                    {
                        float pushStrength = (1f - (horizDist / personalSpace)) * 3.2f;
                        separationForce += horizDirFromOther * pushStrength;
                    }

                    Vector3 toOtherDir = -horizDirFromOther;
                    if (Vector3.Dot(desiredDir, toOtherDir) > 0.25f && myPos.y >= other.transform.position.y - 0.35f)
                    {
                        enemiesInFrontCount++;
                    }

                    checkedNeighbors++;
                    if (checkedNeighbors >= 14) break;
                }
                if (checkedNeighbors >= 14) break;
            }
            if (checkedNeighbors >= 14) break;
        }

        if (enemiesInFrontCount > 0 && (nearbyCount >= 2 || heightDiffToTarget > 0.8f || isBlockedByWallInFront))
        {
            float baseStepUp = heightDiffToTarget > 0.8f ? 4.8f : 3.2f;
            climbBoostY = baseStepUp + Mathf.Min(4, enemiesInFrontCount) * 1.15f;
            separationForce *= 0.35f;
        }
    }

    public void TakeDamage(float rawDamage, PlayerStats attacker = null, bool isCrit = false, bool elementalImpact = false)
    {
        if (isDead) return;

        if (NetworkManager.Instance != null && NetworkManager.Instance.isNetworkActive)
        {
            int attackerSlot = attacker != null ? attacker.playerSlotIndex : 0;
            if (Flight)
            {
                NetworkManager.Instance.SendFlyingDamage(this, rawDamage, attackerSlot, isCrit);
                return;
            }
            NetworkManager.Instance.BroadcastEnemyHitOrDeath(this, rawDamage, attackerSlot, isCrit);
        }

        ApplyNetworkDamage(rawDamage, attacker, isCrit, elementalImpact);
    }

    public void ApplyNetworkDamage(float rawDamage, PlayerStats attacker = null, bool isCrit = false, bool elementalImpact = false)
    {
        if (isDead) return;

        if (attacker != null)
            lastAttacker = attacker;

        // KALKANLI TANK ÖNDEN BLOKLAMA KONTROLÜ:
        bool blockedByFrontShield = false;
        if (isShieldedTank && attacker != null)
        {
            Vector3 toAttacker = attacker.transform.position - transform.position;
            toAttacker.y = 0f;
            if (toAttacker.sqrMagnitude > 0.001f)
            {
                float dot = Vector3.Dot(transform.forward, toAttacker.normalized);
                // Saldırı ön 130 derecelik açıdan geliyorsa kalkan bloklar!
                if (dot > 0.20f)
                {
                    blockedByFrontShield = true;
                    rawDamage *= (1f - Mathf.Clamp(frontShieldBlockMitigation, 0.1f, 0.90f));
                }
            }
        }

        float mitigation = CalculateMitigation();
        float finalDamage = rawDamage * (1f - mitigation);
        currentHealth -= finalDamage;

        bool showHit = BodyInView();
        if (Flight) Flight.React();
        else if (showHit) TriggerHitFlash(isCrit);

        if (attacker == null || attacker.isLocalPlayer)
        {
            // Saldıran karakter Alien veya Magma ise genel vuruş sesini (PlayEnemyHit) ÇALMA!
            // Böylece sadece kendi özel Plazma / Magma vuruş-patlama sesleri duyulur, sesler asla çakışmaz.
            bool isCustomHitSoundCharacter = false;
            if (attacker != null)
            {
                Weapon w = attacker.GetComponentInChildren<Weapon>(true);
                if (w != null && (w.characterPreset == WeaponCharacterPreset.Alien || w.characterPreset == WeaponCharacterPreset.Magma))
                {
                    isCustomHitSoundCharacter = true;
                }
                else
                {
                    string checkName = (attacker.gameObject.name + " " + (attacker.assignedCharacterData != null ? attacker.assignedCharacterData.name : "")).ToLowerInvariant();
                    if (checkName.Contains("alien") || checkName.Contains("uzay") ||
                        checkName.Contains("magma") || checkName.Contains("pyro") ||
                        checkName.Contains("ates") || checkName.Contains("ateş"))
                    {
                        isCustomHitSoundCharacter = true;
                    }
                }
            }

            if (!isCustomHitSoundCharacter)
            {
                AudioManager.PlayEnemyHit(isCrit, blockedByFrontShield ? 50f : armor, isElite || isBoss || blockedByFrontShield);
            }
        }

        if (showHit)
        {
            if (blockedByFrontShield) SpawnShieldBlockSparksVFX();
            else SpawnHitImpactVFX(isCrit);
        }

        if (!Flight && attacker != null && attacker.knockbackForce > 0.05f)
        {
            float kbMult = isShieldedTank ? 0.30f : 1.0f;
            ApplyKnockbackFromAttacker(attacker.transform.position, attacker.knockbackForce * kbMult, isCrit);
        }

        accumulatedPopupDamage += finalDamage;
        if (isCrit) accumulatedCritFlag = true;

        if (Time.time >= nextPopupTime && accumulatedPopupDamage >= 1f)
        {
            SpawnDamagePopup(Mathf.RoundToInt(accumulatedPopupDamage), accumulatedCritFlag);
            accumulatedPopupDamage = 0f;
            accumulatedCritFlag = false;
            nextPopupTime = Time.time + 0.15f;
        }

        if (currentHealth <= 0f)
        {
            currentHealth = 0f;
            if (accumulatedPopupDamage >= 1f)
            {
                SpawnDamagePopup(Mathf.RoundToInt(accumulatedPopupDamage), accumulatedCritFlag);
                accumulatedPopupDamage = 0f;
                accumulatedCritFlag = false;
            }
            Die(elementalImpact);
        }
    }

    private void ResetHitFlashVisuals()
    {
        if (cachedRenderers == null) return;
        if (hitFlashPropBlock == null)
            hitFlashPropBlock = new MaterialPropertyBlock();

        for (int i = 0; i < cachedRenderers.Length; i++)
        {
            Renderer r = cachedRenderers[i];
            if (r == null) continue;
            if (r.gameObject.name.Contains("Eye") || r.gameObject.name.Contains("Shield")) continue;

            r.GetPropertyBlock(hitFlashPropBlock);
            Color orig = (originalBaseColors != null && i < originalBaseColors.Length) ? originalBaseColors[i] : Color.white;
            hitFlashPropBlock.SetColor("_BaseColor", orig);
            hitFlashPropBlock.SetColor("_Color", orig);
            hitFlashPropBlock.SetColor("_EmissionColor", assignedVariantEmission);
            r.SetPropertyBlock(hitFlashPropBlock);
        }
    }

    private void ApplyKnockbackFromAttacker(Vector3 attackerPos, float force, bool isCrit)
    {
        Vector3 pushDir = transform.position - attackerPos;
        pushDir.y = 0f;
        if (pushDir.sqrMagnitude < 0.001f)
            pushDir = -transform.forward;
        pushDir.Normalize();

        pushDir = AvoidSafeZones(pushDir);

        float resistance = isBoss ? 0.20f : (isElite ? 0.55f : 1.0f);
        float critBoost = isCrit ? 1.25f : 1.0f;
        float finalPushSpeed = Mathf.Clamp(force * resistance * critBoost, 0f, 18f);

        currentKnockbackVelocity = pushDir * finalPushSpeed;
    }

    private System.Collections.IEnumerator HitFlashRoutine(bool isCrit)
    {
        if (hitFlashPropBlock == null)
            hitFlashPropBlock = new MaterialPropertyBlock();

        Color flashColor = isCrit ? new Color(1f, 0.12f, 0.12f, 1f) : new Color(1f, 1f, 1f, 1f);
        Color emissionFlash = isCrit ? new Color(2.2f, 0.15f, 0.15f, 1f) : new Color(1.6f, 1.6f, 1.6f, 1f);

        for (int i = 0; i < cachedRenderers.Length; i++)
        {
            Renderer r = cachedRenderers[i];
            if (r == null || r.gameObject.name.Contains("Eye") || r.gameObject.name.Contains("Shield")) continue;
            r.GetPropertyBlock(hitFlashPropBlock);
            hitFlashPropBlock.SetColor("_BaseColor", flashColor);
            hitFlashPropBlock.SetColor("_Color", flashColor);
            hitFlashPropBlock.SetColor("_EmissionColor", emissionFlash);
            r.SetPropertyBlock(hitFlashPropBlock);
        }

        yield return new WaitForSeconds(hitFlashDuration);

        ResetHitFlashVisuals();
        hitFlashCoroutine = null;
    }

    private void TriggerHitFlash(bool isCrit)
    {
        if (!gameObject.activeInHierarchy || cachedRenderers == null || cachedRenderers.Length == 0) return;

        if (hitFlashCoroutine != null)
            StopCoroutine(hitFlashCoroutine);

        hitFlashCoroutine = StartCoroutine(HitFlashRoutine(isCrit));
    }

    public void ApplyNetworkSync(Vector3 hostPosition, float hostHealth)
    {
        if (isDead) return;

        if ((transform.position - hostPosition).sqrMagnitude > 0.25f)
        {
            transform.position = Vector3.Lerp(transform.position, hostPosition, 0.45f);
        }

        if (hostHealth <= 0f && !isDead)
        {
            currentHealth = 0f;
            Die();
        }
        else
        {
            currentHealth = hostHealth;
        }
    }

    private void SpawnDamagePopup(int damageValue, bool isCrit = false, bool isBurn = false)
    {
        if (damagePopUpPrefab == null || damageValue <= 0 || !BodyInView()) return;

        float popupHeight = 1.8f;
        if (isBoss)
        {
            CapsuleCollider cap = GetComponent<CapsuleCollider>();
            popupHeight = cap != null ? Mathf.Clamp(cap.height * transform.localScale.y * 0.75f, 3.2f, 8.5f) : 4.2f;
        }

        Vector3 spawnPos = transform.position + Vector3.up * popupHeight + new Vector3(Random.Range(-0.4f, 0.4f), 0f, Random.Range(-0.4f, 0.4f));

        GameObject popupObj = ObjectPoolManager.Instance != null
            ? ObjectPoolManager.Instance.Spawn(damagePopUpPrefab, spawnPos, Quaternion.identity)
            : Instantiate(damagePopUpPrefab, spawnPos, Quaternion.identity);

        DamagePopUp popup = popupObj.GetComponent<DamagePopUp>();
        if (popup != null)
        {
            bool showArmoredColor = !isBurn && (isShieldedTank || armor >= 35f);
            popup.Setup(damageValue, isCrit, showArmoredColor, isBurn);
        }
    }

    private void Die(bool elementalImpact = false)
    {
        if (isDead) return;
        isDead = true;
        SpecialAttack?.Dispose();
        SpecialAttack = null;
        ActiveEnemies.Remove(this);
        ActiveBosses.Remove(this);

        PlayerStats killer = lastAttacker != null ? lastAttacker : currentTargetStats;
        if (killer == null && PlayerStats.ActivePlayers.Count > 0)
            killer = PlayerStats.ActivePlayers[0];

        if (killer != null)
        {
            killer.RegisterKill();
            if (lastAttacker == killer && killer.isLocalPlayer)
                AchievementService.RecordElimination(isBoss);
        }

        if (NearCamera(transform.position)) AudioManager.PlayEnemyDeath();
        // Elemental impacts already provide the burst. Avoid overlaying untextured smoke.
        if (!elementalImpact && !Flight && BodyInView()) SpawnDeathExplosionVFX();
        SpawnDualCurrencyDrops(killer);

        if (Flight)
        {
            NetworkManager.UnregisterEnemy(this);
            Flight.Die();
        }
        else Destroy(transform.root.gameObject);
    }

    private static Material GetOrCreateParticleMaterial()
    {
        if (sharedVfxMaterial != null) return sharedVfxMaterial;
        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        sharedVfxMaterial = new Material(sh);
        sharedVfxMaterial.enableInstancing = true;
        return sharedVfxMaterial;
    }

    private static void EnsureSharedParticleSystemsExist()
    {
        if (sharedBloodNormalPS == null)
        {
            GameObject go = new GameObject("Global_SharedBloodNormal_VFX");
            sharedBloodNormalPS = go.AddComponent<ParticleSystem>();
            ConfigureSharedBloodPS(sharedBloodNormalPS, false);
        }
        if (sharedBloodCritPS == null)
        {
            GameObject go = new GameObject("Global_SharedBloodCrit_VFX");
            sharedBloodCritPS = go.AddComponent<ParticleSystem>();
            ConfigureSharedBloodPS(sharedBloodCritPS, true);
        }
        if (sharedDeathSmokePS == null)
        {
            GameObject go = new GameObject("Global_SharedDeathSmoke_VFX");
            sharedDeathSmokePS = go.AddComponent<ParticleSystem>();
            ConfigureSharedSmokePS(sharedDeathSmokePS);
        }
        if (sharedShieldBlockSparkPS == null)
        {
            GameObject go = new GameObject("Global_SharedShieldSpark_VFX");
            sharedShieldBlockSparkPS = go.AddComponent<ParticleSystem>();
            ConfigureSharedShieldSparkPS(sharedShieldBlockSparkPS);
        }
    }

    private static void ConfigureSharedBloodPS(ParticleSystem ps, bool isCrit)
    {
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.maxParticles = 4000;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.16f, 0.30f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(isCrit ? 4.8f : 3.4f, isCrit ? 8.2f : 6.0f);
        main.startSize = new ParticleSystem.MinMaxCurve(isCrit ? 0.13f : 0.09f, isCrit ? 0.22f : 0.15f);
        main.gravityModifier = 2.2f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.88f, 0.06f, 0.08f, 1f),
            new Color(0.48f, 0.02f, 0.03f, 1f)
        );
        var emission = ps.emission; emission.enabled = false;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.15f;
        var sizeOverLifetime = ps.sizeOverLifetime; sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = GetOrCreateParticleMaterial();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private static void ConfigureSharedShieldSparkPS(ParticleSystem ps)
    {
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.maxParticles = 2000;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.25f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(5.0f, 9.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
        main.gravityModifier = 1.5f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.35f, 0.85f, 1f, 1f),
            new Color(0.9f, 0.98f, 1f, 1f)
        );
        var emission = ps.emission; emission.enabled = false;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.2f;
        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = 2.0f;
        renderer.sharedMaterial = GetOrCreateParticleMaterial();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private static void ConfigureSharedSmokePS(ParticleSystem ps)
    {
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.maxParticles = 4000;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.62f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 4.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.26f, 0.52f);
        main.gravityModifier = -0.20f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.95f, 0.95f, 0.96f, 0.85f),
            new Color(0.70f, 0.72f, 0.75f, 0.75f)
        );
        var emission = ps.emission; emission.enabled = false;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.35f;
        var sizeOverLifetime = ps.sizeOverLifetime; sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.3f, 1.25f), new Keyframe(1f, 0f));
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);
        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = GetOrCreateParticleMaterial();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private void SpawnHitImpactVFX(bool isCrit)
    {
        EnsureSharedParticleSystemsExist();
        ParticleSystem targetPS = isCrit ? sharedBloodCritPS : sharedBloodNormalPS;
        if (targetPS == null) return;

        Vector3 hitPos = (Flight ? ProjectileAimPoint(0f) : transform.position + Vector3.up * (isBoss ? 1.6f : 1.05f))
            + Random.insideUnitSphere * 0.2f;
        targetPS.transform.position = hitPos;
        targetPS.Emit(isCrit ? 15 : 9);
    }

    private void SpawnShieldBlockSparksVFX()
    {
        EnsureSharedParticleSystemsExist();
        if (sharedShieldBlockSparkPS == null) return;
        sharedShieldBlockSparkPS.transform.position = transform.position + Vector3.up * 1.05f + transform.forward * 0.55f;
        sharedShieldBlockSparkPS.Emit(12);
    }

    internal void SpawnDeathExplosionVFX()
    {
        EnsureSharedParticleSystemsExist();
        if (sharedDeathSmokePS == null) return;

        Vector3 centerPos = Flight ? ProjectileAimPoint(0f) : transform.position + Vector3.up * (isBoss ? 1.5f : 0.95f);
        sharedDeathSmokePS.transform.position = centerPos;
        int burstCount = isBoss ? 40 : (isElite ? 26 : 18);
        sharedDeathSmokePS.Emit(burstCount);
    }

    private void SpawnSingleGoldCoin(GameObject targetPrefab, Vector3 spawnPos, GoldPickupType type, int value, PlayerStats owner)
    {
        if (Flight) spawnPos.y = Flight.FloorHeight + 0.45f;
        if (targetPrefab == null) targetPrefab = gold;
        if (targetPrefab != null)
        {
            // SIFIR-GC OPTİMİZASYONU: Instantiate yerine ObjectPoolManager kullanıyoruz!
            GameObject coinObj = ObjectPoolManager.Instance != null
                ? ObjectPoolManager.Instance.Spawn(targetPrefab, spawnPos, targetPrefab.transform.rotation)
                : Instantiate(targetPrefab, spawnPos, targetPrefab.transform.rotation);

            GoldPickup pickup = coinObj.GetComponentInChildren<GoldPickup>();
            if (pickup == null) pickup = coinObj.AddComponent<GoldPickup>();
            pickup.ConfigureDrop(type, value, owner);
        }
        else
        {
            if (type == GoldPickupType.SharedJackpotGold)
            {
                if (GameManager.Instance != null) GameManager.Instance.AddSharedGold(value);
            }
            else if (owner != null && owner.isLocalPlayer)
            {
                owner.AddPersonalGold(value);
            }
        }
    }

    private void SpawnDualCurrencyDrops(PlayerStats killer)
    {
        GameObject pPrefab = personalGoldPrefab != null ? personalGoldPrefab : gold;
        GameObject sPrefab = sharedGoldPrefab != null ? sharedGoldPrefab : pPrefab;

        // 0. HAZİNE GOBLİNİ ALTIN YAĞMURU
        if (isTreasureGoblin)
        {
            UIManager.ShowTreasureReward();

            int gobSharedVal = 22 + (spawnedDifficultyLevel * 4);
            for (int i = 0; i < 10; i++)
            {
                Vector2 c = Random.insideUnitCircle * 2.4f;
                SpawnSingleGoldCoin(sPrefab, transform.position + new Vector3(c.x, 0.55f, c.y), GoldPickupType.SharedJackpotGold, gobSharedVal, null);
            }

            int gobPersonalVal = 16 + (spawnedDifficultyLevel * 3);
            for (int i = 0; i < 8; i++)
            {
                Vector2 c = Random.insideUnitCircle * 2.0f;
                SpawnSingleGoldCoin(pPrefab, transform.position + new Vector3(c.x, 0.45f, c.y), GoldPickupType.PersonalStoreGold, gobPersonalVal, killer);
            }
            return;
        }

        // 1. BOSS ÖDÜL YAĞMURU + KALICI RUH ÖDÜLÜ
        if (isBoss)
        {
            int earnedSouls = MetaProgressionManager.AwardBossKillSouls(bossWaveNumber);
            UIManager.ShowBossReward(earnedSouls);

            int bossSharedBurstCount = 6 + Mathf.Min(6, bossWaveNumber * 2);
            int perCoinSharedVal = 20 + Mathf.Min(30, spawnedDifficultyLevel);

            for (int i = 0; i < bossSharedBurstCount; i++)
            {
                Vector2 circle = Random.insideUnitCircle * 2.2f;
                Vector3 dropPos = transform.position + new Vector3(circle.x, 0.55f, circle.y);
                SpawnSingleGoldCoin(sPrefab, dropPos, GoldPickupType.SharedJackpotGold, perCoinSharedVal, null);
            }

            int bossPersonalBurstCount = 4 + Mathf.Min(3, bossWaveNumber);
            int perCoinPersonalVal = 14 + Mathf.Min(20, spawnedDifficultyLevel);

            for (int i = 0; i < bossPersonalBurstCount; i++)
            {
                PlayerStats coinOwner = killer;
                int playerCount = PlayerStats.ActivePlayers.Count;
                for (int j = 0; j < playerCount; j++)
                {
                    PlayerStats candidate = PlayerStats.ActivePlayers[(i + j) % playerCount];
                    if (!candidate || candidate.isDead) continue;
                    coinOwner = candidate;
                    break;
                }

                Vector2 circle = Random.insideUnitCircle * 1.8f;
                Vector3 dropPos = transform.position + new Vector3(circle.x, 0.45f, circle.y);
                SpawnSingleGoldCoin(pPrefab, dropPos, GoldPickupType.PersonalStoreGold, perCoinPersonalVal, coinOwner);
            }
            return;
        }

        // MULTIPLAYER SENKRONİZASYONU: Düşmanın NetId'sine göre deterministik zar atıyoruz ki
        // 4 oyuncunun ekranında da aynı düşmandan birebir aynı altınlar düşsün!
        int netId = NetworkManager.GetEnemyNetId(this);
        int deterministicSeed = netId > 0
            ? (netId * 73856093)
            : Mathf.RoundToInt((transform.position.x * 100f) + (transform.position.z * 1000f));

        float sharedRoll = Mathf.Abs(Mathf.Sin(deterministicSeed * 12.9898f) * 43758.5453f) % 1f;
        float personalRoll = Mathf.Abs(Mathf.Sin((deterministicSeed + 17) * 78.233f) * 43758.5453f) % 1f;

        // 2. ORTAK KASA (JACKPOT) ALTINI (Kim toplarsa toplasın 4 oyuncuda birden ortak kasayı artırır!)
        float killerLuck = killer != null ? Mathf.Max(0f, killer.luck) : 0f;
        float effectiveSharedChance = isElite ? 1.0f : Mathf.Clamp(sharedJackpotDropChance + (killerLuck * 0.003f), 0.80f, 0.98f);

        if (sharedRoll <= effectiveSharedChance)
        {
            int sharedEliteMult = isElite ? 3 : 1;
            int sharedVal = (baseSharedJackpotGoldDrop + Mathf.Min(18, spawnedDifficultyLevel)) * sharedEliteMult;
            Vector3 offsetPos = transform.position + new Vector3(0.35f, 0.45f, 0.35f);
            SpawnSingleGoldCoin(sPrefab, offsetPos, GoldPickupType.SharedJackpotGold, sharedVal, null);
        }

        // 3. KİŞİSEL MAĞAZA ALTINI (Sadece düşmanı öldüren oyuncuya [killer] aittir ve sadece onun kişisel altınını artırır!)
        bool shouldDropPersonalGold = isElite;
        if (!shouldDropPersonalGold)
        {
            int droughtCount = (killer != null && playerKillsWithoutPersonalGold.TryGetValue(killer, out int c)) ? c : 0;
            float effectivePersonalChance = Mathf.Clamp(personalGoldDropChance + (droughtCount * 0.18f), 0.45f, 0.90f);

            if (droughtCount >= (spawnedDifficultyLevel < 2 ? 1 : 2) || personalRoll <= effectivePersonalChance)
            {
                shouldDropPersonalGold = true;
            }
        }

        if (shouldDropPersonalGold)
        {
            if (killer != null) playerKillsWithoutPersonalGold[killer] = 0;

            int personalEliteMult = isElite ? 2 : 1;
            int personalVal = (basePersonalGoldDrop + 2 + Mathf.Min(13, spawnedDifficultyLevel)) * personalEliteMult;
            Vector3 personalPos = transform.position + new Vector3(-0.35f, 0.45f, -0.35f);

            // Sadece öldüren oyuncunun kendi ekranında (veya Singleplayer'da) kişisel altın objesi oluşur;
            // böylece arkadaşının ekranını senin kişisel altınların kirletmez ve sadece sende artar!
            if (killer == null || killer.isLocalPlayer || (GameSessionManager.Instance != null && !GameSessionManager.Instance.isMultiplayer))
            {
                SpawnSingleGoldCoin(pPrefab, personalPos, GoldPickupType.PersonalStoreGold, personalVal, killer);
            }
        }
        else if (killer != null)
        {
            int prev = playerKillsWithoutPersonalGold.TryGetValue(killer, out int c) ? c : 0;
            playerKillsWithoutPersonalGold[killer] = prev + 1;
        }
    }

    private void UpdateTarget()
    {
        currentTarget = null;
        currentTargetStats = null;

        if (!string.IsNullOrEmpty(ForcedTargetTag))
        {
            for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
            {
                PlayerStats p = PlayerStats.ActivePlayers[i];
                if (p != null && !p.IsIncapacitated && !p.isInSafeZone && p.CompareTag(ForcedTargetTag))
                {
                    currentTarget = p.transform;
                    currentTargetStats = p;
                    return;
                }
            }
        }

        float closestSqrDistance = Mathf.Infinity;
        Vector3 myPos = transform.position;

        for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
        {
            PlayerStats stats = PlayerStats.ActivePlayers[i];
            if (stats == null || stats.IsIncapacitated || stats.isInSafeZone)
                continue;

            float sqrDist = (stats.transform.position - myPos).sqrMagnitude;
            if (sqrDist < closestSqrDistance)
            {
                closestSqrDistance = sqrDist;
                currentTarget = stats.transform;
                currentTargetStats = stats;
            }
        }
    }

    private void WanderWhenNoTarget()
    {
        if (Time.time >= nextWanderChangeTime)
        {
            PickNewWanderDirection();
        }

        Vector3 moveDir = AvoidSafeZones(wanderDirection);
        wanderDirection = moveDir;

        float effectiveSpeed = moveSpeed * JackpotSpeed * PlayerStats.GetGlobalEnemySpeedMultiplier();
        Vector3 velocity = moveDir * effectiveSpeed;
        rb.linearVelocity = new Vector3(velocity.x, rb.linearVelocity.y, velocity.z);

        if (moveDir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 8f * Time.fixedDeltaTime);
        }
    }

    private void PickNewWanderDirection()
    {
        nextWanderChangeTime = Time.time + Random.Range(3f, 6f);
        Vector2 rand = Random.insideUnitCircle.normalized;
        if (rand.sqrMagnitude < 0.01f) rand = Vector2.up;
        wanderDirection = new Vector3(rand.x, 0f, rand.y);

        foreach (var zone in MarketSafeZone.ActiveZones)
        {
            if (zone == null) continue;
            Vector3 awayFromZone = transform.position - zone.transform.position;
            awayFromZone.y = 0f;
            if (awayFromZone.magnitude < Mathf.Max(zone.zoneSize.x, zone.zoneSize.z))
            {
                wanderDirection = awayFromZone.normalized;
                break;
            }
        }
    }

    private Vector3 AvoidSafeZones(Vector3 desiredDirection)
    {
        Vector3 nextPos = transform.position + desiredDirection * (moveSpeed * Time.fixedDeltaTime * 4f);

        foreach (var zone in MarketSafeZone.ActiveZones)
        {
            if (zone == null) continue;
            if (zone.IsPointInsideZone(nextPos, zone.enemyRepelMargin + 1f))
            {
                Vector3 away = transform.position - zone.transform.position;
                away.y = 0f;
                if (away.sqrMagnitude > 0.001f)
                {
                    return away.normalized;
                }
            }
        }
        return desiredDirection;
    }

    private void TryAttackTarget()
    {
        if (currentTarget == null || Time.time < nextAttackTime || isTreasureGoblin) return;

        Vector3 myPos = transform.position;
        Vector3 targetPos = currentTarget.position;

        // Yüksekliği (Y) ayrı, yatay mesafeyi (XZ) ayrı kontrol et ki rampa veya boy farkından vuruş kaçmasın!
        float verticalDiff = Mathf.Abs(targetPos.y - myPos.y);
        float maxAllowedHeightDiff = isBoss ? 5.5f : (isElite ? 3.2f : 2.5f);
        if (verticalDiff > maxAllowedHeightDiff) return;

        Vector2 flatMyPos = new Vector2(myPos.x, myPos.z);
        Vector2 flatTargetPos = new Vector2(targetPos.x, targetPos.z);
        float flatDist = Vector2.Distance(flatMyPos, flatTargetPos);

        // Düşmanın kendi scale/gövde genişliğini hesaba kat ki kendi collider'ı yüzünden menzil dışında kalmasın
        float scaleRadiusBonus = Mathf.Max(0f, (Mathf.Max(transform.localScale.x, transform.localScale.z) - 1f) * 0.85f);
        float minEffectiveRange = isBoss ? 3.8f : (isElite ? 2.35f : 1.95f);
        float effectiveAttackRange = Mathf.Max(attackRange + scaleRadiusBonus, minEffectiveRange);

        if (flatDist <= effectiveAttackRange)
        {
            PlayerStats targetStats = currentTargetStats != null ? currentTargetStats : currentTarget.GetComponentInParent<PlayerStats>();
            if (targetStats != null && !targetStats.IsIncapacitated && !targetStats.isInSafeZone)
            {
                float effectiveDamage = attackDamage * PlayerStats.GetGlobalEnemyDamageMultiplier();
                if (SpecialAttack != null && !targetStats.isLocalPlayer && NetworkManager.Instance != null &&
                    NetworkManager.Instance.isNetworkActive)
                    SpecialAttack.SendMelee(targetStats);
                else
                    targetStats.TakeDamage(effectiveDamage);
                nextAttackTime = Time.time + attackCooldown;
            }
        }
    }

    private bool isRepositioning = false;

    private Vector3 lastBossCheck;
    private int stationaryBossChecks;

    internal bool BossCannotReach(PlayerStats target)
    {
        var position = transform.position;
        bool stuck = (position - lastBossCheck).sqrMagnitude < 0.25f &&
            (position - target.transform.position).sqrMagnitude > attackRange * attackRange &&
            currentTargetStats == target && !target.isInSafeZone && !target.IsIncapacitated &&
            (SpecialAttack == null || !SpecialAttack.IsActive);
        lastBossCheck = position;
        stationaryBossChecks = stuck ? stationaryBossChecks + 1 : 0;
        if (stationaryBossChecks < 5) return false;
        stationaryBossChecks = 0;
        return (position - target.transform.position).sqrMagnitude > 9f * 9f ||
            (SpecialAttack != null && !SpecialAttack.HasAttackPath(target));
    }

    internal void RecoverFromBelowTerrain(Vector3 safe)
    {
        if (!isBoss || isDead || !rb) return;
        rb.linearVelocity = Vector3.zero;
        rb.position = safe;
        transform.position = safe;
        lastCheckedPos = lastBossCheck = safe;
        stationaryBossChecks = 0;
        stuckAgainstWallTimer = ledgeVaultTimer = currentVerticalClimbVel = 0f;
        wasClimbingWallLastTick = isBlockedByWallInFront = false;
        currentKnockbackVelocity = Vector3.zero;
        if (BodyInView()) SpawnDeathExplosionVFX();
    }

    public void SmoothRepositionTo(Vector3 newSafePos)
    {
        if (isDead || isBoss || isTreasureGoblin || isRepositioning || !gameObject.activeInHierarchy) return;
        if (Flight)
        {
            Flight.Reposition(newSafePos);
            return;
        }
        StartCoroutine(SmoothRepositionRoutine(newSafePos));
    }

    private System.Collections.IEnumerator SmoothRepositionRoutine(Vector3 newSafePos)
    {
        isRepositioning = true;
        Vector3 originalScale = transform.localScale;
        Vector3 startPos = transform.position;

        if (rb != null) rb.linearVelocity = Vector3.zero;
        SpawnDeathExplosionVFX(); // Eski yerinde hafif toz/duman bırakır

        // 1. AŞAMA: Eski yerinde 0.28 saniyede toprağa gömülerek küçül
        float t = 0f;
        while (t < 0.28f)
        {
            if (isDead) yield break;
            t += Time.deltaTime;
            float p = Mathf.SmoothStep(0f, 1f, t / 0.28f);
            transform.position = startPos + Vector3.down * (p * 1.1f);
            transform.localScale = Vector3.Lerp(originalScale, Vector3.zero, p);
            yield return null;
        }

        // 2. AŞAMA: Yeni güvenli noktaya (toprağın biraz altına) taşı ve duman çıkar
        transform.position = newSafePos + Vector3.down * 1.1f;
        lastCheckedPos = newSafePos;
        stuckAgainstWallTimer = 0f;
        wasClimbingWallLastTick = false;
        SpawnDeathExplosionVFX();

        // 3. AŞAMA: Yeni yerinde 0.35 saniyede topraktan yukarı doğru pürüzsüzce çık!
        t = 0f;
        while (t < 0.35f)
        {
            if (isDead) yield break;
            t += Time.deltaTime;
            float p = Mathf.SmoothStep(0f, 1f, t / 0.35f);
            transform.position = Vector3.Lerp(newSafePos + Vector3.down * 1.1f, newSafePos, p);
            transform.localScale = Vector3.Lerp(Vector3.zero, originalScale, p);
            yield return null;
        }

        transform.position = newSafePos;
        transform.localScale = originalScale;
        isRepositioning = false;
    }

    public void ApplyBurnEffect(float tickDamage, float duration, PlayerStats attacker)
    {
        if (isDead || isGoblinBurrowing) return;

        burnAttacker = attacker;
        // Aşırı güçlü olmaması için yanma hasarı üst üste sınırsız binmez, sadece süreyi yeniler
        burnDamagePerTick = Mathf.Max(burnDamagePerTick, Mathf.Max(2f, tickDamage));
        if (burnRemainingTime <= 0f)
        {
            burnTickTimer = 0.45f;
        }
        burnRemainingTime = Mathf.Max(burnRemainingTime, duration);
    }

    private void ProcessBurnTickDamage()
    {
        if (isDead || currentHealth <= 0f) return;

        float mitigation = CalculateMitigation();
        float finalBurnDmg = Mathf.Max(1f, burnDamagePerTick * (1f - mitigation));
        if (Flight && NetworkManager.Instance && NetworkManager.Instance.isNetworkActive)
        {
            NetworkManager.Instance.SendFlyingDamage(this, burnDamagePerTick, burnAttacker ? burnAttacker.playerSlotIndex : 0, false);
            return;
        }
        currentHealth -= finalBurnDmg;

        SpawnDamagePopup(Mathf.Max(1, Mathf.RoundToInt(finalBurnDmg)), false, true);

        if (currentHealth <= 0f)
        {
            currentHealth = 0f;
            if (burnAttacker != null) lastAttacker = burnAttacker;
            Die(true);
        }
    }
}