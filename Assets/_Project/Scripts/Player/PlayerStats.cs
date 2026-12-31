using System.Collections.Generic;
using UnityEngine;

public enum JackpotRarity
{
    Common,
    Rare,
    Epic,
    Legendary
}

public class PlayerStats : MonoBehaviour
{
    public static readonly List<PlayerStats> ActivePlayers = new List<PlayerStats>();

    [Header("Lobi ve Çok Oyunculu Kimliði (1-4 Oyuncu)")]
    public bool isLocalPlayer = true;
    public int playerSlotIndex = 0;
    public string assignedPlayerTag = "";
    public string playerDisplayName = "Player 1";
    public string characterDisplayName = "Savaþçý";
    public CharacterData assignedCharacterData;
    public int killCount = 0;
    public bool isDead = false;

    [Header("Co-op Knockdown (Yere Düþme) ve Canlandýrma (Revive) Sistemi")]
    public bool isKnockedDown = false;
    public float maxBleedoutTime = 30f;
    public float bleedoutTimer = 30f;
    public float reviveDuration = 5f;
    public float currentReviveProgress = 0f;
    public bool isBeingRevived = false;
    public int reviverSlotIndex = -1;
    public bool isStandingUp = false;

    public bool IsIncapacitated => isDead || isKnockedDown || isStandingUp;

    [Header("Kiþisel Maðaza Altýný (Her Oyuncunun Kendi Kasasý)")]
    public int personalGold = 0;
    [Tooltip("Maç boyunca toplanan toplam kiþisel altýn (Maðazada harcansa bile düþmez, maç sonu Ruh dönüþümünde kullanýlýr)")]
    public int totalMatchGoldEarned = 0;
    private float fractionalPersonalGold = 0f;

    [Header("Güvenli Market Alaný (Kiþisel Sayaç)")]
    [HideInInspector] public bool isInSafeZone = false;
    [HideInInspector] public float remainingSafeZoneTime = 120f;
    [HideInInspector] public bool safeZoneTimerInitialized = false;
    [HideInInspector] public float nextSafeZonePenaltyTime = 0f;

    [Header("Can ve Zýrh Ayarlarý")]
    public float maxHealth = 100f;
    public float currentHealth = 100f;
    public float armor = 0f;
    [SerializeField] private float armorConstantK = 100f;
    [SerializeField] private float damageMitigationPercent;

    [Header("Can Çalma, Þans ve Altýn Çarpaný")]
    public float lifeStealPercent = 0f;
    public float luck = 0f;
    public float goldGainMultiplier = 1f;
    public float bonusGoldMagnetRange = 0f;

    [Header("Kritik Vuruþ (Crit Chance & Crit Damage) Ayarlarý")]
    public float critChance = 0f;
    public float critDamageMultiplier = 1.5f;

    [Header("Hareket ve Havada Zýplama (Air Jump) Ayarlarý")]
    public float moveSpeed = 10f;
    public float jumpForce = 4f;
    public float jumpDistance = 8f;
    [HideInInspector] public float baseMoveSpeedRef = 10f;
    [HideInInspector] public float baseJumpForceRef = 4f;
    public int bonusAirJumps = 0;

    [Header("Silah, Cooldown ve Sekme (Ricochet) Çarpanlarý")]
    public float damageMultiplier = 1f;
    public float attackSpeedMultiplier = 1f;
    public float fireCooldownReduction = 0f;
    public int bonusProjectileCount = 0;
    public float projectileSizeMultiplier = 1f;
    public float projectileSpeedMultiplier = 1f;
    public int ricochetUpgradeCount = 0;
    [Tooltip("0 ise düþmanlarý geri itmez. Maðazadan geliþtirildikçe düþmanlarý geri savurur.")]
    public float knockbackForce = 0f;

    [Header("Katliam / Kombo Sayacý (Kill Streak)")]
    public int currentKillStreak = 0;
    public float killStreakResetTimer = 0f;
    public const float KILL_STREAK_TIMEOUT = 8.0f;

    [Header("Elit Düþman ve Risk/Ödül Çarpanlarý")]
    public float eliteDamageMultiplier = 1f;
    public float eliteSpawnBonusMultiplier = 0f;
    public float enemySpeedIncreaseBonus = 0f;
    public float enemyDamageIncreaseBonus = 0f;

    private readonly Dictionary<string, int> personalStoreUpgradeLevels = new Dictionary<string, int>();
    private readonly Dictionary<StoreUpgradeType, int> personalUpgradeTypeLevels = new Dictionary<StoreUpgradeType, int>();

    private static readonly string[] lobbyTags = { "Player1", "Player2", "Player3", "Player4" };
    private bool initializedExternally = false;
    private bool innatePassivesApplied = false;

    private void Awake()
    {
        if (!initializedExternally)
        {
            ApplySelectedCharacter();
            ApplyCharacterInnatePassives(true);
            currentHealth = maxHealth;
            AssignPlayerTag();
        }
        if (baseMoveSpeedRef <= 0.1f) baseMoveSpeedRef = Mathf.Max(1f, moveSpeed);
        if (baseJumpForceRef <= 0.1f) baseJumpForceRef = Mathf.Max(1f, jumpForce);
        if (critDamageMultiplier < 1f) critDamageMultiplier = 1.5f;
        DetectCharacterNameIfEmpty();
        UpdateMitigationDisplay();
    }

    private void OnEnable()
    {
        if (!ActivePlayers.Contains(this))
            ActivePlayers.Add(this);
    }

    private void OnDisable()
    {
        ActivePlayers.Remove(this);
    }

    private void OnValidate()
    {
        UpdateMitigationDisplay();
    }

    internal float EffectiveDamage => damageMultiplier * JackpotEffects.Factor(JackpotRewardType.BattleFury, 1.5f)
        * JackpotEffects.Factor(JackpotRewardType.Weakness, 0.5f);
    internal float EffectiveMoveSpeed => moveSpeed * JackpotEffects.Factor(JackpotRewardType.Adrenaline, 1.25f)
        * JackpotEffects.Factor(JackpotRewardType.HeavySteps, 0.75f);
    internal float EffectiveAttackSpeed => attackSpeedMultiplier * JackpotEffects.Factor(JackpotRewardType.Adrenaline, 1.25f)
        * JackpotEffects.Factor(JackpotRewardType.Sluggish, 0.7f);
    internal float EffectiveMagnetBonus => bonusGoldMagnetRange + (JackpotEffects.Active(JackpotRewardType.Magnetic) ? 6f : 0f);
    private float RecoveryFactor => JackpotEffects.Factor(JackpotRewardType.Drought, 0.5f);

    private void Update()
    {
        if (isLocalPlayer && !IsIncapacitated && JackpotEffects.Active(JackpotRewardType.LifeForce))
            HealMissingHealthOnly(maxHealth * 0.01f * Time.deltaTime * RecoveryFactor);

        if (isKnockedDown && !isDead)
        {
            if (!isBeingRevived)
            {
                bleedoutTimer -= Time.deltaTime;
                if (bleedoutTimer <= 0f)
                {
                    bleedoutTimer = 0f;
                    CompletePermanentDeath();
                }
            }
        }

        if (currentKillStreak > 0)
        {
            killStreakResetTimer -= Time.deltaTime;
            if (killStreakResetTimer <= 0f)
            {
                currentKillStreak = 0;
                killStreakResetTimer = 0f;
            }
        }
    }

    public void RegisterKill()
    {
        killCount++;
        currentKillStreak++;
        killStreakResetTimer = KILL_STREAK_TIMEOUT;

        if (isLocalPlayer)
        {
            UIManager.NotifyLocalKillStreak(currentKillStreak, GetKillStreakGoldBonusPercent());
        }
    }

    public int GetKillStreakGoldBonusPercent()
    {
        if (currentKillStreak >= 100) return 30;
        if (currentKillStreak >= 50) return 20;
        if (currentKillStreak >= 25) return 10;
        if (currentKillStreak >= 10) return 5;
        return 0;
    }

    public int GetTotalUpgradePurchasesCount()
    {
        int total = 0;
        foreach (var kvp in personalUpgradeTypeLevels)
        {
            total += kvp.Value;
        }
        return total;
    }

    public float RollDamageWithCrit(float rawBaseDamage, out bool isCrit)
    {
        isCrit = false;
        bool precision = JackpotEffects.Active(JackpotRewardType.Precision);
        float chance = critChance + (precision ? 20f : 0f);
        if (chance > 0f && Random.Range(0f, 100f) < Mathf.Min(100f, chance))
        {
            isCrit = true;
            return rawBaseDamage * Mathf.Max(1.1f, critDamageMultiplier + (precision ? 0.5f : 0f));
        }
        return rawBaseDamage;
    }

    public int GetPersonalUpgradeLevel(string storeKey)
    {
        if (string.IsNullOrEmpty(storeKey)) return 0;
        return personalStoreUpgradeLevels.TryGetValue(storeKey, out int lvl) ? lvl : 0;
    }

    public void SetPersonalUpgradeLevel(string storeKey, int level)
    {
        if (string.IsNullOrEmpty(storeKey)) return;
        personalStoreUpgradeLevels[storeKey] = Mathf.Max(0, level);
    }

    public int GetUpgradeTypeLevel(StoreUpgradeType type)
    {
        return personalUpgradeTypeLevels.TryGetValue(type, out int lvl) ? lvl : 0;
    }

    public void SetUpgradeTypeLevel(StoreUpgradeType type, int level)
    {
        personalUpgradeTypeLevels[type] = Mathf.Max(0, level);
    }

    public string GetResolvedCharacterName()
    {
        if (assignedCharacterData != null)
            return assignedCharacterData.GetLocalizedName();

        return LocalizeCharacterNameFromString(gameObject.name);
    }

    public static string LocalizeCharacterNameFromString(string rawName)
    {
        if (string.IsNullOrEmpty(rawName)) return LocalizationManager.Get("CHAR_DEFAULT_NAME");
        string lower = rawName.ToLowerInvariant();

        if (lower.Contains("magma") || lower.Contains("pyro") || lower.Contains("ates") || lower.Contains("ateþ"))
            return LocalizationManager.CurrentLanguage == "TR" ? "Magma Elçisi" : "Magma Envoy";
        if (lower.Contains("alien") || lower.Contains("uzay"))
            return LocalizationManager.Get("CHAR_ALIEN_NAME");
        if (lower.Contains("diver") || lower.Contains("dalgic") || lower.Contains("dalgýç"))
            return LocalizationManager.Get("CHAR_DIVER_NAME");
        if (lower.Contains("chimp") || lower.Contains("monkey") || lower.Contains("maymun") || lower.Contains("muz") || lower.Contains("fast"))
            return LocalizationManager.Get("CHAR_FAST_NAME");
        if (lower.Contains("archer") || lower.Contains("okcu") || lower.Contains("okçu") || lower.Contains("bow"))
            return LocalizationManager.Get("CHAR_ARCHER_NAME");
        if (lower.Contains("knight") || lower.Contains("sovalye") || lower.Contains("þövalye") || lower.Contains("tank"))
            return LocalizationManager.Get("CHAR_TANK_NAME");
        if (lower.Contains("magic") || lower.Contains("mage") || lower.Contains("buyucu") || lower.Contains("büyücü") || lower.Contains("wizard"))
            return LocalizationManager.Get("CHAR_MAGE_NAME");
        if (lower.Contains("soldier") || lower.Contains("asker"))
            return LocalizationManager.Get("CHAR_SOLDIER_NAME");
        if (lower.Contains("arch") || lower.Contains("arkeolog") || lower.Contains("arcaeolog"))
            return LocalizationManager.Get("CHAR_ARCH_NAME");

        return rawName.Replace("(Clone)", "").Trim();
    }

    private void DetectCharacterNameIfEmpty()
    {
        characterDisplayName = GetResolvedCharacterName();
    }

    public void UpdateMitigationDisplay()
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

    public int GetTotalRicochetBounces()
    {
        if (ricochetUpgradeCount <= 0) return 0;
        if (ricochetUpgradeCount == 1) return 1;
        if (ricochetUpgradeCount == 2) return 2;
        if (ricochetUpgradeCount == 3) return 4;
        return Mathf.Min(6, 4 + ((ricochetUpgradeCount - 3) * 2));
    }

    public static float GetGlobalEnemySpeedMultiplier()
    {
        float bonus = 0f;
        int living = 0;
        for (int i = 0; i < ActivePlayers.Count; i++)
        {
            PlayerStats p = ActivePlayers[i];
            if (p == null || p.isDead) continue;
            bonus += p.enemySpeedIncreaseBonus;
            living++;
        }
        return Mathf.Max(0.2f, 1f + bonus / Mathf.Max(1, living));
    }

    public static float GetGlobalEnemyDamageMultiplier()
    {
        float bonus = 0f;
        int living = 0;
        for (int i = 0; i < ActivePlayers.Count; i++)
        {
            PlayerStats p = ActivePlayers[i];
            if (p == null || p.isDead) continue;
            bonus += p.enemyDamageIncreaseBonus;
            living++;
        }
        return Mathf.Max(0.2f, 1f + bonus / Mathf.Max(1, living));
    }

    public static float GetGlobalEliteSpawnMultiplier()
    {
        float bonus = 0f;
        int living = 0;
        for (int i = 0; i < ActivePlayers.Count; i++)
        {
            PlayerStats p = ActivePlayers[i];
            if (p == null || p.isDead) continue;
            bonus += p.eliteSpawnBonusMultiplier;
            living++;
        }
        return Mathf.Max(1f, 1f + bonus / Mathf.Max(1, living));
    }

    public void InitializeForSlot(CharacterData data, int slotIndex, bool isLocal)
    {
        initializedExternally = true;
        playerSlotIndex = Mathf.Clamp(slotIndex, 0, 3);
        isLocalPlayer = isLocal;
        assignedCharacterData = data;

        // Awake sýrasýnda boþ çalýþmýþ olsa bile burada karakter verisiyle ZORUNLU sýfýrdan uygula!
        ApplyCharacterInnatePassives(true);

        playerDisplayName = GameSessionManager.Instance != null
            ? GameSessionManager.Instance.GetPlayerName(playerSlotIndex)
            : $"Player {playerSlotIndex + 1}";

        currentHealth = maxHealth;
        personalGold = 0;
        totalMatchGoldEarned = 0;
        fractionalPersonalGold = 0f;

        string targetTag = lobbyTags[playerSlotIndex];
        gameObject.tag = targetTag;
        assignedPlayerTag = targetTag;
        UpdateMitigationDisplay();
    }

    private void ApplySelectedCharacter()
    {
        if (GameSessionManager.Instance != null && GameSessionManager.Instance.selectedCharacter != null)
        {
            CharacterData data = GameSessionManager.Instance.selectedCharacter;
            assignedCharacterData = data;
            characterDisplayName = data.GetLocalizedName();
        }
    }

    private void AssignPlayerTag()
    {
        for (int i = 0; i < lobbyTags.Length; i++)
        {
            if (gameObject.tag == lobbyTags[i])
            {
                assignedPlayerTag = lobbyTags[i];
                playerSlotIndex = i;
                playerDisplayName = GameSessionManager.Instance != null
                    ? GameSessionManager.Instance.GetPlayerName(i)
                    : $"Player {i + 1}";
                return;
            }
        }

        for (int i = 0; i < lobbyTags.Length; i++)
        {
            string tagToCheck = lobbyTags[i];
            GameObject existing = GameObject.FindGameObjectWithTag(tagToCheck);
            if (existing == null || existing == gameObject)
            {
                gameObject.tag = tagToCheck;
                assignedPlayerTag = tagToCheck;
                playerSlotIndex = i;
                playerDisplayName = GameSessionManager.Instance != null
                    ? GameSessionManager.Instance.GetPlayerName(i)
                    : $"Player {i + 1}";
                return;
            }
        }
    }

    public void HealMissingHealthOnly(float healAmount)
    {
        if (isDead || healAmount <= 0f || currentHealth >= maxHealth) return;
        currentHealth = Mathf.Min(maxHealth, currentHealth + healAmount);
    }

    public void AddMaxHealthAndHeal(float extraHealthAmount)
    {
        if (isDead || extraHealthAmount <= 0f) return;
        maxHealth += extraHealthAmount;
        currentHealth = Mathf.Min(maxHealth, currentHealth + extraHealthAmount);
    }

    public void TakeDamage(float rawDamage)
    {
        if (IsIncapacitated || isInSafeZone) return;

        float mitigation = CalculateMitigation();
        float finalDamage = rawDamage * (1f - mitigation)
            * JackpotEffects.Factor(JackpotRewardType.IronSkin, 0.75f)
            * JackpotEffects.Factor(JackpotRewardType.Fragility, 1.35f);

        currentHealth -= finalDamage;

        SpawnPlayerBloodVFX();

        if (isLocalPlayer)
        {
            AudioManager.PlayPlayerHurt();
            CameraController.TriggerShake(0.18f, 0.11f);
            UIManager.TriggerDamageTakenFlash();
        }

        if (currentHealth <= 0f)
        {
            currentHealth = 0f;
            EnterKnockdownOrDie();
        }
    }

    private static ParticleSystem sharedPlayerBloodPS;

    private void SpawnPlayerBloodVFX()
    {
        if (sharedPlayerBloodPS == null)
        {
            GameObject bloodObj = new GameObject("Global_SharedPlayerBlood_VFX");
            sharedPlayerBloodPS = bloodObj.AddComponent<ParticleSystem>();

            var main = sharedPlayerBloodPS.main;
            main.loop = false;
            main.playOnAwake = false;
            main.maxParticles = 1000;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.32f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 6.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.18f);
            main.gravityModifier = 2.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.90f, 0.05f, 0.07f, 1f),
                new Color(0.50f, 0.02f, 0.03f, 1f)
            );

            var emission = sharedPlayerBloodPS.emission;
            emission.enabled = false;

            var shape = sharedPlayerBloodPS.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.18f;

            var sizeOverLifetime = sharedPlayerBloodPS.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var renderer = bloodObj.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            Shader sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            renderer.sharedMaterial = new Material(sh);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        Vector3 bloodPos = transform.position + Vector3.up * 1.15f + Random.insideUnitSphere * 0.15f;
        sharedPlayerBloodPS.transform.position = bloodPos;
        sharedPlayerBloodPS.Emit(12);
    }

    public void TakeSafeZonePenaltyDamage(float penaltyDamage)
    {
        if (IsIncapacitated) return;

        currentHealth -= penaltyDamage;
        if (currentHealth <= 0f)
        {
            currentHealth = 0f;
            EnterKnockdownOrDie();
        }
    }

    private void EnterKnockdownOrDie()
    {
        bool hasOtherStandingTeammate = false;
        for (int i = 0; i < ActivePlayers.Count; i++)
        {
            PlayerStats other = ActivePlayers[i];
            if (other != null && other != this && !other.isDead && !other.isKnockedDown)
            {
                hasOtherStandingTeammate = true;
                break;
            }
        }

        if (!hasOtherStandingTeammate)
        {
            for (int i = 0; i < ActivePlayers.Count; i++)
            {
                if (ActivePlayers[i] != null && ActivePlayers[i] != this && ActivePlayers[i].isKnockedDown)
                {
                    ActivePlayers[i].CompletePermanentDeath();
                }
            }
            CompletePermanentDeath();
            return;
        }

        isKnockedDown = true;
        isDead = false;
        bleedoutTimer = maxBleedoutTime;
        currentReviveProgress = 0f;
        isBeingRevived = false;
        reviverSlotIndex = -1;

        PlayerMovement pm = GetComponent<PlayerMovement>();
        if (pm != null) pm.PlayKnockdownAnimation();
    }

    public void CompletePermanentDeath()
    {
        if (isDead) return;
        isKnockedDown = false;
        isBeingRevived = false;
        isStandingUp = false;
        currentReviveProgress = 0f;
        bleedoutTimer = 0f;
        Die();
    }

    private void Die()
    {
        isDead = true;
        gameObject.tag = "Untagged";

        PlayerMovement pm = GetComponent<PlayerMovement>();
        if (pm != null) pm.PlayKnockdownAnimation();

        Debug.Log($"{assignedPlayerTag} tamamen öldü!");
    }

    public void RevivePlayer(float healthRatio = 0.50f)
    {
        isDead = false;
        isKnockedDown = false;
        isBeingRevived = false;
        reviverSlotIndex = -1;
        currentReviveProgress = 0f;
        bleedoutTimer = maxBleedoutTime;

        currentHealth = Mathf.Clamp(maxHealth * healthRatio, 1f, maxHealth);

        if (playerSlotIndex >= 0 && playerSlotIndex < lobbyTags.Length)
        {
            gameObject.tag = lobbyTags[playerSlotIndex];
            assignedPlayerTag = lobbyTags[playerSlotIndex];
        }

        PlayerMovement pm = GetComponent<PlayerMovement>();
        if (pm != null) pm.PlayStandUpAnimation();
    }

    public static int ReviveAllFallenPlayersFromJackpot(float healthRatio = 0.50f)
    {
        int revivedCount = 0;
        for (int i = 0; i < ActivePlayers.Count; i++)
        {
            PlayerStats p = ActivePlayers[i];
            if (p != null && (p.isDead || p.isKnockedDown))
            {
                p.RevivePlayer(healthRatio);
                if (NetworkManager.Instance != null)
                {
                    NetworkManager.Instance.BroadcastReviveComplete(p.playerSlotIndex);
                }
                revivedCount++;
            }
        }
        return revivedCount;
    }

    public void OnDealDamage(float damageDealt)
    {
        if (isDead || lifeStealPercent <= 0f || damageDealt <= 0f) return;

        float effectivePercent = Mathf.Min(0.25f, lifeStealPercent * 0.01f);
        float healAmount = damageDealt * effectivePercent * RecoveryFactor;

        if (healAmount > 0f && currentHealth < maxHealth)
        {
            currentHealth = Mathf.Min(maxHealth, currentHealth + healAmount);
        }
    }

    public JackpotRarity RollJackpotRarity()
    {
        float safeLuck = Mathf.Max(0f, luck);
        float legendaryWeight = 3f + (safeLuck * 0.6f);
        float epicWeight = 12f + (safeLuck * 1.4f);
        float rareWeight = 30f + (safeLuck * 2.0f);
        float commonWeight = Mathf.Max(15f, 55f - (safeLuck * 1.5f));

        float total = commonWeight + rareWeight + epicWeight + legendaryWeight;
        float roll = Random.Range(0f, total);

        if (roll < legendaryWeight) return JackpotRarity.Legendary;
        roll -= legendaryWeight;
        if (roll < epicWeight) return JackpotRarity.Epic;
        roll -= epicWeight;
        if (roll < rareWeight) return JackpotRarity.Rare;
        return JackpotRarity.Common;
    }

    public float GetEffectiveGoldMultiplier()
    {
        float streakBonus = 1f + (GetKillStreakGoldBonusPercent() * 0.01f);
        return Mathf.Max(0.1f, goldGainMultiplier) * streakBonus
            * JackpotEffects.Factor(JackpotRewardType.GoldRain, 2f)
            * JackpotEffects.Factor(JackpotRewardType.Poverty, 0.5f);
    }

    public void AddPersonalGold(int baseAmount)
    {
        if (baseAmount <= 0) return;

        float exactGold = baseAmount * GetEffectiveGoldMultiplier();
        fractionalPersonalGold += exactGold;
        int wholeGoldToAdd = Mathf.FloorToInt(fractionalPersonalGold + 0.0001f);

        if (wholeGoldToAdd > 0)
        {
            personalGold += wholeGoldToAdd;
            totalMatchGoldEarned += wholeGoldToAdd;
            fractionalPersonalGold -= wholeGoldToAdd;
        }
    }

    public bool TrySpendPersonalGold(int amount, string reason = "Maðaza Satýn Alýmý")
    {
        if (personalGold >= amount)
        {
            personalGold -= amount;
            Debug.Log($"[KÝÞÝSEL KASA - {playerDisplayName}] '{reason}' için {amount} kiþisel altýn harcandý! Kalan: {personalGold}");
            return true;
        }
        return false;
    }

    public void AddSharedJackpotGold(int baseAmount)
    {
        if (baseAmount <= 0) return;

        // Hem Singleplayer hem Multiplayer'da doðrudan Ortak Kasaya (sharedGold) eklenir!
        if (GameManager.Instance != null)
        {
            int finalGold = Mathf.Max(1, Mathf.RoundToInt(baseAmount * GetEffectiveGoldMultiplier()));
            GameManager.Instance.AddSharedGold(finalGold);
        }
    }

    public void AddGold(int amount)
    {
        AddPersonalGold(amount);
    }

    public void ApplyCharacterInnatePassives(bool forceReapply = false)
    {
        if (innatePassivesApplied && !forceReapply) return;
        innatePassivesApplied = true;

        armor = 0f;
        lifeStealPercent = 0f;
        luck = 0f;
        goldGainMultiplier = 1f;
        bonusGoldMagnetRange = 0f;
        critChance = 0f;
        critDamageMultiplier = 1.5f;
        bonusAirJumps = 0;
        damageMultiplier = assignedCharacterData != null ? assignedCharacterData.baseDamageMultiplier : 1f;
        attackSpeedMultiplier = 1f;
        projectileSizeMultiplier = 1f;
        projectileSpeedMultiplier = 1f;
        ricochetUpgradeCount = 0;
        knockbackForce = 0f;
        eliteDamageMultiplier = 1f;

        maxHealth = assignedCharacterData != null ? assignedCharacterData.baseMaxHealth : 100f;
        moveSpeed = assignedCharacterData != null ? assignedCharacterData.baseMoveSpeed : 10f;
        jumpForce = assignedCharacterData != null ? assignedCharacterData.baseJumpForce : 4f;
        jumpDistance = assignedCharacterData != null ? assignedCharacterData.baseJumpDistance : 8f;

        string check = gameObject.name.ToLowerInvariant();
        if (assignedCharacterData != null)
        {
            check += " " + assignedCharacterData.name.ToLowerInvariant() + " " + assignedCharacterData.characterName.ToLowerInvariant();
            characterDisplayName = assignedCharacterData.GetLocalizedName();
        }

        if (check.Contains("magma") || check.Contains("pyro") || check.Contains("ates") || check.Contains("ateþ"))
        {
            maxHealth = 105f;
            moveSpeed = 10.6f;
            damageMultiplier = 1.10f; 
            critChance += 10f;
            knockbackForce += 1.5f;
        }

        else if (check.Contains("alien") || check.Contains("uzay"))
        {
            maxHealth = 115f;
            moveSpeed = 11.0f;
            damageMultiplier = 1.15f;
            projectileSizeMultiplier += 0.0f; 
            eliteDamageMultiplier += 0.25f;
            knockbackForce += 2.0f;
        }
        else if (check.Contains("archer") || check.Contains("okcu") || check.Contains("okçu") || check.Contains("bow"))
        {
            maxHealth = 90f;
            moveSpeed = 11.2f;
            critChance += 20f;
            critDamageMultiplier = 1.75f;
            ricochetUpgradeCount += 1;
            projectileSpeedMultiplier += 0.20f;
        }
        else if (check.Contains("chimp") || check.Contains("monkey") || check.Contains("maymun") || check.Contains("muz") || check.Contains("fast"))
        {
            maxHealth = 95f;
            moveSpeed = 13.5f;
            jumpForce = 5.2f;
            jumpDistance = 10.5f;
            bonusAirJumps += 1;
            attackSpeedMultiplier += 0.15f;
        }
        else if (check.Contains("knight") || check.Contains("sovalye") || check.Contains("þövalye") || check.Contains("tank"))
        {
            maxHealth = 160f;
            moveSpeed = 9.2f;
            armor += 35f;
            lifeStealPercent += 4f;
            damageMultiplier = 1.15f;
            knockbackForce += 2.5f;
        }
        else if (check.Contains("diver") || check.Contains("dalgic") || check.Contains("dalgýç"))
        {
            maxHealth = 130f;
            moveSpeed = 9.5f;
            armor += 20f;
            eliteDamageMultiplier += 0.30f;
            projectileSizeMultiplier += 0.25f;
            knockbackForce += 1.5f;
        }
        else if (check.Contains("magic") || check.Contains("mage") || check.Contains("buyucu") || check.Contains("büyücü") || check.Contains("wizard"))
        {
            maxHealth = 85f;
            moveSpeed = 10.2f;
            damageMultiplier = 1.15f;
            ricochetUpgradeCount += 1;
            projectileSizeMultiplier += 0.15f;
        }
        else if (check.Contains("soldier") || check.Contains("asker"))
        {
            maxHealth = 110f;
            moveSpeed = 10.0f;
            damageMultiplier = 1.20f;
            critChance += 15f;
            critDamageMultiplier = 2.0f;
        }
        else if (check.Contains("arch") || check.Contains("arkeolog") || check.Contains("arcaeolog"))
        {
            maxHealth = 105f;
            moveSpeed = 10.5f;
            goldGainMultiplier += 0.30f;
            bonusGoldMagnetRange += 4f;
            luck += 15f;
        }

        baseMoveSpeedRef = Mathf.Max(1f, moveSpeed);
        baseJumpForceRef = Mathf.Max(1f, jumpForce);

        string stableId = assignedCharacterData != null
            ? MetaProgressionManager.GetCharacterStableId(assignedCharacterData)
            : MetaProgressionManager.ResolveStableIdFromString(check);

        int masteryLvl = MetaProgressionManager.GetCharacterLevelById(stableId);
        if (masteryLvl > 0)
        {
            maxHealth = Mathf.Round(maxHealth * (1f + (masteryLvl * 0.04f)));
            moveSpeed += masteryLvl * 0.15f;
            jumpForce += masteryLvl * 0.08f;
            damageMultiplier += masteryLvl * 0.04f;
            armor += masteryLvl * 2f;
            critChance = Mathf.Min(100f, critChance + (masteryLvl * 1f));
        }

        currentHealth = maxHealth;
        UpdateMitigationDisplay();
    }
}