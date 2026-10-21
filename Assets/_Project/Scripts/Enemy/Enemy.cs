using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Enemy : MonoBehaviour
{
    [Header("Enemy Options")]
    [SerializeField] private float moveSpeed = 4f;
    public float maxHealth = 50f; // Spawner eriþebilsin diye public yapýldý
    public float currentHealth;

    [Header("Zýrh Ayarlarý (Arkadaþýnýn Sistemi)")]
    public float armor = 0f;
    [SerializeField] private float armorConstantK = 100f;
    [SerializeField] private float damageMitigationPercent;

    [Header("Saldýrý Ayarlarý")]
    public float attackDamage = 15f;
    [SerializeField] private float attackRange = 1.6f;
    [SerializeField] private float attackCooldown = 1f;
    private float nextAttackTime = 0f;

    [Header("Loot Ayarlarý")]
    [SerializeField] private GameObject gold;

    [Header("Target Player Tags")]
    [SerializeField] private string[] playerTags = { "Player1", "Player2", "Player3", "Player4" };

    public static string ForcedTargetTag = "";

    private Transform currentTarget;
    private Rigidbody rb;
    private bool isDead = false;
    private bool hasInitialized = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        currentHealth = maxHealth;
        hasInitialized = true;
    }

    // --- Spawner'ýn Düþmaný Güçlendireceði Fonksiyon ---
    public void InitializeDifficulty(float extraHealth, float extraDamage, float extraArmor, float extraSpeed)
    {
        maxHealth += extraHealth;
        currentHealth = maxHealth;
        attackDamage += extraDamage;
        armor += extraArmor;
        moveSpeed += extraSpeed;

        UpdateMitingationDisplay();
    }

    public void OnValidate()
    {
        UpdateMitingationDisplay();
        if (Application.isPlaying && hasInitialized && currentHealth <= 0f && !isDead)
        {
            Die();
        }
    }

    private void UpdateMitingationDisplay()
    {
        if (armorConstantK <= 0f) armorConstantK = 100f;
        float mitigation = CalculateMitigation();
        damageMitigationPercent = Mathf.Round(mitigation * 100f);
    }

    public float CalculateMitigation()
    {
        if (armor >= 0f)
        {
            return armor / (armor + armorConstantK);
        }
        else
        {
            return -(-armor / (-armor + armorConstantK));
        }
    }

    private void FixedUpdate()
    {
        if (isDead) return;

        UpdateTarget();
        MoveTorwardsTarget();
        TryAttackTarget(); // Bizim eklediðimiz saldýrý kontrolü
    }

    public void TakeDamage(float rawDamage)
    {
        if (isDead) return;

        float mitigation = CalculateMitigation();
        float finalDamage = rawDamage * (1f - mitigation);
        currentHealth -= finalDamage;

        // Debug.Log($"Ham hasar: {rawDamage} | Zýrh sonrasý net hasar: {finalDamage:F1} | Kalan Can: {currentHealth:F1}");

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        isDead = true;
        if (gold != null)
        {
            Instantiate(gold, transform.position, Quaternion.identity);
        }
        Destroy(transform.root.gameObject);
    }

    private void UpdateTarget()
    {
        if (!string.IsNullOrEmpty(ForcedTargetTag))
        {
            GameObject forcedPlayer = GameObject.FindGameObjectWithTag(ForcedTargetTag);
            if (forcedPlayer != null)
            {
                currentTarget = forcedPlayer.transform;
                return;
            }
        }

        float closestDistance = Mathf.Infinity;
        Transform closestPlayer = null;

        foreach (string tag in playerTags)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag(tag);
            if (playerObj != null)
            {
                float distance = Vector3.Distance(transform.position, playerObj.transform.position);
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestPlayer = playerObj.transform;
                }
            }
        }
        currentTarget = closestPlayer;
    }

    private void MoveTorwardsTarget()
    {
        if (currentTarget == null) return;

        Vector3 direction = currentTarget.position - transform.position;
        direction.y = 0f;

        if (direction.magnitude <= attackRange * 0.7f)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            return;
        }

        direction.Normalize();
        Vector3 velocity = direction * moveSpeed;
        rb.linearVelocity = new Vector3(velocity.x, rb.linearVelocity.y, velocity.z);

        if (direction != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 10f * Time.fixedDeltaTime);
        }
    }

    private void TryAttackTarget()
    {
        if (currentTarget == null) return;

        float distanceToTarget = Vector3.Distance(transform.position, currentTarget.position);

        if (distanceToTarget <= attackRange && Time.time >= nextAttackTime)
        {
            PlayerStats targetStats = currentTarget.GetComponentInParent<PlayerStats>();
            if (targetStats != null && !targetStats.isDead)
            {
                targetStats.TakeDamage(attackDamage);
                nextAttackTime = Time.time + attackCooldown;
            }
        }
    }
}