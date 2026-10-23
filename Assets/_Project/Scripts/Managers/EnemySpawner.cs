using UnityEngine;
using System.Collections.Generic;

// FARKLI DÜÞMANLARI, ÝHTÝMALLERÝ VE ZAMANLAMALARI TUTAN YAPI
[System.Serializable]
public class SpawnableEnemy
{
    public GameObject enemyPrefab;

    [Tooltip("Doðma þansý (Örn: Normal için 80, Büyük için 20)")]
    public float spawnWeight = 100f;

    [Tooltip("Bu düþmanýn çýkmaya baþlamasý için geçmesi gereken SÜRE (Saniye). Örn: 60 yazarsan 1. dakikadan sonra çýkmaya baþlar.")]
    public float unlockTime = 0f;
}

public class EnemySpawner : MonoBehaviour
{
    [Header("Dalga (Wave) Ayarlarý")]
    public SpawnableEnemy[] enemyTypes;
    public float spawnRadius = 25f;
    public bool scaleWithPlayerCount = true;

    [Header("Zorluk Çarpanlarý")]
    public float timePerDifficultyLevel = 30f;
    public float baseSpawnInterval = 2f;
    public float bonusHealthPerLevel = 15f;
    public float bonusDamagePerLevel = 3f;
    public float bonusArmorPerLevel = 2f;
    public float bonusSpeedPerLevel = 0.2f;

    private float timer = 0f;
    private float spawnTimer = 0f;
    private int currentDifficultyLevel = 0;
    private int alivePlayerCount = 1;

    private void Update()
    {
        timer += Time.deltaTime;
        currentDifficultyLevel = Mathf.FloorToInt(timer / timePerDifficultyLevel);

        if (scaleWithPlayerCount) CountAlivePlayers();

        float currentSpawnInterval = baseSpawnInterval / (1f + (currentDifficultyLevel * 0.2f));
        if (scaleWithPlayerCount && alivePlayerCount > 0) currentSpawnInterval /= alivePlayerCount;
        currentSpawnInterval = Mathf.Max(0.3f, currentSpawnInterval);

        spawnTimer += Time.deltaTime;
        if (spawnTimer >= currentSpawnInterval)
        {
            SpawnEnemy();
            spawnTimer = 0f;
        }
    }

    private void SpawnEnemy()
    {
        if (enemyTypes == null || enemyTypes.Length == 0) return;
        if (GameManager.Instance == null) return;

        float currentTime = GameManager.Instance.survivalTime;

        // 1. Sadece süresi gelmiþ (kilidi açýlmýþ) düþmanlarý bir listeye topla
        List<SpawnableEnemy> unlockedEnemies = new List<SpawnableEnemy>();
        float totalWeight = 0f;

        foreach (var et in enemyTypes)
        {
            if (currentTime >= et.unlockTime)
            {
                unlockedEnemies.Add(et);
                totalWeight += et.spawnWeight;
            }
        }

        // Eðer henüz hiçbir düþmanýn süresi gelmediyse çýk (Hata önleyici)
        if (unlockedEnemies.Count == 0) return;

        // 2. Aðýrlýklý Rastgele Seçim (Sadece kilidi açýlanlar arasýndan zar at)
        float randomVal = Random.Range(0f, totalWeight);
        GameObject selectedPrefab = null;

        float currentWeight = 0f;
        foreach (var et in unlockedEnemies)
        {
            currentWeight += et.spawnWeight;
            if (randomVal <= currentWeight)
            {
                selectedPrefab = et.enemyPrefab;
                break;
            }
        }

        if (selectedPrefab == null) return;

        // 3. Seçilen düþmaný haritada rastgele bir yere doður
        Vector2 randomCircle = Random.insideUnitCircle.normalized * spawnRadius;
        Vector3 spawnPosition = new Vector3(randomCircle.x, 1f, randomCircle.y);

        GameObject spawnedEnemy = Instantiate(selectedPrefab, spawnPosition, Quaternion.identity);
        Enemy enemyScript = spawnedEnemy.GetComponentInChildren<Enemy>();

        // 4. Zamanla güçlenen statlarý (Buff) uygula
        if (enemyScript != null && currentDifficultyLevel > 0)
        {
            float extraHealth = currentDifficultyLevel * bonusHealthPerLevel;
            float extraDamage = currentDifficultyLevel * bonusDamagePerLevel;
            float extraArmor = currentDifficultyLevel * bonusArmorPerLevel;
            float extraSpeed = currentDifficultyLevel * bonusSpeedPerLevel;

            enemyScript.InitializeDifficulty(extraHealth, extraDamage, extraArmor, extraSpeed);
        }
    }

    private void CountAlivePlayers()
    {
        PlayerStats[] players = FindObjectsByType<PlayerStats>(FindObjectsSortMode.None);
        int count = 0;
        foreach (var p in players)
        {
            if (!p.isDead) count++;
        }
        alivePlayerCount = Mathf.Max(1, count);
    }
}