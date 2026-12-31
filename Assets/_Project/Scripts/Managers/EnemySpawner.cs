using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class SpawnableEnemy
{
    public GameObject enemyPrefab;
    public float spawnWeight = 100f;
    public float unlockTime = 0f;
    public bool isEliteEnemy = false;
}

public class EnemySpawner : MonoBehaviour
{
    [Header("Dalga (Wave) ve Yoðunluk Denge Ayarlarý")]
    public SpawnableEnemy[] enemyTypes;
    public float spawnRadius = 26f;
    public bool scaleWithPlayerCount = true;

    [Header("10 Dakikada Bir Boss Sistemi (Sýralý & Döngüsel)")]
    [Tooltip("Sýrasýyla 10. dk, 20. dk, 30. dk... çýkacak Boss prefablarý. Liste bittiðinde baþa döner (Örn: 40. dk'da 1. Boss çok daha güçlü olarak tekrar gelir).")]
    public GameObject[] bossPrefabs;
    [Tooltip("Kaç saniyede bir Boss doðsun? (600 saniye = 10 Dakika)")]
    public float bossSpawnInterval = 600f;
    [Tooltip("Boss'un baþlangýç baz caný (Oyuncu gücüne ve dakikaya göre otomatik katlanýr)")]
    public float baseBossHealth = 2200f;
    public float baseBossDamage = 32f;
    public float baseBossArmor = 22f;
    public float baseBossSpeed = 4.3f;

    [Header("MegaBonk Tarzý Doðma Hýzý ve Sürü Sýnýrý")]
    public float baseSpawnInterval = 3.2f;
    public int baseMaxActiveEnemies = 8;
    public int extraMaxEnemiesPerLevel = 3;

    [Header("Zorluk Çarpanlarý (Zamana ve Kasýlmaya Göre)")]
    public float timePerDifficultyLevel = 35f;
    public float bonusHealthPerLevel = 14f;
    public float bonusDamagePerLevel = 2.8f;
    public float bonusArmorPerLevel = 1.8f;
    public float bonusSpeedPerLevel = 0.14f;

    private float timer = 0f;
    private float spawnTimer = 0f;
    private int currentDifficultyLevel = 0;
    private int alivePlayerCount = 1;

    // Kaçýncý 10 dakikalýk Boss dalgasýnda olduðumuzu takip eder (1 = 10.dk, 2 = 20.dk, 3 = 30.dk, 4 = 40.dk...)
    private int nextBossWaveToSpawn = 1;

    [Header("Hazine Goblini (Altýn Hýrsýzý) & Kalkanlý Tank Ayarlarý")]
    [Tooltip("Kaç saniyede bir haritada kaçan Altýn Hazine Goblini doðsun? (240sn = 4 Dakika)")]
    public float treasureGoblinSpawnInterval = 240f;
    private float nextGoblinSpawnTime = 160f; // Ýlk altýn iskelet en erken 2 dk 40 sn sonra çýkar
    [Range(0f, 1f)] public float eliteShieldedTankChance = 0.25f;

    private void Awake()
    {
        if (baseSpawnInterval > 4.0f || baseSpawnInterval < 1.5f) baseSpawnInterval = 3.2f;
        if (timePerDifficultyLevel < 25f) timePerDifficultyLevel = 35f;

         if (bossSpawnInterval < 60f || Mathf.Approximately(bossSpawnInterval, 600f))
        {
            bossSpawnInterval = 300f;
        }

        EnsureProportionalEnemyProgressionSetup();
        if (enemyTypes == null || enemyTypes.Length == 0) return;
        var list = new List<SpawnableEnemy>(enemyTypes);
        foreach (var kind in System.Enum.GetValues(typeof(FlyingEnemy.Species)))
        {
            var prefab = Resources.Load<GameObject>("Flying/" + kind);
            if (!prefab) continue;
            int tier = (int)kind + 1;
            list.Add(new SpawnableEnemy
            {
                enemyPrefab = prefab,
                spawnWeight = tier == 1 ? 22f : tier == 2 ? 12f : 9f,
                unlockTime = tier * timePerDifficultyLevel + (tier >= 3 ? 15f : 0f)
            });
        }
        enemyTypes = list.ToArray();
    }

    private float nextFarEnemyCheckTime = 0f;

    private void Update()
    {
        if (NetworkManager.Instance != null && NetworkManager.Instance.isNetworkActive && !NetworkManager.Instance.isRoomHost) return;

        timer = GameManager.Instance != null ? GameManager.Instance.survivalTime : (timer + Time.deltaTime);
        currentDifficultyLevel = Mathf.FloorToInt(timer / timePerDifficultyLevel);

        if (scaleWithPlayerCount) CountAlivePlayers();

        // YENÝ: Saniyede 1 kez tüm oyunculardan çok uzakta (82m+) kalmýþ düþmanlarý kontrol et ve pürüzsüzce yakýna taþý!
        if (Time.time >= nextFarEnemyCheckTime)
        {
            nextFarEnemyCheckTime = Time.time + 1.0f;
            RelocateFarBehindEnemies();
        }

        // 10 DAKÝKADA BÝR (600sn, 1200sn, 1800sn, 2400sn...) BOSS KONTROLÜ
        if (timer >= nextBossWaveToSpawn * bossSpawnInterval)
        {
            int waveToSpawn = nextBossWaveToSpawn;
            nextBossWaveToSpawn++;
            TrySpawnCycleBoss(waveToSpawn);
        }

        if (timer >= nextGoblinSpawnTime)
        {
            nextGoblinSpawnTime = timer + Random.Range(treasureGoblinSpawnInterval * 0.85f, treasureGoblinSpawnInterval * 1.2f);
            SpawnTreasureGoblin();
        }

        int soloLimit = Mathf.Min(64, baseMaxActiveEnemies + currentDifficultyLevel * extraMaxEnemiesPerLevel);
        int maxAllowedEnemies = Mathf.Min(120, Mathf.RoundToInt(soloLimit * (1f + (alivePlayerCount - 1) * 0.55f)));
        if (Enemy.ActiveEnemies.Count >= maxAllowedEnemies)
        {
            return;
        }

        float timeProgressionPace = 1f + (currentDifficultyLevel * 0.16f) + (Mathf.Pow(currentDifficultyLevel, 1.35f) * 0.04f);
        float currentSpawnInterval = baseSpawnInterval / timeProgressionPace;
        if (JackpotEffects.Active(JackpotRewardType.Invasion)) currentSpawnInterval /= 1.4f;
        if (scaleWithPlayerCount && alivePlayerCount > 1)
        {
            currentSpawnInterval /= (1f + ((alivePlayerCount - 1) * 0.65f));
        }

        float minIntervalLimit = timer < 45f ? 2.8f : (timer < 120f ? 1.6f : 0.6f);
        currentSpawnInterval = Mathf.Max(minIntervalLimit, currentSpawnInterval);

        spawnTimer += Time.deltaTime;
        if (spawnTimer >= currentSpawnInterval)
        {
            SpawnEnemy();
            spawnTimer = 0f;
        }
    }

    private void RelocateFarBehindEnemies()
    {
        if (Enemy.ActiveEnemies.Count == 0 || PlayerStats.ActivePlayers.Count == 0) return;

        const float MAX_ALLOWED_DISTANCE_SQR = 82f * 82f; // 82 metreden uzaktaysa taþý
        int relocatedThisTick = 0;

        for (int i = 0; i < Enemy.ActiveEnemies.Count; i++)
        {
            Enemy e = Enemy.ActiveEnemies[i];
            if (e == null || e.isTreasureGoblin) continue;

            // Yaþayan herhangi bir oyuncuya 82 metreden yakýn mý kontrol et
            float closestPlayerSqr = float.MaxValue;
            PlayerStats anchorPlayer = null;

            for (int p = 0; p < PlayerStats.ActivePlayers.Count; p++)
            {
                PlayerStats pl = PlayerStats.ActivePlayers[p];
                if (pl == null || pl.isDead) continue;

                float dSqr = (pl.transform.position - e.transform.position).sqrMagnitude;
                if (dSqr < closestPlayerSqr)
                {
                    closestPlayerSqr = dSqr;
                    anchorPlayer = pl;
                }
            }

            if (e.isBoss)
            {
                if (anchorPlayer) RecoverBuriedBoss(e, anchorPlayer);
                continue;
            }

            if (anchorPlayer != null && closestPlayerSqr > MAX_ALLOWED_DISTANCE_SQR)
            {
                Vector3 newSafePos = FindSafeSpawnPosition(anchorPlayer.transform.position);
                e.SmoothRepositionTo(newSafePos);
                relocatedThisTick++;

                // Ayný anda tek seferde en fazla 3 düþman yer deðiþtirsin ki sürü akýþý doðal kalsýn
                if (relocatedThisTick >= 3) break;
            }
        }
    }

    [ContextMenu("Test Ýçin Þimdi Sýradaki Boss'u Doður (Play Modunda)")]
    public void DebugSpawnNextBossNow()
    {
        if (!Application.isPlaying) return;
        CountAlivePlayers();
        int wave = nextBossWaveToSpawn;
        nextBossWaveToSpawn++;
        TrySpawnCycleBoss(wave);
    }

    // Sýralý ve döngüsel Boss seçimi: 1.dk10 -> Index 0, 2.dk20 -> Index 1, 3.dk30 -> Index 2, 4.dk40 -> Index 0 (Güçlenmiþ!)
    private void TrySpawnCycleBoss(int bossWaveNumber)
    {
        if (bossPrefabs == null || bossPrefabs.Length == 0)
        {
            // Henüz Boss prefabý eklenmediyse hiçbir hata vermeden güvenle geç
            return;
        }

        int cycleIndex = (bossWaveNumber - 1) % bossPrefabs.Length;
        GameObject selectedBossPrefab = bossPrefabs[cycleIndex];

        // Eðer o slottaki prefab boþ býrakýldýysa dizideki ilk dolu boss prefabýný bul
        if (selectedBossPrefab == null)
        {
            for (int i = 0; i < bossPrefabs.Length; i++)
            {
                if (bossPrefabs[i] != null)
                {
                    selectedBossPrefab = bossPrefabs[i];
                    cycleIndex = i;
                    break;
                }
            }
        }

        if (selectedBossPrefab == null) return;

        Vector3 centerPos = GetSpawnCenterPosition();
        Vector3 spawnPos = FindSafeSpawnPosition(centerPos, true, true);
        if (!float.IsFinite(spawnPos.y)) spawnPos = FindSafeSpawnPosition(centerPos, false, true);

        Enemy prefabEnemyComp = selectedBossPrefab.GetComponentInChildren<Enemy>();
        ComputeBossStatsForWave(
            prefabEnemyComp,
            bossWaveNumber,
            currentDifficultyLevel,
            out float bossMaxHp,
            out float bossDmg,
            out float bossArmor,
            out float bossSpd
        );

        GameObject bossObj = Instantiate(selectedBossPrefab, spawnPos, Quaternion.identity);
        Enemy bossScript = bossObj.GetComponentInChildren<Enemy>();
        if (bossScript == null) bossScript = bossObj.AddComponent<Enemy>();

        bossScript.SetDifficultyLevelContext(currentDifficultyLevel);
        bossScript.InitializeBossStats(bossWaveNumber, bossMaxHp, bossDmg, bossArmor, bossSpd);

        int netId = NetworkManager.RegisterSpawnedEnemy(bossScript);
        if (NetworkManager.Instance != null && NetworkManager.Instance.isNetworkActive && NetworkManager.Instance.isRoomHost)
        {
            NetworkManager.Instance.BroadcastBossSpawn(
                netId,
                cycleIndex,
                spawnPos,
                bossWaveNumber,
                currentDifficultyLevel,
                bossMaxHp,
                bossDmg,
                bossArmor,
                bossSpd
            );
        }

        Debug.Log($"[BOSS SPAWN] {bossWaveNumber}. Boss Dalgasý (Prefab Index: {cycleIndex}) doðdu! Can: {bossMaxHp:F0} | Hasar: {bossDmg:F0} | Zýrh: {bossArmor:F0}");

    }

    public void SpawnNetworkBossFromHost(int netEnemyId, int bossPrefabIndex, Vector3 spawnPos, int bossWaveNumber, int diffLevel, float maxHp, float dmg, float armor, float spd)
    {
        if (bossPrefabs == null || bossPrefabs.Length == 0) return;
        int safeIdx = Mathf.Clamp(bossPrefabIndex, 0, bossPrefabs.Length - 1);
        GameObject prefab = bossPrefabs[safeIdx];
        if (prefab == null) return;

        GameObject bossObj = Instantiate(prefab, spawnPos, Quaternion.identity);
        Enemy bossScript = bossObj.GetComponentInChildren<Enemy>();
        if (bossScript == null) bossScript = bossObj.AddComponent<Enemy>();

        bossScript.SetDifficultyLevelContext(diffLevel);
        bossScript.InitializeBossStats(bossWaveNumber, maxHp, dmg, armor, spd);

        NetworkManager.RegisterSpawnedEnemy(bossScript, netEnemyId);
    }

    // Boss stats depend on the selected prefab, wave, elapsed difficulty and party size.
    private void ComputeBossStatsForWave(Enemy bossPrefabScript, int bossWaveNumber, int diffLevel, out float finalHp, out float finalDmg, out float finalArmor, out float finalSpd)
    {
        float rawBaseHp = (bossPrefabScript != null && bossPrefabScript.maxHealth > 200f) ? bossPrefabScript.maxHealth : baseBossHealth;
        float rawBaseDmg = (bossPrefabScript != null && bossPrefabScript.attackDamage > 20f) ? bossPrefabScript.attackDamage : baseBossDamage;
        float rawBaseArmor = (bossPrefabScript != null && bossPrefabScript.armor > 5f) ? bossPrefabScript.armor : baseBossArmor;

        int effectiveDiff = Mathf.Max(0, diffLevel);
        float waveMultiplier = 1f + (bossWaveNumber - 1) * 1.15f;
        float timeMultiplier = 1f + effectiveDiff * 0.035f;
        float partyMultiplier = scaleWithPlayerCount ? 1f + (alivePlayerCount - 1) * 0.80f : 1f;
        finalHp = Mathf.Round(rawBaseHp * 1.3f * waveMultiplier * timeMultiplier * partyMultiplier);

        finalDmg = Mathf.Round(rawBaseDmg * (1f + (bossWaveNumber - 1) * 0.22f + effectiveDiff * 0.012f));
        finalArmor = Mathf.Round(rawBaseArmor + (bossWaveNumber - 1) * 6f + effectiveDiff * 0.45f);
        finalSpd = Mathf.Clamp(baseBossSpeed + ((bossWaveNumber - 1) * 0.35f), 4.0f, 7.8f);
    }

    private void ComputeScaledEnemyBonuses(Enemy enemyPrefabScript, int diffLevel, out float extraHp, out float extraDmg, out float extraArmor, out float extraSpd)
    {
        float baseHp = enemyPrefabScript != null ? enemyPrefabScript.maxHealth : 50f;
        float baseDmg = enemyPrefabScript != null ? enemyPrefabScript.attackDamage : 15f;

        // Düþmanýn listedeki sýrasýna (Tier) göre ekstra kademe gücü (Sonradan açýlan düþmanlar orantýlý daha güçlü doðar)
        int tierIndex = enemyPrefabScript && enemyPrefabScript.Flight
            ? (int)enemyPrefabScript.Flight.Type + 1 : GetEnemyTierIndex(enemyPrefabScript);
        float tierHpMultiplier = 1f + (tierIndex * 0.07f);
        float tierDmgMultiplier = 1f + (tierIndex * 0.045f);
        float tierArmorBonus = tierIndex * 1.5f;

        float earlyOnboardingT = Mathf.Clamp01(timer / 90f);
        float earlyHpRatio = Mathf.Lerp(0.70f, 1.0f, earlyOnboardingT);
        float earlyDmgRatio = Mathf.Lerp(0.55f, 1.0f, earlyOnboardingT);
        float earlySpeedOffset = Mathf.Lerp(-0.55f, 0f, earlyOnboardingT);

        float targetHpMultiplier = earlyHpRatio * (1f + diffLevel * 0.16f) * tierHpMultiplier;
        float targetTotalHp = baseHp * targetHpMultiplier;
        extraHp = targetTotalHp - baseHp;

        float targetDmgMultiplier = earlyDmgRatio * (1f + diffLevel * 0.055f) * tierDmgMultiplier;
        float targetTotalDmg = baseDmg * targetDmgMultiplier;
        extraDmg = targetTotalDmg - baseDmg;

        extraArmor = Mathf.Max(0, diffLevel - 1) * bonusArmorPerLevel * 0.55f + tierArmorBonus;
        extraSpd = earlySpeedOffset + Mathf.Min(2.2f, diffLevel * bonusSpeedPerLevel * 0.45f) + Mathf.Min(0.6f, tierIndex * 0.08f);
    }

    private bool IsSpawnableElite(SpawnableEnemy et)
    {
        if (et.enemyPrefab && et.enemyPrefab.TryGetComponent<FlyingEnemy>(out _)) return false;
        if (et.isEliteEnemy) return true;
        if (et.spawnWeight < 50f) return true;
        if (et.enemyPrefab != null)
        {
            Enemy e = et.enemyPrefab.GetComponentInChildren<Enemy>();
            if (e != null && e.isElite) return true;
        }
        return false;
    }

    private float GetEffectiveSpawnWeight(SpawnableEnemy et)
    {
        if (et == null || et.enemyPrefab == null) return 0f;

        float timeSinceUnlock = timer - et.unlockTime;
        if (timeSinceUnlock < 0f) return 0f;

        // 1. Seviye Kilidi: Düþmanýn açýlma süresi hangi zorluk seviyesine denk geliyorsa o seviyeden önce çýkmasýn
        int requiredLevel = Mathf.FloorToInt(et.unlockTime / Mathf.Max(10f, timePerDifficultyLevel));
        if (currentDifficultyLevel < requiredLevel) return 0f;

        float weight = et.spawnWeight;
        if (et.enemyPrefab.TryGetComponent<FlyingEnemy>(out var candidate))
        {
            int flying = 0, same = 0;
            foreach (var e in Enemy.ActiveEnemies)
            {
                if (!e || !e.Flight) continue;
                flying++;
                if (e.Flight.Type == candidate.Type) same++;
            }
            if (flying >= Mathf.Clamp(Enemy.ActiveEnemies.Count / 6, 2, 6) ||
                same >= (candidate.Type == FlyingEnemy.Species.Bat ? 3 : 1)) return 0f;
        }

        // 2. Yumuþak Giriþ (Smooth Ramp-In): Yeni açýlan düþman bir anda %100 aðýrlýkla haritayý basmasýn,
        // açýldýktan sonraki 45 saniye içinde %20'den %100 aðýrlýða pürüzsüzce yükselsin!
        float rampInFactor = (et.unlockTime <= 0.1f)
            ? 1f
            : Mathf.SmoothStep(0.20f, 1.0f, Mathf.Clamp01(timeSinceUnlock / 45f));
        weight *= rampInFactor;

        // 3. Dalga Dengesi: Çok ileriki dakikalarda yeni düþmanlar açýldýkça, en eski düþmanlarýn aðýrlýðý hafifçe (%50'ye kadar) dengelenir
        if (timeSinceUnlock > 150f && enemyTypes != null && enemyTypes.Length > 2)
        {
            float ageDecay = Mathf.Lerp(1.0f, 0.50f, Mathf.Clamp01((timeSinceUnlock - 150f) / 300f));
            weight *= ageDecay;
        }

        // 4. Elit Kota Kontrolü: Haritada ayný anda aþýrý sayýda Elit birikmesini engeller
        if (IsSpawnableElite(et))
        {
            int activeElites = 0;
            for (int i = 0; i < Enemy.ActiveEnemies.Count; i++)
            {
                Enemy e = Enemy.ActiveEnemies[i];
                if (e != null && e.isElite && !e.isBoss && !e.isTreasureGoblin)
                    activeElites++;
            }

            int maxAllowedElites = Mathf.Max(2, Mathf.RoundToInt(Enemy.ActiveEnemies.Count * 0.28f));
            if (activeElites >= maxAllowedElites)
            {
                return 0f;
            }

            float timeEliteBoost = 1f + Mathf.Min(0.8f, currentDifficultyLevel * 0.035f);
            weight *= PlayerStats.GetGlobalEliteSpawnMultiplier() * timeEliteBoost;
        }

        return Mathf.Max(0f, weight);
    }

    private void SpawnEnemy()
    {
        if (enemyTypes == null || enemyTypes.Length == 0) return;

        List<SpawnableEnemy> unlockedEnemies = new List<SpawnableEnemy>();
        List<float> calculatedWeights = new List<float>();
        float totalWeight = 0f;

        for (int i = 0; i < enemyTypes.Length; i++)
        {
            SpawnableEnemy et = enemyTypes[i];
            if (et == null || et.enemyPrefab == null) continue;

            float w = GetEffectiveSpawnWeight(et);
            if (w > 0.001f)
            {
                unlockedEnemies.Add(et);
                calculatedWeights.Add(w);
                totalWeight += w;
            }
        }

        if (unlockedEnemies.Count == 0 || totalWeight <= 0.001f) return;

        float randomVal = Random.Range(0f, totalWeight);
        GameObject selectedPrefab = null;
        bool selectedIsElite = false;

        float currentWeight = 0f;
        for (int i = 0; i < unlockedEnemies.Count; i++)
        {
            currentWeight += calculatedWeights[i];
            if (randomVal <= currentWeight)
            {
                selectedPrefab = unlockedEnemies[i].enemyPrefab;
                selectedIsElite = IsSpawnableElite(unlockedEnemies[i]);
                break;
            }
        }

        if (selectedPrefab == null) return;

        Vector3 centerPos = GetSpawnCenterPosition();
        Vector3 spawnPosition = FindSafeSpawnPosition(centerPos);

        GameObject spawnedEnemy = SpawnInstance(selectedPrefab, spawnPosition);
        Enemy enemyScript = spawnedEnemy.GetComponentInChildren<Enemy>();

        if (enemyScript != null)
        {
            if (selectedIsElite) enemyScript.isElite = true;
            enemyScript.SetDifficultyLevelContext(currentDifficultyLevel);

            ComputeScaledEnemyBonuses(enemyScript, currentDifficultyLevel, out float extraHealth, out float extraDamage, out float extraArmor, out float extraSpeed);
            enemyScript.InitializeDifficulty(extraHealth, extraDamage, extraArmor, extraSpeed);

            bool makeShieldTank = (enemyScript.isElite && Random.value <= eliteShieldedTankChance) ||
                                  (!enemyScript.isElite && timer > 45f && Random.value <= 0.08f);
            if (makeShieldTank && !enemyScript.Flight)
            {
                enemyScript.SetupAsShieldedTank();
            }
        }

        int netId = NetworkManager.RegisterSpawnedEnemy(enemyScript);
        if (NetworkManager.Instance != null && NetworkManager.Instance.isNetworkActive && NetworkManager.Instance.isRoomHost)
        {
            int prefabIdx = System.Array.FindIndex(enemyTypes, x => x.enemyPrefab == selectedPrefab);
            NetworkManager.Instance.BroadcastEnemySpawn(netId, Mathf.Max(0, prefabIdx),
                enemyScript.Flight ? enemyScript.transform.position : spawnPosition, selectedIsElite, currentDifficultyLevel);
        }
    }

    private static GameObject SpawnInstance(GameObject prefab, Vector3 position)
    {
        if (!prefab.TryGetComponent<FlyingEnemy>(out _))
            return Instantiate(prefab, position, Quaternion.identity);
        if (!ObjectPoolManager.Instance) new GameObject("Enemy Pool").AddComponent<ObjectPoolManager>();
        return ObjectPoolManager.Instance.Spawn(prefab, position, Quaternion.identity);
    }

    public void SpawnNetworkEnemyFromHost(int netEnemyId, int prefabIndex, Vector3 spawnPos, bool isElite, int diffLevel)
    {
        if (enemyTypes == null || enemyTypes.Length == 0) return;
        if (prefabIndex < 0 || prefabIndex >= enemyTypes.Length || NetworkManager.NetworkedEnemies.ContainsKey(netEnemyId)) return;
        int safeIdx = prefabIndex;
        GameObject prefab = enemyTypes[safeIdx].enemyPrefab;
        if (prefab == null) return;

        GameObject spawnedEnemy = SpawnInstance(prefab, spawnPos);
        Enemy enemyScript = spawnedEnemy.GetComponentInChildren<Enemy>();
        if (enemyScript != null)
        {
            enemyScript.isElite = isElite;
            enemyScript.SetDifficultyLevelContext(diffLevel);

            ComputeScaledEnemyBonuses(enemyScript, diffLevel, out float extraHealth, out float extraDamage, out float extraArmor, out float extraSpeed);
            enemyScript.InitializeDifficulty(extraHealth, extraDamage, extraArmor, extraSpeed);

            NetworkManager.RegisterSpawnedEnemy(enemyScript, netEnemyId);
        }
    }

    private Vector3 GetSpawnCenterPosition()
    {
        for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
        {
            PlayerStats p = PlayerStats.ActivePlayers[i];
            if (p != null && !p.isDead && p.isLocalPlayer)
                return p.transform.position;
        }
        return new Vector3(0f, 1f, 0f);
    }

    private readonly RaycastHit[] bossFloorHits = new RaycastHit[16];

    private void RecoverBuriedBoss(Enemy boss, PlayerStats player)
    {
        if (boss.SpecialAttack != null && boss.SpecialAttack.IsActive) return;
        Vector3 pos = boss.transform.position;
        if (boss.BossCannotReach(player))
        {
            Vector3 clear = FindSafeSpawnPosition(player.transform.position, true, true);
            if (float.IsFinite(clear.y)) boss.RecoverFromBelowTerrain(clear);
            return;
        }
        if (player.transform.position.y - pos.y <= 3f) return;
        Vector3 rayStart = new Vector3(pos.x, 30f, pos.z);
        int count = Physics.RaycastNonAlloc(rayStart, Vector3.down, bossFloorHits, 45f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            var hit = bossFloorHits[i];
            if (hit.point.y - pos.y < 3f || hit.normal.y < 0.78f) continue;
            if (hit.collider.name != "Floor" && hit.collider.name != "SmoothSlope") continue;

            // A boss stuck beneath a tile cannot climb through its underside.
            // Use the normal spawn checks, keeping the same enemy, cooldown and network ID.
            Vector3 safe = FindSafeSpawnPosition(player.transform.position, true, true);
            if (Mathf.Abs(safe.y - player.transform.position.y) <= 2f)
                boss.RecoverFromBelowTerrain(safe);
            return;
        }
    }

    private Vector3 FindSafeSpawnPosition(Vector3 center, bool sameElevation = false, bool boss = false)
    {
        // ArenaGenerator 10x10 (40m karo) haritasýnda dýþ daðlar +-140m'de baþlar!
        // Dað eteklerine (frontSlopeLength = 3.5m) asla deðmemesi için sýnýrý +-132m olarak kilitliyoruz.
        const float SAFE_ARENA_LIMIT = 132f;

        for (int attempt = 0; attempt < 28; attempt++)
        {
            float radius = spawnRadius + (attempt > 12 ? (attempt - 12) * 1.5f : 0f);
            Vector2 randomCircle = Random.insideUnitCircle.normalized * radius;
            float tx = center.x + randomCircle.x;
            float tz = center.z + randomCircle.y;

            // Eðer nokta dað sýnýrýna (-132 / +132) taþýyorsa, oyuncudan harita merkezine (0,0) doðru güvenli yöne çevir!
            if (Mathf.Abs(tx) > SAFE_ARENA_LIMIT || Mathf.Abs(tz) > SAFE_ARENA_LIMIT)
            {
                Vector2 toCenter = (Vector2.zero - new Vector2(center.x, center.z)).normalized;
                Vector2 safeDir = Vector2.Lerp(randomCircle.normalized, toCenter, 0.75f).normalized;
                tx = Mathf.Clamp(center.x + safeDir.x * spawnRadius, -SAFE_ARENA_LIMIT, SAFE_ARENA_LIMIT);
                tz = Mathf.Clamp(center.z + safeDir.y * spawnRadius, -SAFE_ARENA_LIMIT, SAFE_ARENA_LIMIT);
            }

            // 1. Yukarýdan (30m) aþaðýya ýþýn gönder: Eðer en üstte Dað (MountainWallGenerator) varsa bu noktayý ANINDA REDDET!
            RaycastHit[] hits = Physics.RaycastAll(new Vector3(tx, 30f, tz), Vector3.down, 45f, ~0, QueryTriggerInteraction.Ignore);
            float bestFloorY = -999f;
            Collider floorCol = null;
            bool hitMountain = false;

            for (int h = 0; h < hits.Length; h++)
            {
                Collider c = hits[h].collider;
                if (c == null || c.isTrigger) continue;
                if (c.GetComponentInParent<PlayerStats>() != null) continue;
                if (c.GetComponentInParent<Enemy>() != null) continue;

                // Noktanýn izdüþümünde dað mesh'i veya sýnýr bariyeri varsa burada doðamaz!
                if (c.GetComponentInParent<MountainWallGenerator>() != null || c.gameObject.name.Contains("BoundaryBarrier"))
                {
                    hitMountain = true;
                    break;
                }

                if (c.GetComponentInParent<RockCliffSupportGenerator>() != null) continue;

                if (hits[h].normal.y >= 0.75f && hits[h].point.y > bestFloorY && hits[h].point.y <= 14.5f)
                {
                    bestFloorY = hits[h].point.y;
                    floorCol = c;
                }
            }

            if (hitMountain || floorCol == null) continue;
            if (sameElevation && Mathf.Abs(bestFloorY - center.y) > 1.8f) continue;

            Vector3 candidate = new Vector3(tx, bestFloorY + 0.15f, tz);

            // 2. Güvenli Market Alaný (SafeZone) içinde mi kontrol et
            bool insideSafeZone = false;
            for (int i = 0; i < MarketSafeZone.ActiveZones.Count; i++)
            {
                MarketSafeZone zone = MarketSafeZone.ActiveZones[i];
                if (zone != null && zone.IsPointInsideZone(candidate, zone.enemyRepelMargin + 2f))
                {
                    insideSafeZone = true;
                    break;
                }
            }
            if (insideSafeZone) continue;

            // 3. Doðacaðý noktada dað yamacý, duvar, kaya veya aðaç var mý kontrol et (Yarýçap 1.25m olarak geniþletildi)
            Collider[] overlaps = boss
                ? Physics.OverlapCapsule(candidate + Vector3.up * 3f, candidate + Vector3.up * 4f, 3.2f, ~0, QueryTriggerInteraction.Ignore)
                : Physics.OverlapSphere(candidate + Vector3.up, 1.25f, ~0, QueryTriggerInteraction.Ignore);
            bool blockedByWallOrProp = false;
            for (int k = 0; k < overlaps.Length; k++)
            {
                Collider c = overlaps[k];
                if (c == null || c == floorCol || c.isTrigger) continue;
                if (boss && c.GetComponentInParent<RockCliffSupportGenerator>()) continue;
                if (c.GetComponentInParent<PlayerStats>() != null) continue;
                if (c.GetComponentInParent<Enemy>() != null) continue;
                if (c.GetComponentInParent<GoldPickup>() != null) continue;
                if (c.GetComponentInParent<Projectile>() != null) continue;

                blockedByWallOrProp = true;
                break;
            }

            if (!blockedByWallOrProp)
            {
                return candidate;
            }
        }

        // YEDEK (FALLBACK) NOKTA: Asla harita dýþýna (+spawnRadius) taþmaz, her zaman harita merkezine (0,0) doðru güvenli alanda doðurur!
        if (sameElevation) return Vector3.negativeInfinity;
        Vector3 dirToArenaCenter = (Vector3.zero - new Vector3(center.x, 0f, center.z)).normalized;
        if (dirToArenaCenter.sqrMagnitude < 0.01f) dirToArenaCenter = Vector3.forward;

        float fallbackX = Mathf.Clamp(center.x + dirToArenaCenter.x * 16f, -SAFE_ARENA_LIMIT, SAFE_ARENA_LIMIT);
        float fallbackZ = Mathf.Clamp(center.z + dirToArenaCenter.z * 16f, -SAFE_ARENA_LIMIT, SAFE_ARENA_LIMIT);
        float fallbackY = Mathf.Max(0.5f, center.y + 0.2f);

        if (Physics.Raycast(new Vector3(fallbackX, 25f, fallbackZ), Vector3.down, out RaycastHit fbHit, 35f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (fbHit.collider != null && fbHit.collider.GetComponentInParent<MountainWallGenerator>() == null)
                fallbackY = fbHit.point.y + 0.2f;
        }

        return new Vector3(fallbackX, fallbackY, fallbackZ);
    }

    private void CountAlivePlayers()
    {
        int count = 0;
        for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
        {
            if (PlayerStats.ActivePlayers[i] != null && !PlayerStats.ActivePlayers[i].isDead)
                count++;
        }
        alivePlayerCount = Mathf.Max(1, count);
    }

    [ContextMenu("Test Ýçin Þimdi Hazine Goblini (Altýn Hýrsýzý) Doður")]
    public void SpawnTreasureGoblin()
    {
        if (!Application.isPlaying || enemyTypes == null || enemyTypes.Length == 0) return;

        // Eðer halihazýrda haritada yaþayan bir Hazine Goblini varsa ikincisini doðurma!
        for (int i = 0; i < Enemy.ActiveEnemies.Count; i++)
        {
            if (Enemy.ActiveEnemies[i] != null && Enemy.ActiveEnemies[i].isTreasureGoblin)
                return;
        }

        GameObject basePrefab = enemyTypes[0].enemyPrefab;
        if (basePrefab == null) return;

        Vector3 centerPos = GetSpawnCenterPosition();
        Vector2 randCircle = Random.insideUnitCircle.normalized * (spawnRadius * 0.75f);
        Vector3 spawnPos = FindSafeSpawnPosition(new Vector3(centerPos.x + randCircle.x, 1f, centerPos.z + randCircle.y));

        GameObject goblinObj = Instantiate(basePrefab, spawnPos, Quaternion.identity);
        goblinObj.name = "Enemy_TreasureGoblin_GoldThief";

        Enemy enemyScript = goblinObj.GetComponentInChildren<Enemy>();
        if (enemyScript != null)
        {
            enemyScript.SetDifficultyLevelContext(currentDifficultyLevel);
            ComputeScaledEnemyBonuses(enemyScript, currentDifficultyLevel, out float extraHp, out float extraDmg, out float extraArmor, out float extraSpd);
            enemyScript.InitializeDifficulty(extraHp, extraDmg, extraArmor, extraSpd);
            enemyScript.SetupAsTreasureGoblin();
        }
    }

    // Listeye eklenen tüm düþmanlarýn ayný anda çýkmamasý için süre ve aðýrlýklarýný otomatik dengeler
    private void EnsureProportionalEnemyProgressionSetup()
    {
        if (enemyTypes == null || enemyTypes.Length == 0) return;

        float lastUnlockTime = 0f;
        for (int i = 0; i < enemyTypes.Length; i++)
        {
            SpawnableEnemy et = enemyTypes[i];
            if (et == null) continue;

            if (i == 0)
            {
                et.unlockTime = Mathf.Max(0f, et.unlockTime);
                lastUnlockTime = et.unlockTime;
            }
            else
            {
                // Eðer yeni eklenen düþmanýn süresi 0 býrakýldýysa veya bir öncekiyle aynýysa,
                // ayný anda çýkmamalarý için otomatik olarak +35 sn (1 zorluk seviyesi) sonraya kademelendir!
                if (et.unlockTime <= lastUnlockTime)
                {
                    et.unlockTime = lastUnlockTime + timePerDifficultyLevel;
                }
                lastUnlockTime = et.unlockTime;
            }

            if (et.spawnWeight <= 0f)
            {
                et.spawnWeight = IsSpawnableElite(et) ? 25f : 80f;
            }
        }
    }

    private int GetEnemyTierIndex(Enemy enemyPrefabScript)
    {
        if (enemyPrefabScript == null || enemyTypes == null) return 0;
        string targetName = enemyPrefabScript.transform.root.name.Replace("(Clone)", "").Trim();

        for (int i = 0; i < enemyTypes.Length; i++)
        {
            if (enemyTypes[i] != null && enemyTypes[i].enemyPrefab != null)
            {
                if (enemyTypes[i].enemyPrefab.name == targetName)
                    return i;
            }
        }
        return 0;
    }
}