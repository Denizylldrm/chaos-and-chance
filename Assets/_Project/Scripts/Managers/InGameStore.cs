using UnityEngine;
using TMPro;

public class InGameStore : MonoBehaviour
{
    [Header("Maðaza Ayarlarý")]
    public string itemName = "Yörünge Kalkaný";
    [Tooltip("Çoklu dil anahtarý (Örn: ITEM_ORBIT_SHIELD)")]
    public string itemNameKey = "ITEM_ORBIT_SHIELD";
    public int cost = 50;
    public GameObject skillPrefabToGive;
    public float interactRange = 3f;

    [Header("Stok Ayarý")]
    public bool isSingleUse = false;
    private bool isSoldOut = false;

    [Header("UI Görseli")]
    public TextMeshPro storeText;

    private void Update()
    {
        if (isSoldOut)
        {
            if (storeText != null) storeText.text = LocalizationManager.Get("STORE_SOLD_OUT");
            return;
        }

        bool isAnyPlayerNear = false;
        bool alreadyHasItem = false;

        PlayerStats[] players = FindObjectsByType<PlayerStats>(FindObjectsSortMode.None);

        foreach (var player in players)
        {
            if (player.isDead) continue;

            float distance = Vector3.Distance(transform.position, player.transform.position);
            if (distance <= interactRange)
            {
                isAnyPlayerNear = true;
                alreadyHasItem = CheckIfPlayerHasItem(player.gameObject);

                if (Input.GetKeyDown(KeyCode.E) && !alreadyHasItem)
                {
                    TryBuySkill(player.gameObject);
                }
            }
        }

        UpdateStoreUI(isAnyPlayerNear, alreadyHasItem);
    }

    private string GetLocalizedItemName()
    {
        return !string.IsNullOrEmpty(itemNameKey) ? LocalizationManager.Get(itemNameKey) : itemName;
    }

    private bool CheckIfPlayerHasItem(GameObject playerObj)
    {
        if (skillPrefabToGive == null) return false;

        foreach (Transform child in playerObj.transform)
        {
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

        string localizedName = GetLocalizedItemName();

        if (!isNear)
        {
            storeText.text = localizedName;
            return;
        }

        if (hasItem)
        {
            storeText.text = LocalizationManager.Get("STORE_ALREADY_OWNED", localizedName);
        }
        else
        {
            storeText.text = LocalizationManager.Get("STORE_BUY_PROMPT", localizedName, cost);
        }
    }

    private void TryBuySkill(GameObject playerObj)
    {
        string transactionReason = "Store (" + GetLocalizedItemName() + ")";

        if (GameManager.Instance.TrySpendSharedGold(cost, transactionReason))
        {
            if (skillPrefabToGive != null)
            {
                Instantiate(skillPrefabToGive, playerObj.transform.position, Quaternion.identity, playerObj.transform);
            }

            if (isSingleUse)
            {
                isSoldOut = true;
            }
        }
    }
}