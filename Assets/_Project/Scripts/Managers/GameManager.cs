using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Ortak Kasa (Tüm Oyuncular Ýçin)")]
    public int sharedGold = 0;

    [Header("Oyun Sayacý")]
    public float survivalTime = 0f;
    public bool isTimerRunning = true;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }

        // YENÝ: Sahne açýlýr açýlmaz seçilen karakteri yarat (Spawn)
        SpawnSelectedCharacter();
    }

    private void Update()
    {
        if (isTimerRunning)
        {
            survivalTime += Time.deltaTime;
        }
    }

    private void SpawnSelectedCharacter()
    {
        // 1. Ana menüden (GameSessionManager) seçilen karakterin verisini kontrol et
        if (GameSessionManager.Instance != null && GameSessionManager.Instance.selectedCharacter != null)
        {
            GameObject prefabToSpawn = GameSessionManager.Instance.selectedCharacter.characterPrefab;

            if (prefabToSpawn != null)
            {
                // 2. Karakteri sahnenin ortasýnda doður
                GameObject spawnedPlayer = Instantiate(prefabToSpawn, new Vector3(0f, 1f, 0f), Quaternion.identity);

                // 3. Kamerayý yeni doðan bu karaktere otomatik olarak baðla
                CameraController camController = FindFirstObjectByType<CameraController>();
                if (camController != null)
                {
                    // Karakterin içindeki odak noktasýný (CameraTarget) bul
                    Transform camTarget = spawnedPlayer.transform.Find("CameraTarget");

                    // Hedef varsa hedefe, yoksa direkt karakterin kendisine odaklan
                    camController.target = camTarget != null ? camTarget : spawnedPlayer.transform;
                }
            }
        }
        else
        {
            Debug.LogWarning("[GameManager] Seçili karakter verisi yok! Ana menüden baþlatýlmamýþ olabilir.");
        }
    }

    public void AddSharedGold(int amount)
    {
        sharedGold += amount;
    }

    public bool TrySpendSharedGold(int amount, string reason = "Bilinmeyen Ýþlem")
    {
        if (sharedGold >= amount)
        {
            sharedGold -= amount;
            Debug.Log($"[ORTAK KASA] '{reason}' iþlemi için {amount} altýn harcandý! Kalan: {sharedGold}");
            return true;
        }
        return false;
    }
}