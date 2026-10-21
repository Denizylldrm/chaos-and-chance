using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class OrbitSkill : MonoBehaviour
{
    [Header("Yetenek Ayarlarý")]
    public float damage = 20f;
    public float rotationSpeed = 150f;
    [Tooltip("Ayný düþmana kaç saniyede bir hasar vurabilir? (Sürekli vurmasýný engeller)")]
    public float hitCooldown = 0.5f;

    private void Awake()
    {
        // Tetikleyici olduðundan emin ol
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    private void Update()
    {
        // Oyuncunun etrafýnda fýrýl fýrýl dön
        transform.Rotate(Vector3.up * rotationSpeed * Time.deltaTime);
    }

    private void OnTriggerStay(Collider other)
    {
        // Çarptýðý þey düþman mý?
        Enemy enemy = other.GetComponentInParent<Enemy>();
        if (enemy != null)
        {
            // Zamanlayýcýyý Enemy üzerinde basitçe tutmak için TakeDamage'ý doðrudan çaðýrýyoruz.
            // Düþman bu hasarý yiyecek.
            enemy.TakeDamage(damage * Time.deltaTime * 2f); // Saniyede 40 hasar (DPS)
        }
    }
}