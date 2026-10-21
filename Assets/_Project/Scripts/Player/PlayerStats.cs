using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    [Header("Lobi Ayarlarý (1-4 Oyuncu Esnek Sistem)")]
    [Tooltip("Oyun baþladýðýnda boþ olan Player1..Player4 tag'ini otomatik alýr")]
    public string assignedPlayerTag = "";
    public bool isDead = false;

    [Header("Can Ayarlarý")]
    public float maxHealth = 100f;
    public float currentHealth = 100f;

    [Header("Hareket ve Zýplama Ayarlarý")]
    public float moveSpeed = 10f;
    public float jumpForce = 4f;
    public float jumpDistance = 8f;

    [Header("Silah ve Saldýrý Çarpanlarý")]
    public float damageMultiplier = 1f;
    public float attackSpeedMultiplier = 1f;

    private static readonly string[] lobbyTags = { "Player1", "Player2", "Player3", "Player4" };

    private void Awake()
    {
        ApplySelectedCharacter();
        currentHealth = maxHealth;
        AssignPlayerTag();
    }

    private void ApplySelectedCharacter()
    {
        // Eðer menüden bir karakter seçildiyse istatistiklerini ve rengini oyuncuya uygula
        if (GameSessionManager.Instance != null && GameSessionManager.Instance.selectedCharacter != null)
        {
            CharacterData data = GameSessionManager.Instance.selectedCharacter;
            maxHealth = data.baseMaxHealth;
            moveSpeed = data.baseMoveSpeed;
            jumpForce = data.baseJumpForce;
            jumpDistance = data.baseJumpDistance;
            damageMultiplier = data.baseDamageMultiplier;

            // Kapsülün (Visuals) rengini seçilen karakterin rengine boya
            MeshRenderer renderer = GetComponentInChildren<MeshRenderer>();
            if (renderer != null)
            {
                renderer.material.color = data.characterColor;
            }

            Debug.Log($"[KARAKTER YÜKLENDÝ] Seçilen Karakter: {data.characterName}");
        }
    }

    private void AssignPlayerTag()
    {
        foreach (string validTag in lobbyTags)
        {
            if (gameObject.tag == validTag)
            {
                assignedPlayerTag = validTag;
                return;
            }
        }

        foreach (string tagToCheck in lobbyTags)
        {
            GameObject existing = GameObject.FindGameObjectWithTag(tagToCheck);
            if (existing == null || existing == gameObject)
            {
                gameObject.tag = tagToCheck;
                assignedPlayerTag = tagToCheck;
                return;
            }
        }
    }

    public void TakeDamage(float damage)
    {
        if (isDead) return;

        currentHealth -= damage;
        if (currentHealth <= 0f)
        {
            currentHealth = 0f;
            Die();
        }
    }

    private void Die()
    {
        isDead = true;
        gameObject.tag = "Untagged";
        Debug.Log($"{assignedPlayerTag} öldü!");
    }

    public void AddGold(int amount)
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddSharedGold(amount);
        }
        else
        {
            Debug.LogWarning("Sahnede GameManager yok! Altýn havaya uçtu.");
        }
    }
}