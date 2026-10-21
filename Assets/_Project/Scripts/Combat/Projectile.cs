using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
[RequireComponent(typeof(Rigidbody))]
public class Projectile : MonoBehaviour
{
    private float damage;
    private float speed;
    private float lifeTime = 4f;
    private bool hasHit = false;

    public void Initialize(float projectileDamage, float projectileSpeed)
    {
        damage = projectileDamage;
        speed = projectileSpeed;

        // Merminin fizik ayarlarýný otomatik garantile (Bug önleyici)
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = true;

        SphereCollider col = GetComponent<SphereCollider>();
        col.isTrigger = true;

        Destroy(gameObject, lifeTime);
    }

    private void Update()
    {
        // Mermiyi baktýðý yöne doðru ilerlet
        transform.position += transform.forward * speed * Time.deltaTime;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasHit) return;

        // Oyuncularýn kendisine veya lobideki arkadaþlarýna (Player1..4) çarpmasýný yoksay
        if (other.CompareTag("Player1") || other.CompareTag("Player2") ||
            other.CompareTag("Player3") || other.CompareTag("Player4") ||
            other.GetComponentInParent<PlayerStats>() != null)
        {
            return;
        }

        // Çarptýðý objede veya onun üst objesinde arkadaþýnýn yazdýðý Enemy scripti var mý?
        Enemy enemy = other.GetComponentInParent<Enemy>();
        if (enemy != null)
        {
            hasHit = true;
            enemy.TakeDamage(damage); // Enemy.cs içindeki TakeDamage fonksiyonunu çaðýrýr
            Destroy(gameObject);
        }
    }
}