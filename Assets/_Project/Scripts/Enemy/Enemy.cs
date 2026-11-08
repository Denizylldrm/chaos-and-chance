using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Enemy : MonoBehaviour
{
    public static readonly List<Enemy> ActiveEnemies = new List<Enemy>();
    public static readonly List<Enemy> ActiveBosses = new List<Enemy>();

    // Her oyuncunun ardışık şahsi altınsız öldürme sayısını takip eden orantı koruyucu sayaç
    private static readonly Dictionary<PlayerStats, int> playerKillsWithoutPersonalGold = new Dictionary<PlayerStats, int>();

    [Header("Elit ve Boss Düşman Ayarları")]
    public bool isElite = false;
    public bool isBoss = false;
    [HideInInspector] public int bossWaveNumber = 1;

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

    [Header("Loot ve MegaBonk Tarzı Çift Altın (Ortak Kasa > Şahsi Altın) Ayarları")]
    [SerializeField] private GameObject gold;
    public GameObject damagePopUpPrefab;
    [Tooltip("Ortak Kasa (Jackpot) altınının düşme şansı (%85 - Şahsi altından daha çok düşer)")]
    [Range(0.10f, 1f)] public float sharedJackpotDropChance = 0.85f;
    [Tooltip("Ortak Kasa altınının başlangıç miktarı")]
    public int baseSharedJackpotGoldDrop = 12;

    [Tooltip("Şahsi Mağaza Altınının (MegaBonk XP karşılığı) düşme şansı (%55 - Ortak kasadan biraz daha az)")]
    [Range(0.10f, 1f)] public float personalGoldDropChance = 0.55f;
    [Tooltip("Şahsi Mağaza Altınının başlangıç miktarı")]
    public int basePersonalGoldDrop = 8;

    [Header("Target Player Tags")]
    [SerializeField] private string[] playerTags = { "Player1", "Player2", "Player3", "Player4" };

    public static string ForcedTargetTag = "";

    private Transform currentTarget;
    private PlayerStats currentTargetStats;
    private PlayerStats lastAttacker;
    private float nextTargetSearchTime = 0f;
    private Rigidbody rb;
    private bool isDead = false;
    private bool hasInitialized = false;
    private int spawnedDifficultyLevel = 0;

    private float accumulatedPopupDamage = 0f;
    private bool accumulatedCritFlag = false;
    private float nextPopupTime = 0f;

    private Vector3 wanderDirection = Vector3.forward;
    private float nextWanderChangeTime = 0f;

    [Header("Vuruş Hissiyatı (Hit Flash & Knockback)")]
    [SerializeField] private float hitFlashDuration = 0.08f;
    private Renderer[] cachedRenderers;
    private Color[] originalBaseColors;
    private MaterialPropertyBlock hitFlashPropBlock;
    private Coroutine hitFlashCoroutine;
    private Vector3 currentKnockbackVelocity = Vector3.zero;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        currentHealth = maxHealth;
        hasInitialized = true;

        // Hit Flash için tüm Renderer ve orijinal renkleri önbelleğe al
        cachedRenderers = GetComponentsInChildren<Renderer>(true);
        originalBaseColors = new Color[cachedRenderers.Length];
        for (int i = 0; i < cachedRenderers.Length; i++)
        {
            if (cachedRenderers[i] != null && cachedRenderers[i].sharedMaterial != null)
            {
                Material mat = cachedRenderers[i].sharedMaterial;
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

        PickNewWanderDirection();
    }

    private void OnEnable()
    {
        if (!ActiveEnemies.Contains(this))
            ActiveEnemies.Add(this);

        if (isBoss && !ActiveBosses.Contains(this))
            ActiveBosses.Add(this);
    }

    private void OnDisable()
    {
        ActiveEnemies.Remove(this);
        ActiveBosses.Remove(this);
        NetworkManager.UnregisterEnemy(this);
        ResetHitFlashVisuals();
        currentKnockbackVelocity = Vector3.zero;
    }

    public void RegisterAsBoss()
    {
        isBoss = true;
        isElite = true;
        if (!ActiveBosses.Contains(this))
            ActiveBosses.Add(this);
    }

    public void InitializeDifficulty(float extraHealth, float extraDamage, float extraArmor, float extraSpeed)
    {
        maxHealth = Mathf.Max(18f, maxHealth + extraHealth);
        currentHealth = maxHealth;
        attackDamage = Mathf.Max(6f, attackDamage + extraDamage);
        armor = Mathf.Max(0f, armor + extraArmor);
        moveSpeed = Mathf.Clamp(moveSpeed + extraSpeed, 2.6f, 8.8f);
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

        if (attackRange < 2.4f) attackRange = 2.4f;
        if (rb != null) rb.mass = Mathf.Max(rb.mass, 50f);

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
        if (isDead) return;

        // Geri itilme (Knockback) hızını sönümle
        if (currentKnockbackVelocity.sqrMagnitude > 0.01f)
        {
            currentKnockbackVelocity = Vector3.Lerp(currentKnockbackVelocity, Vector3.zero, 14f * Time.fixedDeltaTime);
        }
        else
        {
            currentKnockbackVelocity = Vector3.zero;
        }

        if (Time.time >= nextTargetSearchTime ||
            currentTarget == null ||
            (currentTargetStats != null && (currentTargetStats.IsIncapacitated || currentTargetStats.isInSafeZone)))
        {
            UpdateTarget();
            nextTargetSearchTime = Time.time + 0.15f;
        }

        if (currentTarget != null)
        {
            MoveTorwardsTarget();
            TryAttackTarget();
        }
        else
        {
            WanderWhenNoTarget();
        }
    }

    public void TakeDamage(float rawDamage, PlayerStats attacker = null, bool isCrit = false)
    {
        if (isDead) return;

        if (NetworkManager.Instance != null && NetworkManager.Instance.isNetworkActive)
        {
            int attackerSlot = attacker != null ? attacker.playerSlotIndex : 0;
            NetworkManager.Instance.BroadcastEnemyHitOrDeath(this, rawDamage, attackerSlot, isCrit);
        }

        ApplyNetworkDamage(rawDamage, attacker, isCrit);
    }

    public void ApplyNetworkDamage(float rawDamage, PlayerStats attacker = null, bool isCrit = false)
    {
        if (isDead) return;

        if (attacker != null)
            lastAttacker = attacker;

        float mitigation = CalculateMitigation();
        float finalDamage = rawDamage * (1f - mitigation);
        currentHealth -= finalDamage;

        // 1. MODERN HIT FLASH (0.08sn: Normal Hasar = Parlak Beyaz, Kritik Hasar = Parlak Kırmızı)
        TriggerHitFlash(isCrit);

        // 2. KAN PARTİKÜLÜ (Düşman hasar aldığında kırmızı kan sıçrar, kamera ASLA sallanmaz!)
        SpawnHitImpactVFX(isCrit);

        // 3. İSTATİSTİK TABANLI GERİ İTME (Sadece oyuncunun knockbackForce değeri > 0 ise iter)
        if (attacker != null && attacker.knockbackForce > 0.05f)
        {
            ApplyKnockbackFromAttacker(attacker.transform.position, attacker.knockbackForce, isCrit);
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
            Die();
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
            r.GetPropertyBlock(hitFlashPropBlock);
            Color orig = (originalBaseColors != null && i < originalBaseColors.Length) ? originalBaseColors[i] : Color.white;
            hitFlashPropBlock.SetColor("_BaseColor", orig);
            hitFlashPropBlock.SetColor("_Color", orig);
            hitFlashPropBlock.SetColor("_EmissionColor", Color.black);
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

        // Güvenli bölgeye doğru itilmesini engelle
        pushDir = AvoidSafeZones(pushDir);

        // Boss'lar %80, Elitler %45 dirençlidir; kritik vuruşlar %25 daha güçlü iter
        float resistance = isBoss ? 0.20f : (isElite ? 0.55f : 1.0f);
        float critBoost = isCrit ? 1.25f : 1.0f;
        float finalPushSpeed = Mathf.Clamp(force * resistance * critBoost, 0f, 18f);

        currentKnockbackVelocity = pushDir * finalPushSpeed;
    }

    private System.Collections.IEnumerator HitFlashRoutine(bool isCrit)
    {
        if (hitFlashPropBlock == null)
            hitFlashPropBlock = new MaterialPropertyBlock();

        // Kritik vuruşta parlak neon kırmızı, normal vuruşta parlak saf beyaz
        Color flashColor = isCrit
            ? new Color(1f, 0.12f, 0.12f, 1f)
            : new Color(1f, 1f, 1f, 1f);

        Color emissionFlash = isCrit
            ? new Color(2.2f, 0.15f, 0.15f, 1f)
            : new Color(1.6f, 1.6f, 1.6f, 1f);

        for (int i = 0; i < cachedRenderers.Length; i++)
        {
            Renderer r = cachedRenderers[i];
            if (r == null) continue;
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

    private void SpawnDamagePopup(int damageValue, bool isCrit = false)
    {
        if (damagePopUpPrefab == null || damageValue <= 0) return;

        Vector3 spawnPos = transform.position + Vector3.up * (isBoss ? 2.6f : 1.8f) + new Vector3(Random.Range(-0.3f, 0.3f), 0f, Random.Range(-0.3f, 0.3f));

        GameObject popupObj = ObjectPoolManager.Instance != null
            ? ObjectPoolManager.Instance.Spawn(damagePopUpPrefab, spawnPos, Quaternion.identity)
            : Instantiate(damagePopUpPrefab, spawnPos, Quaternion.identity);

        DamagePopUp popup = popupObj.GetComponent<DamagePopUp>();
        if (popup != null)
        {
            popup.Setup(damageValue, isCrit);
        }
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;
        ActiveEnemies.Remove(this);
        ActiveBosses.Remove(this);

        PlayerStats killer = lastAttacker != null ? lastAttacker : currentTargetStats;
        if (killer == null && PlayerStats.ActivePlayers.Count > 0)
            killer = PlayerStats.ActivePlayers[0];

        if (killer != null)
        {
            killer.RegisterKill();
        }

        // Düşman öldüğünde beyaz/gri duman ("Puf") efekti çıkar (Kamera sallanmaz!)
        SpawnDeathExplosionVFX();

        SpawnDualCurrencyDrops(killer);

        Destroy(transform.root.gameObject);
    }

    private static Material sharedVfxMaterial;

    private static Material GetOrCreateParticleMaterial()
    {
        if (sharedVfxMaterial != null) return sharedVfxMaterial;
        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        sharedVfxMaterial = new Material(sh);
        return sharedVfxMaterial;
    }

    // Düşman hasar aldığında çıkan KIRMIZI KAN partikülleri
    private void SpawnHitImpactVFX(bool isCrit)
    {
        Vector3 hitPos = transform.position + Vector3.up * (isBoss ? 1.6f : 1.05f) + Random.insideUnitSphere * 0.2f;
        GameObject vfxObj = new GameObject("VFX_BloodHitImpact");
        vfxObj.transform.position = hitPos;

        ParticleSystem ps = vfxObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.16f, 0.30f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(isCrit ? 4.8f : 3.4f, isCrit ? 8.2f : 6.0f);
        main.startSize = new ParticleSystem.MinMaxCurve(isCrit ? 0.13f : 0.09f, isCrit ? 0.22f : 0.15f);
        main.gravityModifier = 2.2f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        // Koyu ve parlak kan kırmızısı tonları
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.88f, 0.06f, 0.08f, 1f),
            new Color(0.48f, 0.02f, 0.03f, 1f)
        );

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, isCrit ? (short)15 : (short)9) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.15f;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var renderer = vfxObj.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = GetOrCreateParticleMaterial();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        ps.Play();
        Destroy(vfxObj, 0.45f);
    }

    // Düşman öldüğünde çıkan BEYAZ / AÇIK GRİ DUMAN ("PUF") efekti
    private void SpawnDeathExplosionVFX()
    {
        Vector3 centerPos = transform.position + Vector3.up * (isBoss ? 1.5f : 0.95f);
        GameObject deathVfxObj = new GameObject("VFX_EnemyDeathSmokePuff");
        deathVfxObj.transform.position = centerPos;

        float scaleMult = isBoss ? 2.2f : (isElite ? 1.45f : 1.0f);

        ParticleSystem ps = deathVfxObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.62f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f * scaleMult, 4.8f * scaleMult);
        main.startSize = new ParticleSystem.MinMaxCurve(0.26f * scaleMult, 0.52f * scaleMult);
        main.gravityModifier = -0.20f; // Duman hafifçe yukarı dağılarak puf diye kaybolur
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        // Beyaz ve açık gri duman renkleri
        Color smokeWhite = new Color(0.95f, 0.95f, 0.96f, 0.85f);
        Color smokeGrey = new Color(0.70f, 0.72f, 0.75f, 0.75f);
        main.startColor = new ParticleSystem.MinMaxGradient(smokeWhite, smokeGrey);

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        short burstCount = isBoss ? (short)40 : (isElite ? (short)26 : (short)18);
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, burstCount) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.35f * scaleMult;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.3f, 1.25f), new Keyframe(1f, 0f));
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        var renderer = deathVfxObj.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = GetOrCreateParticleMaterial();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        ps.Play();
        Destroy(deathVfxObj, 0.85f);
    }

    private void SpawnDualCurrencyDrops(PlayerStats killer)
    {
        // 1. BOSS ÖDÜL YAĞMURU (Ortak Kasa Altını > Şahsi Altın)
        if (isBoss)
        {
            int bossSharedBurstCount = 6 + (bossWaveNumber * 2);
            int perCoinSharedVal = Mathf.RoundToInt((28 + (spawnedDifficultyLevel * 4)) * (1f + (bossWaveNumber - 1) * 0.4f));

            for (int i = 0; i < bossSharedBurstCount; i++)
            {
                if (gold != null)
                {
                    Vector2 circle = Random.insideUnitCircle * 2.2f;
                    Vector3 dropPos = transform.position + new Vector3(circle.x, 0.35f, circle.y);
                    GameObject sObj = Instantiate(gold, dropPos, Quaternion.identity);
                    GoldPickup sPickup = sObj.GetComponentInChildren<GoldPickup>();
                    if (sPickup == null) sPickup = sObj.AddComponent<GoldPickup>();
                    sPickup.ConfigureDrop(GoldPickupType.SharedJackpotGold, perCoinSharedVal, null);
                }
                else if (GameManager.Instance != null)
                {
                    GameManager.Instance.AddSharedGold(perCoinSharedVal);
                }
            }

            int bossPersonalBurstCount = 4 + bossWaveNumber;
            int perCoinPersonalVal = Mathf.RoundToInt((18 + (spawnedDifficultyLevel * 3)) * (1f + (bossWaveNumber - 1) * 0.35f));

            for (int i = 0; i < bossPersonalBurstCount; i++)
            {
                PlayerStats coinOwner = killer;
                if (i % 2 == 1 && PlayerStats.ActivePlayers.Count > 1)
                {
                    PlayerStats candidate = PlayerStats.ActivePlayers[i % PlayerStats.ActivePlayers.Count];
                    if (candidate != null && !candidate.isDead) coinOwner = candidate;
                }

                if (gold != null)
                {
                    Vector2 circle = Random.insideUnitCircle * 1.8f;
                    Vector3 dropPos = transform.position + new Vector3(circle.x, 0.25f, circle.y);
                    GameObject pObj = Instantiate(gold, dropPos, Quaternion.identity);
                    GoldPickup pPickup = pObj.GetComponentInChildren<GoldPickup>();
                    if (pPickup == null) pPickup = pObj.AddComponent<GoldPickup>();
                    pPickup.ConfigureDrop(GoldPickupType.PersonalStoreGold, perCoinPersonalVal, coinOwner);
                }
                else if (coinOwner != null)
                {
                    coinOwner.AddPersonalGold(perCoinPersonalVal);
                }
            }
            return;
        }

        // 2. ORTAK KASA (JACKPOT) ALTINI — Daha Yüksek Oranda (%85+) ve Daha Yüksek Miktarda Düşer!
        float killerLuck = killer != null ? Mathf.Max(0f, killer.luck) : 0f;
        float effectiveSharedChance = isElite ? 1.0f : Mathf.Clamp(sharedJackpotDropChance + (killerLuck * 0.003f), 0.80f, 0.98f);

        if (Random.value <= effectiveSharedChance)
        {
            int sharedEliteMult = isElite ? 3 : 1;
            int sharedVal = (baseSharedJackpotGoldDrop + (spawnedDifficultyLevel * 3)) * sharedEliteMult;

            if (gold != null)
            {
                Vector3 offsetPos = transform.position + new Vector3(0.35f, 0.1f, 0.35f);
                GameObject sharedDropObj = Instantiate(gold, offsetPos, Quaternion.identity);
                GoldPickup sharedPickup = sharedDropObj.GetComponentInChildren<GoldPickup>();
                if (sharedPickup == null) sharedPickup = sharedDropObj.AddComponent<GoldPickup>();
                sharedPickup.ConfigureDrop(GoldPickupType.SharedJackpotGold, sharedVal, null);
            }
            else if (GameManager.Instance != null)
            {
                GameManager.Instance.AddSharedGold(sharedVal);
            }
        }

        // 3. ŞAHSİ MAĞAZA ALTINI (MegaBonk XP Karşılığı) — Ortak Kasadan Biraz Daha Az Oranda (%55) ve Doğru Orantılı Düşer!
        bool shouldDropPersonalGold = isElite;
        if (!shouldDropPersonalGold)
        {
            int droughtCount = (killer != null && playerKillsWithoutPersonalGold.TryGetValue(killer, out int c)) ? c : 0;
            float effectivePersonalChance = Mathf.Clamp(personalGoldDropChance + (droughtCount * 0.18f), 0.45f, 0.90f);

            // Üst üste 2 kez düşmediyse 3. düşmanda garanti düşer (Öldürme sayısıyla %100 doğru orantı sağlar)
            if (droughtCount >= 2 || Random.value <= effectivePersonalChance)
            {
                shouldDropPersonalGold = true;
            }
        }

        if (shouldDropPersonalGold)
        {
            if (killer != null) playerKillsWithoutPersonalGold[killer] = 0;

            int personalEliteMult = isElite ? 2 : 1;
            int personalVal = (basePersonalGoldDrop + (spawnedDifficultyLevel * 2)) * personalEliteMult;

            if (gold != null)
            {
                Vector3 personalPos = transform.position + new Vector3(-0.25f, 0.05f, -0.25f);
                GameObject personalDropObj = Instantiate(gold, personalPos, Quaternion.identity);
                GoldPickup personalPickup = personalDropObj.GetComponentInChildren<GoldPickup>();
                if (personalPickup == null) personalPickup = personalDropObj.AddComponent<GoldPickup>();
                personalPickup.ConfigureDrop(GoldPickupType.PersonalStoreGold, personalVal, killer);
            }
            else if (killer != null)
            {
                killer.AddPersonalGold(personalVal);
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
            // Yerde knockdown olan (IsIncapacitated) oyunculara ASLA hedef kilitlenmez ve gidilmez!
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

    private void MoveTorwardsTarget()
    {
        if (currentTarget == null) return;

        Vector3 direction = currentTarget.position - transform.position;
        direction.y = 0f;

        if (direction.magnitude <= attackRange * 0.7f && currentKnockbackVelocity.sqrMagnitude < 0.1f)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            return;
        }

        direction.Normalize();
        direction = AvoidSafeZones(direction);

        float effectiveSpeed = moveSpeed * PlayerStats.GetGlobalEnemySpeedMultiplier();
        Vector3 velocity = (direction * effectiveSpeed) + currentKnockbackVelocity;
        rb.linearVelocity = new Vector3(velocity.x, rb.linearVelocity.y, velocity.z);

        if (direction != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 10f * Time.fixedDeltaTime);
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

        float effectiveSpeed = moveSpeed * PlayerStats.GetGlobalEnemySpeedMultiplier();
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
        if (currentTarget == null || Time.time < nextAttackTime) return;

        float sqrDist = (currentTarget.position - transform.position).sqrMagnitude;
        if (sqrDist <= attackRange * attackRange)
        {
            PlayerStats targetStats = currentTargetStats != null ? currentTargetStats : currentTarget.GetComponentInParent<PlayerStats>();
            // Yerdeki oyuncuya asla saldırılmaz
            if (targetStats != null && !targetStats.IsIncapacitated && !targetStats.isInSafeZone)
            {
                float effectiveDamage = attackDamage * PlayerStats.GetGlobalEnemyDamageMultiplier();
                targetStats.TakeDamage(effectiveDamage);
                nextAttackTime = Time.time + attackCooldown;
            }
        }
    }
}