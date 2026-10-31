using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Enemy : MonoBehaviour
{
    // OPTÝMÝZASYON: Sahnedeki tüm düþmanlarý FindObjectsByType kullanmadan takip eden statik liste
    public static readonly List<Enemy> ActiveEnemies = new List<Enemy>();

    [Header("Enemy Options")]
    [SerializeField] private float moveSpeed = 4f;
    public float maxHealth = 50f;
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

    [Header("Loot ve Görsel Efekt Ayarlarý")]
    [SerializeField] private GameObject gold;
    [Tooltip("Hasar alýndýðýnda çýkacak MegaBonk tarzý yazý prefabý")]
    public GameObject damagePopUpPrefab;

    [Header("Target Player Tags")]
    [SerializeField] private string[] playerTags = { "Player1", "Player2", "Player3", "Player4" };

    public static string ForcedTargetTag = "";

    private Transform currentTarget;
    private Rigidbody rb;
    private bool isDead = false;
    private bool hasInitialized = false;

    // Sürekli hasar (OrbitSkill gibi) vurulduðunda yazýlarý birleþtirmek için zamanlayýcý
    private float accumulatedPopupDamage = 0f;
    private float nextPopupTime = 0f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        currentHealth = maxHealth;
        hasInitialized = true;
    }

    private void OnEnable()
    {
        if (!ActiveEnemies.Contains(this))
            ActiveEnemies.Add(this);
    }

    private void OnDisable()
    {
        ActiveEnemies.Remove(this);
    }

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
            return armor / (armor + armorConstantK);
        else
            return -(-armor / (-armor + armorConstantK));
    }

    private void FixedUpdate()
    {
        if (isDead) return;

        UpdateTarget();
        MoveTorwardsTarget();
        TryAttackTarget();
    }

    public void TakeDamage(float rawDamage)
    {
        if (isDead) return;

        float mitigation = CalculateMitigation();
        float finalDamage = rawDamage * (1f - mitigation);
        currentHealth -= finalDamage;

        // Hasar yazýsýný göster (OrbitSkill gibi saniyede 60 kez vuran yetenekler için 0.15 sn'de bir toplu gösterir)
        accumulatedPopupDamage += finalDamage;
        if (Time.time >= nextPopupTime && accumulatedPopupDamage >= 1f)
        {
            SpawnDamagePopup(Mathf.RoundToInt(accumulatedPopupDamage));
            accumulatedPopupDamage = 0f;
            nextPopupTime = Time.time + 0.15f;
        }

        if (currentHealth <= 0f)
        {
            if (accumulatedPopupDamage >= 1f)
            {
                SpawnDamagePopup(Mathf.RoundToInt(accumulatedPopupDamage));
                accumulatedPopupDamage = 0f;
            }
            Die();
        }
    }

    private void SpawnDamagePopup(int damageValue)
    {
        if (damagePopUpPrefab == null || damageValue <= 0) return;

        Vector3 spawnPos = transform.position + Vector3.up * 1.8f + new Vector3(Random.Range(-0.3f, 0.3f), 0f, Random.Range(-0.3f, 0.3f));

        GameObject popupObj = ObjectPoolManager.Instance != null
            ? ObjectPoolManager.Instance.Spawn(damagePopUpPrefab, spawnPos, Quaternion.identity)
            : Instantiate(damagePopUpPrefab, spawnPos, Quaternion.identity);

        DamagePopUp popup = popupObj.GetComponent<DamagePopUp>();
        if (popup != null)
        {
            popup.Setup(damageValue);
        }
    }

    private void Die()
    {
        isDead = true;
        ActiveEnemies.Remove(this);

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