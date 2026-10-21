using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [Header("Dalga (Wave) Ayarlarý")]
    [Tooltip("Doðacak düþman prefabý")]
    public GameObject enemyPrefab;

    [Tooltip("Düþmanlarýn oyuncudan ne kadar uzakta rastgele doðacaðý (Daire yarýçapý)")]
    public float spawnRadius = 25f;

    [Tooltip("Oyuncu sayýsý arttýkça doðma süresi hýzlanýr mý? (Açýksa 4 kiþide çok daha fazla düþman gelir)")]
    public bool scaleWithPlayerCount = true;

    [Header("Zorluk Çarpanlarý")]
    [Tooltip("Kaç saniyede bir oyunun zorluk seviyesi 1 artacak?")]
    public float timePerDifficultyLevel = 30f; // Her 30 saniyede bir düþmanlar güçlenir

    [Tooltip("Baþlangýçta kaç saniyede bir düþman doðsun?")]
    public float baseSpawnInterval = 2f;

    [Tooltip("Zorluk arttýkça düþmanlarýn alacaðý bonus istatistikler")]
    public float bonusHealthPerLevel = 15f;
    public float bonusDamagePerLevel = 3f;
    public float bonusArmorPerLevel = 2f;
    public float bonusSpeedPerLevel = 0.2f;

    // Arka plan takip deðiþkenleri
    private float timer = 0f;
    private float spawnTimer = 0f;
    private int currentDifficultyLevel = 0;
    private int alivePlayerCount = 1;

    private void Update()
    {
        // Zamaný iþlet ve zorluk seviyesini hesapla
        timer += Time.deltaTime;
        currentDifficultyLevel = Mathf.FloorToInt(timer / timePerDifficultyLevel);

        // Yaþayan oyuncu sayýsýný bul (Lobi kalabalýksa düþman daha hýzlý doðar)
        if (scaleWithPlayerCount)
        {
            CountAlivePlayers();
        }

        // Doðma süresini zorluða ve oyuncu sayýsýna göre hesapla (Minimum 0.3 saniyeye kadar düþebilir)
        float currentSpawnInterval = baseSpawnInterval / (1f + (currentDifficultyLevel * 0.2f));
        if (scaleWithPlayerCount && alivePlayerCount > 0)
        {
            currentSpawnInterval /= alivePlayerCount;
        }
        currentSpawnInterval = Mathf.Max(0.3f, currentSpawnInterval); // Aþýrý spam'i engelleme

        // Düþman doður
        spawnTimer += Time.deltaTime;
        if (spawnTimer >= currentSpawnInterval)
        {
            SpawnEnemy();
            spawnTimer = 0f;
        }
    }

    private void SpawnEnemy()
    {
        if (enemyPrefab == null) return;

        // 1. Haritanýn etrafýnda rastgele bir nokta bul (X ve Z ekseninde bir daire)
        Vector2 randomCircle = Random.insideUnitCircle.normalized * spawnRadius;
        Vector3 spawnPosition = new Vector3(randomCircle.x, 0f, randomCircle.y);

        // Noktanýn zemine tam oturmasýný saðla
        spawnPosition.y = 1f;

        // 2. Düþmaný Doður
        GameObject spawnedEnemy = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);
        Enemy enemyScript = spawnedEnemy.GetComponentInChildren<Enemy>(); // Prefab'ýn child'ýndaki scripti bulur

        // 3. Düþmana Seviyesine Göre "Buff" (Güçlendirme) Bas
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
        alivePlayerCount = Mathf.Max(1, count); // En az 1 say
    }
}