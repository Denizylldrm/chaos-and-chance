using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    [Header("Lobi ve Çok Oyunculu Kimliði (1-4 Oyuncu)")]
    [Tooltip("Bu bilgisayardan kontrol edilen ana oyuncu mu?")]
    public bool isLocalPlayer = true;
    public int playerSlotIndex = 0;
    public string assignedPlayerTag = "";
    public bool isDead = false;

    [Header("Can Ayarlarý")]
    public float maxHealth = 100f;
    public float currentHealth = 100f;

    [Header("Hareket ve Zýplama Ayarlarý")]
    public float moveSpeed = 10f;
    public float jumpForce = 4f;
    public float jumpDistance = 8f;

    [Header("Silah ve Saldýrý Çarpanlarý (Geliþtirilebilir)")]
    public float damageMultiplier = 1f;
    public float attackSpeedMultiplier = 1f;
    [Tooltip("Ekstra mermi veya kýlýç savurma sayýsý (0 = 1 adet, +2 = 3 adet fýrlatýr/savurur)")]
    public int bonusProjectileCount = 0;
    [Tooltip("Mermilerin veya kýlýç dalgasýnýn ileriye doðru büyüklük çarpaný")]
    public float projectileSizeMultiplier = 1f;
    [Tooltip("Mermi gidiþ hýzý veya kýlýç savurma hýzý çarpaný")]
    public float projectileSpeedMultiplier = 1f;

    private static readonly string[] lobbyTags = { "Player1", "Player2", "Player3", "Player4" };
    private bool initializedExternally = false;

    private void Awake()
    {
        if (!initializedExternally)
        {
            ApplySelectedCharacter();
            currentHealth = maxHealth;
            AssignPlayerTag();
        }
    }

    public void InitializeForSlot(CharacterData data, int slotIndex, bool isLocal)
    {
        initializedExternally = true;
        playerSlotIndex = Mathf.Clamp(slotIndex, 0, 3);
        isLocalPlayer = isLocal;

        if (data != null)
        {
            maxHealth = data.baseMaxHealth;
            moveSpeed = data.baseMoveSpeed;
            jumpForce = data.baseJumpForce;
            jumpDistance = data.baseJumpDistance;
            damageMultiplier = data.baseDamageMultiplier;
        }

        currentHealth = maxHealth;

        string targetTag = lobbyTags[playerSlotIndex];
        gameObject.tag = targetTag;
        assignedPlayerTag = targetTag;
    }

    private void ApplySelectedCharacter()
    {
        if (GameSessionManager.Instance != null && GameSessionManager.Instance.selectedCharacter != null)
        {
            CharacterData data = GameSessionManager.Instance.selectedCharacter;
            maxHealth = data.baseMaxHealth;
            moveSpeed = data.baseMoveSpeed;
            jumpForce = data.baseJumpForce;
            jumpDistance = data.baseJumpDistance;
            damageMultiplier = data.baseDamageMultiplier;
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