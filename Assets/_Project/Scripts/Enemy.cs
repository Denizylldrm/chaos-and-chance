using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Enemy : MonoBehaviour
{
    [Header("Enemy Options")]
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private float maxHealth = 50f;
    [SerializeField] private float currentHealth;
    [SerializeField] private float armor = 0f;
    [SerializeField] private float armorConstantK = 100f;
    //zýrhýn engellediði hasar yüzdesi
    [SerializeField] private float damageMitigationPercent;

    [Header("Loot Ayarlarý")]
    [SerializeField] private GameObject gold;

    [Header("Target Player Tags")]
    [SerializeField] private string[] playerTags = { "Player1", "Player2", "Player3", "Player4" };

    // Jackpot makinesinden çýkan oyuncunun tagý yazýlacak.
    // Boþ (null veya "") olduðu sürece herkes en yakýnýndakini kovalar.
    public static string ForcedTargetTag = "";

    private Transform currentTarget;
    private Rigidbody rb;
    private bool isDead = false; //Ayný anda iki mermi yerse çift altýn düþmesini engeller
    private bool hasInitialized = false; // baþladýðý gibi ölmesini engelliyor.
    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        //Kapsül yürürken Devrilmemesi için x ve z'yi kilitleme kodu
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        currentHealth = maxHealth;
        hasInitialized = true;
    }
    //Ölüm Testi Current Healthý 0 yaparsan ölümü tetikler
    public void OnValidate()
    {
        //zýrhý deðiþtirdiðinde yüzdesel olarak karþýlýðýný hesaplama
        UpdateMitingationDisplay();

        if (Application.isPlaying && hasInitialized && currentHealth <= 0f && !isDead)
        {
            Die();
        }
    }
    private void UpdateMitingationDisplay()
    {
        if (armorConstantK <= 0f) armorConstantK = 100f;
        // formül: % == armor / (armor + k)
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
    }

    //silah veya mermiler bu fonksiyonu çaðýracak
    public void TakeDamage(float rawDamage)
    {
        if (isDead) return;

        float mitigation = CalculateMitigation();
        float finalDamage = rawDamage * (1f-mitigation);
        currentHealth -= finalDamage;
        Debug.Log($"Ham hasar: {rawDamage} | zýrh sonrasý net hasar: {finalDamage:F1} | Kalan Can: {currentHealth:F1}");
        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    private void Die()
    { 
        isDead = true;
        //Altýn düþürme kontrolü
        if(gold != null)
        {
            //yerin altýna kaçmamasý için olduðu son pozisyona 
            Instantiate(gold, transform.position, Quaternion.identity);
        }
        Destroy(transform.root.gameObject);
    }
    private void UpdateTarget()
    {
        //Jackpottan çýkan oyuncuya kilitlenme durumu
        if (!string.IsNullOrEmpty(ForcedTargetTag))
        {
            GameObject forcedPlayer = GameObject.FindGameObjectWithTag(ForcedTargetTag);
            if (forcedPlayer != null)
            {
                currentTarget = forcedPlayer.transform;
                return;
            }
        }
        //Normal akýþta listedeki taglara sahip oyunculardan en yakýný olaný bul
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
        if(currentTarget == null) return;

        //oyuncu zýplayýnca enemy havaya bakmamasý için y'yi sýfýrlama
        Vector3 direction = currentTarget.position - transform.position;
        direction.y = 0f;
        direction.Normalize();
        //y ekseninin yerçekimi hýzýný koruma
        Vector3 velocity = direction *moveSpeed;
        rb.linearVelocity = new Vector3(velocity.x, rb.linearVelocity.y, velocity.z);
        //Oyuncuya doðru yavaþça dön
        if(direction != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 10f * Time.fixedDeltaTime);
        }
    }
}
