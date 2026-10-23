using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
[RequireComponent(typeof(Rigidbody))]
public class Projectile : MonoBehaviour
{
    private float damage;
    private float speed;
    private float lifeTime = 4f;
    private bool hasHit = false;

    private Vector3 moveDirection;
    private Vector3 chaoticSpin; // Mermiye özel rastgele takla kuvveti

    public void Initialize(float projectileDamage, float projectileSpeed)
    {
        damage = projectileDamage;
        speed = projectileSpeed;

        moveDirection = transform.forward;

        // DÜZELTME 3: Sabit dönüþ yerine 3 eksende rastgele takla (Tumble)
        // Her fýrlatýlan muz/kart havada farklý þekilde dönecek
        float spinX = Random.Range(300f, 700f) * (Random.value > 0.5f ? 1 : -1);
        float spinY = Random.Range(-400f, 400f);
        float spinZ = Random.Range(-400f, 400f);
        chaoticSpin = new Vector3(spinX, spinY, spinZ);

        Rigidbody rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = true;

        SphereCollider col = GetComponent<SphereCollider>();
        col.isTrigger = true;

        Destroy(gameObject, lifeTime);
    }

    private void Update()
    {
        // Mermiyi düz rotasýnda ilerlet
        transform.position += moveDirection * speed * Time.deltaTime;

        // Rastgele taklalarýný attýr
        transform.Rotate(chaoticSpin * Time.deltaTime, Space.Self);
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
            Destroy(gameObject);
        }
    }
}