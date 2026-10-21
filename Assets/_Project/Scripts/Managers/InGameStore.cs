using UnityEngine;
using TMPro;

public class InGameStore : MonoBehaviour
{
    [Header("Maðaza Ayarlarý")]
    public string itemName = "Yörünge Kalkaný";
    public int cost = 50;
    public GameObject skillPrefabToGive;
    public float interactRange = 3f;

    [Header("Stok Ayarý")]
    [Tooltip("Açýksa bu stanttan sadece 1 kez alýþveriþ yapýlabilir ve kapanýr.")]
    public bool isSingleUse = false;
    private bool isSoldOut = false;

    [Header("UI Görseli")]
    public TextMeshPro storeText;

    private void Update()
    {
        if (isSoldOut) return;

        bool isAnyPlayerNear = false;
        bool alreadyHasItem = false;
        GameObject nearestPlayer = null;

        PlayerStats[] players = FindObjectsByType<PlayerStats>(FindObjectsSortMode.None);

        foreach (var player in players)
        {
            if (player.isDead) continue;

            float distance = Vector3.Distance(transform.position, player.transform.position);

            // Eðer oyuncu stanta yaklaþtýysa
            if (distance <= interactRange)
            {
                isAnyPlayerNear = true;
                nearestPlayer = player.gameObject;

                // Oyuncunun bu yeteneðe (skill) zaten sahip olup olmadýðýný kontrol et
                alreadyHasItem = CheckIfPlayerHasItem(player.gameObject);

                // Sadece yeteneðe sahip DEÐÝLSE satýn almasýna izin ver
                if (Input.GetKeyDown(KeyCode.E) && !alreadyHasItem)
                {
                    TryBuySkill(player.gameObject);
                }
            }
        }

        UpdateStoreUI(isAnyPlayerNear, alreadyHasItem);
    }

    // Oyuncunun child objelerini tarar ve bu prefabýn onda olup olmadýðýna bakar
    private bool CheckIfPlayerHasItem(GameObject playerObj)
    {
        if (skillPrefabToGive == null) return false;

        foreach (Transform child in playerObj.transform)
        {
            // Unity prefabý klonlayýnca sonuna (Clone) ekler, bu yüzden Contains ile arýyoruz
            if (child.name.Contains(skillPrefabToGive.name))
            {
                return true;
            }
        }
        return false;
    }

    private void UpdateStoreUI(bool isNear, bool hasItem)
    {
        if (storeText == null) return;

        if (!isNear)
        {
            storeText.text = itemName; // Oyuncu uzaktayken sadece isim
            return;
        }

        // Oyuncu yakýndaysa duruma göre ekraný güncelle
        if (hasItem)
        {
            storeText.text = $"[Zaten Sahipsin]\n<color=red>{itemName}</color>";
        }
        else
        {
            storeText.text = $"[E] {itemName} Al\n<color=yellow>{cost} Altýn</color>";
        }
    }

    private void TryBuySkill(GameObject playerObj)
    {
        // GameManager'a iþlemin adýný gönderiyoruz ki konsolda düzgün yazsýn
        string transactionReason = "Maðaza (" + itemName + ")";

        if (GameManager.Instance.TrySpendSharedGold(cost, transactionReason))
        {
            if (skillPrefabToGive != null)
            {
                // Skill'i oyuncuya ver
                Instantiate(skillPrefabToGive, playerObj.transform.position, Quaternion.identity, playerObj.transform);
                Debug.Log($"[MAÐAZA] {playerObj.name} oyuncusu {itemName} satýn aldý!");
            }

            // Eðer stant tek kullanýmlýksa tamamen kapat
            if (isSingleUse)
            {
                isSoldOut = true;
                if (storeText != null)
                {
                    storeText.text = "<color=gray>TÜKENDÝ</color>";
                }
            }
        }
    }
}