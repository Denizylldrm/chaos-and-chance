using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
[RequireComponent(typeof(Rigidbody))]
public class Projectile : MonoBehaviour
{
    [Header("Görsel Hareket Ayarý")]
    [Tooltip("Muz, kemik, midye için AÇIK; tabanca mermisi için KAPALI yapýn.")]
    public bool useChaoticSpin = true;
    public float lifeTime = 3.5f;

    private float damage;
    private float speed;
    private float lifeTimer;
    private bool hasHit = false;

    private Vector3 moveDirection;
    private Vector3 chaoticSpin;

    private Rigidbody rb;
    private SphereCollider col;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = true;

        col = GetComponent<SphereCollider>();
        col.isTrigger = true;
    }

    public void Initialize(float projectileDamage, float projectileSpeed)
    {
        damage = projectileDamage;
        speed = projectileSpeed;
        hasHit = false;
        lifeTimer = lifeTime;

        moveDirection = transform.forward;

        if (useChaoticSpin)
        {
            float spinX = Random.Range(300f, 700f) * (Random.value > 0.5f ? 1 : -1);
            float spinY = Random.Range(-400f, 400f);
            float spinZ = Random.Range(-400f, 400f);
            chaoticSpin = new Vector3(spinX, spinY, spinZ);
        }
        else
        {
            // Tabanca mermisi sadece kendi ekseni (Z) etrafýnda yiv hareketi yapar
            chaoticSpin = new Vector3(0f, 0f, 720f);
        }
    }

    private void Update()
    {
        // Mermiyi düz rotasýnda ilerlet
        transform.position += moveDirection * (speed * Time.deltaTime);

        // Dönüþ efektini uygula
        transform.Rotate(chaoticSpin * Time.deltaTime, Space.Self);

        // Süre dolduðunda Destroy etmek yerine havuza geri gönder
        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0f)
        {
            ReturnToPool();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasHit) return;

        if (other.CompareTag("Player1") || other.CompareTag("Player2") ||
            other.CompareTag("Player3") || other.CompareTag("Player4") ||
            other.GetComponentInParent<PlayerStats>() != null)
        {
            return;
        }

        Enemy enemy = other.GetComponentInParent<Enemy>();
        if (enemy != null)
        {
            hasHit = true;
            enemy.TakeDamage(damage);
            ReturnToPool();
        }
    }

    private void ReturnToPool()
    {
        if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.Despawn(gameObject);
        else
            Destroy(gameObject);
    }
}