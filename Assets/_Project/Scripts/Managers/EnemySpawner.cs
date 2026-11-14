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

    private float cachedActualPowerFactor = 1f;
    private float nextPowerCalcTime = 0f;

    [Header("Hazine Goblini (Altýn Hýrsýzý) & Kalkanlý Tank Ayarlarý")]
    [Tooltip("Kaç saniyede bir haritada kaçan Altýn Hazine Goblini doðsun? (240sn = 4 Dakika)")]
    public float treasureGoblinSpawnInterval = 240f;
    private float nextGoblinSpawnTime = 160f; // Ýlk altýn iskelet en erken 2 dk 40 sn sonra çýkar
    [Range(0f, 1f)] public float eliteShieldedTankChance = 0.35f;

    private void Awake()
    {
        if (baseSpawnInterval > 4.0f || baseSpawnInterval < 1.5f) baseSpawnInterval = 3.2f;
        if (timePerDifficultyLevel < 25f) timePerDifficultyLevel = 35f;
        if (bossSpawnInterval < 60f) bossSpawnInterval = 600f;
    }

    private void Update()
    {
        if (NetworkManager.Instance != null && NetworkManager.Instance.isNetworkActive && !NetworkManager.Instance.isRoomHost) return;

        timer = GameManager.Instance != null ? GameManager.Instance.survivalTime : (timer + Time.deltaTime);
        currentDifficultyLevel = Mathf.FloorToInt(timer / timePerDifficultyLevel);

        if (scaleWithPlayerCount) CountAlivePlayers();

        if (Time.time >= nextPowerCalcTime)
        {
            cachedActualPowerFactor = CalculatePlayersActualPowerFactor();
            nextPowerCalcTime = Time.time + 0.5f;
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

        int maxAllowedEnemies = (baseMaxActiveEnemies + (currentDifficultyLevel * extraMaxEnemiesPerLevel)) * alivePlayerCount;
        if (Enemy.ActiveEnemies.Count >= maxAllowedEnemies)
        {
            return;
        }

        float timeProgressionPace = 1f + (currentDifficultyLevel * 0.16f) + (Mathf.Pow(currentDifficultyLevel, 1.35f) * 0.04f);
        float effectivePace = Mathf.Max(timeProgressionPace, cachedActualPowerFactor * 0.85f);

        float currentSpawnInterval = baseSpawnInterval / effectivePace;
        if (scaleWithPlayerCount && alivePlayerCount > 1)
        {
            currentSpawnInterval /= (1f + ((alivePlayerCount - 1) * 0.65f));
        }

        float minIntervalLimit = timer < 45f ? 2.1f : (timer < 120f ? 1.25f : 0.45f);
        currentSpawnInterval = Mathf.Max(minIntervalLimit, currentSpawnInterval);

        spawnTimer += Time.deltaTime;
        if (spawnTimer >= currentSpawnInterval)
        {
            SpawnEnemy();
            spawnTimer = 0f;
        }
    }

    [ContextMenu("Test Ýçin Þimdi Sýradaki Boss'u Doður (Play Modunda)")]
    public void DebugSpawnNextBossNow()
    {
        if (!Application.isPlaying) return;
        CountAlivePlayers();
        cachedActualPowerFactor = CalculatePlayersActualPowerFactor();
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
        Vector3 spawnPos = FindSafeSpawnPosition(centerPos);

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

    // Boss'un Can, Hasar, Zýrh ve Hýzýný hem kaçýncý 10 dakika olduðuna hem de oyuncularýn gerçek gücüne göre hesaplar
    private void ComputeBossStatsForWave(Enemy bossPrefabScript, int bossWaveNumber, int diffLevel, out float finalHp, out float finalDmg, out float finalArmor, out float finalSpd)
    {
        float rawBaseHp = (bossPrefabScript != null && bossPrefabScript.maxHealth > 200f) ? bossPrefabScript.maxHealth : baseBossHealth;
        float rawBaseDmg = (bossPrefabScript != null && bossPrefabScript.attackDamage > 20f) ? bossPrefabScript.attackDamage : baseBossDamage;
        float rawBaseArmor = (bossPrefabScript != null && bossPrefabScript.armor > 5f) ? bossPrefabScript.armor : baseBossArmor;

        // 1. Dalga (10.dk) = x1.0, 2. Dalga (20.dk) = x2.65, 3. Dalga (30.dk) = x5.2, 4. Dalga (40.dk - 1.Boss tekrar geldiðinde!) = x8.9
        float waveCompoundMultiplier = Mathf.Pow(bossWaveNumber, 1.85f);

        // O dakikadaki beklenen oyuncu gücü ile oyuncularýn gerçek kasýlma gücünü harmanla (Boss asla kolay erimesin)
        int effectiveDiff = Mathf.Max(diffLevel, bossWaveNumber * 16);
        float expectedPowerAtWave = 1f + (effectiveDiff * 0.25f) + (Mathf.Pow(effectiveDiff, 1.55f) * 0.10f);
        float playerPowerScale = Mathf.Max(expectedPowerAtWave * 0.75f, cachedActualPowerFactor * 1.15f);

        // Çok oyunculuda kiþi sayýsýna göre Boss dayanýklýlýðý ölçeklenir
        float partyMultiplier = 1f + ((Mathf.Max(1, alivePlayerCount) - 1) * 0.75f);

        finalHp = Mathf.Round((rawBaseHp * 0.45f) * waveCompoundMultiplier * playerPowerScale * partyMultiplier);
        finalHp = Mathf.Max(1800f * bossWaveNumber, finalHp);

        finalDmg = Mathf.Round(rawBaseDmg * (1f + (bossWaveNumber - 1) * 0.55f + (effectiveDiff * 0.04f)));
        finalArmor = Mathf.Round(rawBaseArmor + ((bossWaveNumber - 1) * 18f) + (effectiveDiff * 1.2f));
        finalSpd = Mathf.Clamp(baseBossSpeed + ((bossWaveNumber - 1) * 0.35f), 4.0f, 7.8f);
    }

    private float CalculatePlayersActualPowerFactor()
    {
        if (PlayerStats.ActivePlayers.Count == 0) return 1f;

        float totalPower = 0f;
        int count = 0;

        for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
        {
            PlayerStats p = PlayerStats.ActivePlayers[i];
            if (p == null || p.isDead) continue;

            Weapon w = p.GetComponentInChildren<Weapon>();
            float baseCd = w != null ? w.baseFireCooldown : 2f;
            float startPace = baseCd >= 3.5f ? 0.82f : 1.0f;

            float critFactor = 1f + ((p.critChance * 0.01f) * Mathf.Max(0.5f, p.critDamageMultiplier - 1f));
            float projFactor = 1f + (p.bonusProjectileCount * 0.42f);
            float dmgFactor = Mathf.Max(1f, p.damageMultiplier) * critFactor;
            float spdFactor = Mathf.Max(1f, p.attackSpeedMultiplier) + (Mathf.Max(0f, p.fireCooldownReduction) * 0.22f);
            float bounceFactor = 1f + (p.GetTotalRicochetBounces() * 0.18f);

            float combinedCombatPower = startPace * projFactor * dmgFactor * spdFactor * bounceFactor;
            totalPower += Mathf.Clamp(combinedCombatPower, 0.8f, 15.0f);
            count++;
        }

        return count > 0 ? (totalPower / count) : 1f;
    }

    private void ComputeScaledEnemyBonuses(Enemy enemyPrefabScript, int diffLevel, out float extraHp, out float extraDmg, out float extraArmor, out float extraSpd)
    {
        float baseHp = enemyPrefabScript != null ? enemyPrefabScript.maxHealth : 50f;
        float baseDmg = enemyPrefabScript != null ? enemyPrefabScript.attackDamage : 15f;

        float earlyOnboardingT = Mathf.Clamp01(timer / 90f);
        float earlyHpRatio = Mathf.Lerp(0.70f, 1.0f, earlyOnboardingT);
        float earlyDmgRatio = Mathf.Lerp(0.65f, 1.0f, earlyOnboardingT);
        float earlySpeedOffset = Mathf.Lerp(-0.55f, 0f, earlyOnboardingT);

        float expectedPowerByTime = 1f + (diffLevel * 0.30f) + (Mathf.Pow(diffLevel, 1.68f) * 0.14f);

        float adaptiveMultiplier = 1f;
        if (cachedActualPowerFactor > expectedPowerByTime)
        {
            adaptiveMultiplier = 1f + ((cachedActualPowerFactor - expectedPowerByTime) * 0.28f);
        }

        float targetHpMultiplier = earlyHpRatio * expectedPowerByTime * adaptiveMultiplier;
        float targetTotalHp = baseHp * targetHpMultiplier;
        extraHp = targetTotalHp - baseHp;

        float targetDmgMultiplier = earlyDmgRatio * (1f + (diffLevel * 0.18f) + (Mathf.Pow(diffLevel, 1.35f) * 0.06f));
        float targetTotalDmg = baseDmg * targetDmgMultiplier;
        extraDmg = targetTotalDmg - baseDmg;

        extraArmor = diffLevel >= 2 ? ((diffLevel - 1) * bonusArmorPerLevel * 1.25f) : 0f;
        extraSpd = earlySpeedOffset + (diffLevel * bonusSpeedPerLevel);
    }

    private bool IsSpawnableElite(SpawnableEnemy et)
    {
        if (et.isEliteEnemy) return true;
        if (et.unlockTime > 0f || et.spawnWeight < 50f) return true;
        if (et.enemyPrefab != null)
        {
            Enemy e = et.enemyPrefab.GetComponentInChildren<Enemy>();
            if (e != null && e.isElite) return true;
        }
        return false;
    }

    private float GetEffectiveSpawnWeight(SpawnableEnemy et)
    {
        float weight = et.spawnWeight;
        if (IsSpawnableElite(et))
        {
            float timeEliteBoost = 1f + (currentDifficultyLevel * 0.08f);
            weight *= PlayerStats.GetGlobalEliteSpawnMultiplier() * timeEliteBoost;
        }
        return weight;
    }

    private void SpawnEnemy()
    {
        if (enemyTypes == null || enemyTypes.Length == 0) return;

        float currentTime = timer;
        List<SpawnableEnemy> unlockedEnemies = new List<SpawnableEnemy>();
        float totalWeight = 0f;

        foreach (var et in enemyTypes)
        {
            if (currentTime >= et.unlockTime)
            {
                unlockedEnemies.Add(et);
                totalWeight += GetEffectiveSpawnWeight(et);
            }
        }

        if (unlockedEnemies.Count == 0) return;

        float randomVal = Random.Range(0f, totalWeight);
        GameObject selectedPrefab = null;
        bool selectedIsElite = false;

        float currentWeight = 0f;
        foreach (var et in unlockedEnemies)
        {
            currentWeight += GetEffectiveSpawnWeight(et);
            if (randomVal <= currentWeight)
            {
                selectedPrefab = et.enemyPrefab;
                selectedIsElite = IsSpawnableElite(et);
                break;
            }
        }

        if (selectedPrefab == null) return;

        Vector3 centerPos = GetSpawnCenterPosition();
        Vector3 spawnPosition = FindSafeSpawnPosition(centerPos);

        GameObject spawnedEnemy = Instantiate(selectedPrefab, spawnPosition, Quaternion.identity);
        Enemy enemyScript = spawnedEnemy.GetComponentInChildren<Enemy>();

        if (enemyScript != null)
        {
            if (selectedIsElite) enemyScript.isElite = true;
            enemyScript.SetDifficultyLevelContext(currentDifficultyLevel);

            ComputeScaledEnemyBonuses(enemyScript, currentDifficultyLevel, out float extraHealth, out float extraDamage, out float extraArmor, out float extraSpeed);
            enemyScript.InitializeDifficulty(extraHealth, extraDamage, extraArmor, extraSpeed);

            // Elit düþmanlarýn %45'i (veya 1. dakikadan sonra düþük ihtimalle normal düþmanlar) Kalkanlý/Zýrhlý Tank olarak doðar!
            bool makeShieldTank = (enemyScript.isElite && Random.value <= eliteShieldedTankChance) ||
                                  (!enemyScript.isElite && timer > 45f && Random.value <= 0.08f);
            if (makeShieldTank)
            {
                enemyScript.SetupAsShieldedTank();
            }
        }

        int netId = NetworkManager.RegisterSpawnedEnemy(enemyScript);
        if (NetworkManager.Instance != null && NetworkManager.Instance.isNetworkActive && NetworkManager.Instance.isRoomHost)
        {
            int prefabIdx = System.Array.FindIndex(enemyTypes, x => x.enemyPrefab == selectedPrefab);
            NetworkManager.Instance.BroadcastEnemySpawn(netId, Mathf.Max(0, prefabIdx), spawnPosition, selectedIsElite, currentDifficultyLevel);
        }
    }

    public void SpawnNetworkEnemyFromHost(int netEnemyId, int prefabIndex, Vector3 spawnPos, bool isElite, int diffLevel)
    {
        if (enemyTypes == null || enemyTypes.Length == 0) return;
        int safeIdx = Mathf.Clamp(prefabIndex, 0, enemyTypes.Length - 1);
        GameObject prefab = enemyTypes[safeIdx].enemyPrefab;
        if (prefab == null) return;

        GameObject spawnedEnemy = Instantiate(prefab, spawnPos, Quaternion.identity);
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

    private Vector3 FindSafeSpawnPosition(Vector3 center)
    {
        for (int attempt = 0; attempt < 24; attempt++)
        {
            float radius = spawnRadius + (attempt > 12 ? (attempt - 12) * 1.5f : 0f);
            Vector2 randomCircle = Random.insideUnitCircle.normalized * radius;
            float tx = center.x + randomCircle.x;
            float tz = center.z + randomCircle.y;

            // Harita sýnýrlarýnýn (-165m / +165m) dýþýndaki daðlara taþmasýný engelle
            tx = Mathf.Clamp(tx, -155f, 155f);
            tz = Mathf.Clamp(tz, -155f, 155f);

            // 1. Yukarýdan (25m) aþaðýya ýþýn göndererek gerçek yürünebilir zemin/rampa yüksekliðini bul
            RaycastHit[] hits = Physics.RaycastAll(new Vector3(tx, 25f, tz), Vector3.down, 35f, ~0, QueryTriggerInteraction.Ignore);
            float bestFloorY = -999f;
            Collider floorCol = null;

            for (int h = 0; h < hits.Length; h++)
            {
                Collider c = hits[h].collider;
                if (c == null || c.isTrigger) continue;
                if (c.GetComponentInParent<PlayerStats>() != null) continue;
                if (c.GetComponentInParent<Enemy>() != null) continue;
                if (c.GetComponentInParent<MountainWallGenerator>() != null) continue;
                if (c.GetComponentInParent<RockCliffSupportGenerator>() != null) continue;

                // Sadece düz zemin ve rampalarý kabul et (dik duvarlarý ve daðlarý reddet)
                if (hits[h].normal.y >= 0.72f && hits[h].point.y > bestFloorY && hits[h].point.y <= 14.5f)
                {
                    bestFloorY = hits[h].point.y;
                    floorCol = c;
                }
            }

            if (floorCol == null) continue;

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

            // 3. Doðacaðý noktada duvar, kaya, aðaç veya rampa yan duvarý var mý kontrol et (Ýçinde doðmasýný engeller!)
            Collider[] overlaps = Physics.OverlapSphere(candidate + Vector3.up * 0.9f, 0.65f, ~0, QueryTriggerInteraction.Ignore);
            bool blockedByWallOrProp = false;
            for (int k = 0; k < overlaps.Length; k++)
            {
                Collider c = overlaps[k];
                if (c == null || c == floorCol || c.isTrigger) continue;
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

        // Hiçbir yer bulunamazsa oyuncunun kendi zemin yüksekliðinde güvenli bir nokta döndür
        return new Vector3(center.x + spawnRadius, Mathf.Max(0.5f, center.y + 0.2f), center.z);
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
}