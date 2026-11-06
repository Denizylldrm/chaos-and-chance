using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class PassiveAuraSkill : MonoBehaviour
{
    [Header("Pasif Alan / Aura Yetenek Ayarlarý")]
    public float damage = 20f;
    public float rotationSpeed = 150f;
    public float hitCooldown = 0.5f;

    private PlayerStats cachedOwner;

    private void Awake()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;
        cachedOwner = GetComponentInParent<PlayerStats>();
    }

    private void Update()
    {
        transform.Rotate(Vector3.up * rotationSpeed * Time.deltaTime);
    }

    private void OnTriggerStay(Collider other)
    {
        if (cachedOwner == null)
            cachedOwner = GetComponentInParent<PlayerStats>();

        // isDead yerine IsIncapacitated kullanýyoruz ki yerdeyken aura da hasar vermesin
        if (cachedOwner != null && (cachedOwner.IsIncapacitated || cachedOwner.isInSafeZone))
            return;

        Enemy enemy = other.GetComponentInParent<Enemy>();
        if (enemy != null)
        {
            float dmg = damage * Time.deltaTime * 2f;
            if (enemy.isElite && cachedOwner != null)
            {
                dmg *= cachedOwner.eliteDamageMultiplier;
            }

            enemy.TakeDamage(dmg, cachedOwner);
            if (cachedOwner != null) cachedOwner.OnDealDamage(dmg);
        }
    }
}

// Geriye dönük uyumluluk köprüsü (Diðer scriptlerin veya prefablarýn hata vermesini %100 engeller)
public class OrbitSkill : PassiveAuraSkill { }