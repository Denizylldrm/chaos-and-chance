using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Ortak Kasa (Tüm Oyuncular Ýçin)")]
    public int sharedGold = 0;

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
    }

    public void AddSharedGold(int amount)
    {
        sharedGold += amount;
    }

    // ARTIK HARCAMANIN SEBEBÝNÝ DE SORUYORUZ (Jackpot mu, Maðaza mý?)
    public bool TrySpendSharedGold(int amount, string reason = "Bilinmeyen Ýþlem")
    {
        if (sharedGold >= amount)
        {
            sharedGold -= amount;
            Debug.Log($"[ORTAK KASA] '{reason}' iþlemi için {amount} altýn harcandý! Kalan: {sharedGold}");
            return true;
        }

        Debug.Log($"[ORTAK KASA] Yetersiz bakiye! '{reason}' iþlemi baþarýsýz.");
        return false;
    }
}