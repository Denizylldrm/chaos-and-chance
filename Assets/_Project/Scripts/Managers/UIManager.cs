using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager : MonoBehaviour
{
    [Header("Ortak Kasa (Jackpot)")]
    public TextMeshProUGUI sharedGoldText;

    [Header("Kiþisel Can Göstergesi")]
    public Slider healthBar;
    public TextMeshProUGUI healthText;

    private PlayerStats localPlayer;

    private void Start()
    {
        localPlayer = FindFirstObjectByType<PlayerStats>();
    }

    private void Update()
    {
        // Ortak Kasa Güncellemesi (Seçili dile göre "ORTAK KASA: 10" veya "SHARED GOLD: 10" yazar)
        if (GameManager.Instance != null && sharedGoldText != null)
        {
            sharedGoldText.text = LocalizationManager.Get("UI_SHARED_GOLD", GameManager.Instance.sharedGold);
        }

        // Can Barý Güncellemesi
        if (localPlayer != null && healthBar != null)
        {
            healthBar.maxValue = localPlayer.maxHealth;
            healthBar.value = localPlayer.currentHealth;

            if (healthText != null)
            {
                healthText.text = Mathf.CeilToInt(localPlayer.currentHealth).ToString() + " / " + localPlayer.maxHealth.ToString();
            }
        }
    }
}