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

    [Header("Oyun Sayacý")]
    public TextMeshProUGUI timerText; // EKRANDAKÝ SÜRE YAZISI

    private PlayerStats localPlayer;

    private void Start()
    {
        localPlayer = FindFirstObjectByType<PlayerStats>();
    }

    private void Update()
    {
        if (GameManager.Instance != null && sharedGoldText != null)
        {
            sharedGoldText.text = LocalizationManager.Get("UI_SHARED_GOLD", GameManager.Instance.sharedGold);
        }

        if (localPlayer != null && healthBar != null)
        {
            healthBar.maxValue = localPlayer.maxHealth;
            healthBar.value = localPlayer.currentHealth;

            if (healthText != null)
            {
                healthText.text = Mathf.CeilToInt(localPlayer.currentHealth).ToString() + " / " + localPlayer.maxHealth.ToString();
            }
        }

        // Sayacý MM:SS (Dakika:Saniye) formatýnda ekrana yazdýr
        if (GameManager.Instance != null && timerText != null)
        {
            int minutes = Mathf.FloorToInt(GameManager.Instance.survivalTime / 60f);
            int seconds = Mathf.FloorToInt(GameManager.Instance.survivalTime % 60f);
            timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
        }
    }
}