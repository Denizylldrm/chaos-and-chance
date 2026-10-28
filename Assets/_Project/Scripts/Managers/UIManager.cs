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
    public TextMeshProUGUI timerText;

    private PlayerStats localPlayer;

    private void Start()
    {
        FindLocalPlayer();
    }

    private void FindLocalPlayer()
    {
        PlayerStats[] allPlayers = FindObjectsByType<PlayerStats>(FindObjectsSortMode.None);
        foreach (PlayerStats p in allPlayers)
        {
            if (p.isLocalPlayer)
            {
                localPlayer = p;
                return;
            }
        }

        if (allPlayers.Length > 0)
        {
            localPlayer = allPlayers[0];
        }
    }

    private void Update()
    {
        if (localPlayer == null || !localPlayer.isLocalPlayer)
        {
            FindLocalPlayer();
        }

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

        if (GameManager.Instance != null && timerText != null)
        {
            int minutes = Mathf.FloorToInt(GameManager.Instance.survivalTime / 60f);
            int seconds = Mathf.FloorToInt(GameManager.Instance.survivalTime % 60f);
            timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
        }
    }
}