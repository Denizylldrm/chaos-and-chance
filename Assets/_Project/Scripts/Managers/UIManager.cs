using UnityEngine;
using UnityEngine.UI;
using TMPro; // Unity'nin yeni nesil yüksek çözünürlüklü yazý sistemi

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
        // Sahnedeki (senin kontrol ettiðin) kendi oyuncunu bulur
        localPlayer = FindFirstObjectByType<PlayerStats>();
    }

    private void Update()
    {
        // Ortak Kasa Güncellemesi (GameManager'dan anlýk çeker)
        if (GameManager.Instance != null && sharedGoldText != null)
        {
            sharedGoldText.text = "ORTAK KASA: " + GameManager.Instance.sharedGold.ToString();
        }

        // Can Barý Güncellemesi (Kendi PlayerStats'ýndan anlýk çeker)
        if (localPlayer != null && healthBar != null)
        {
            healthBar.maxValue = localPlayer.maxHealth;
            healthBar.value = localPlayer.currentHealth;

            if (healthText != null)
            {
                // Can küsuratlýysa (Örn: 99.5) ekranda tam sayý (100) göstersin diye CeilToInt kullanýyoruz
                healthText.text = Mathf.CeilToInt(localPlayer.currentHealth).ToString() + " / " + localPlayer.maxHealth.ToString();
            }
        }
    }
}