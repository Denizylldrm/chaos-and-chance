using UnityEngine;

public class Weapon : MonoBehaviour
{
    [Header("Silah Türü ve Modu")]
    [Tooltip("Açýksa en yakýn düþmana otomatik ateþ eder. Kapalýysa Sol Týk ile kameranýn baktýðý yöne ateþ eder.")]
    public bool autoAimAndFire = true;

    [Header("Silah Ýstatistikleri (Inspector'dan Ayarla)")]
    public float baseDamage = 25f;
    [Tooltip("Saniyede kaç mermi atacaðý")]
    public float fireRate = 2f;
    public float projectileSpeed = 25f;
    public float attackRange = 25f;

    [Header("Görüþ Açýsý Sýnýrý (Cone of Vision)")]
    [Tooltip("Karakterin önündeki kaç derecelik alana ateþ edebileceði (Örn: 60 yazarsan saða 60, sola 60 toplam 120 derecelik bir koni olur)")]
    public float maxTargetAngle = 60f;
    [Tooltip("Silah hedef yokken varsayýlan düz pozisyonuna ne kadar hýzlý dönsün?")]
    public float returnSpeed = 10f;

    [Header("Manuel Niþan Asistaný (TPP Kamera Rahatlýðý Ýçin)")]
    public float manualAimAssistAngle = 20f;

    [Header("Referanslar")]
    [Tooltip("Merminin çýkacaðý namlu ucu")]
    public Transform firePoint;
    [Tooltip("Atýlacak mermi prefabý")]
    public GameObject projectilePrefab;

    private PlayerStats ownerStats;
    private float nextFireTime;
    private Transform currentTarget;
    private Quaternion defaultLocalRotation;

    private void Awake()
    {
        ownerStats = GetComponentInParent<PlayerStats>();
        if (firePoint == null) firePoint = transform;

        // Silahýn baþlangýçtaki düz bakýþ açýsýný kaydet
        defaultLocalRotation = transform.localRotation;
    }

    private void Update()
    {
        if (ownerStats != null && ownerStats.isDead) return;

        float currentFireRate = fireRate * (ownerStats != null ? ownerStats.attackSpeedMultiplier : 1f);
        float fireCooldown = 1f / Mathf.Max(0.01f, currentFireRate);

        if (autoAimAndFire)
        {
            // Yeni Cone of Vision (Görüþ Konisi) Taramasý
            FindNearestEnemyInCone();

            if (currentTarget != null)
            {
                // Silah hedefe anýnda ýþýnlanmak yerine yumuþakça (Slerp) döner, titremeyi önler
                Vector3 aimPoint = currentTarget.position + Vector3.up * 0.5f;
                Vector3 directionToAim = aimPoint - transform.position;

                if (directionToAim != Vector3.zero)
                {
                    Quaternion targetRotation = Quaternion.LookRotation(directionToAim);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 15f * Time.deltaTime);
                }

                if (Time.time >= nextFireTime)
                {
                    Shoot(aimPoint);
                    nextFireTime = Time.time + fireCooldown;
                }
            }
            else
            {
                // Hedef yoksa veya menzilden çýktýysa, silah yavaþça kameranýn/karakterin önüne düzeltilir
                transform.localRotation = Quaternion.Slerp(transform.localRotation, defaultLocalRotation, returnSpeed * Time.deltaTime);
            }
        }
        else
        {
            // Manuel ateþ modu (Mevcut hali korundu)
            if (Camera.main != null)
            {
                Vector3 aimPoint = GetComfortableTPPAimPoint();
                transform.LookAt(aimPoint);

                if (Input.GetMouseButton(0) && Time.time >= nextFireTime)
                {
                    Shoot(aimPoint);
                    nextFireTime = Time.time + fireCooldown;
                }
            }
        }
    }

    private void FindNearestEnemyInCone()
    {
        Enemy[] enemies = FindObjectsByType<Enemy>(FindObjectsSortMode.None);
        float closestDistance = attackRange;
        Transform closestEnemy = null;

        // Silahýn namlusu sürekli döndüðü için, açýyý hesaplarken karakterin gövdesinin baktýðý yönü baz alýyoruz.
        Vector3 forwardDirection = ownerStats != null ? ownerStats.transform.forward : transform.parent.forward;

        foreach (Enemy enemy in enemies)
        {
            Vector3 dirToEnemy = enemy.transform.position - firePoint.position;
            float distance = dirToEnemy.magnitude;

            if (distance <= closestDistance)
            {
                Vector3 flatDirToEnemy = new Vector3(dirToEnemy.x, 0f, dirToEnemy.z).normalized;
                Vector3 flatForward = new Vector3(forwardDirection.x, 0f, forwardDirection.z).normalized;

                // Karakterin baktýðý yön ile düþmanýn olduðu yön arasýndaki açýyý hesapla
                float angle = Vector3.Angle(flatForward, flatDirToEnemy);

                // Düþman eðer maxTargetAngle (Örn: 60 derece) sýnýrý içindeyse hedef kabul et
                if (angle <= maxTargetAngle)
                {
                    closestDistance = distance;
                    closestEnemy = enemy.transform;
                }
            }
        }

        currentTarget = closestEnemy;
    }

    private Vector3 GetComfortableTPPAimPoint()
    {
        Vector3 flatCameraForward = Camera.main.transform.forward;
        flatCameraForward.y = 0f;

        if (flatCameraForward.sqrMagnitude < 0.001f)
        {
            flatCameraForward = transform.forward;
        }
        flatCameraForward.Normalize();

        Vector3 defaultAimPoint = firePoint.position + flatCameraForward * 30f;
        Enemy[] enemies = FindObjectsByType<Enemy>(FindObjectsSortMode.None);
        float bestAngle = manualAimAssistAngle;
        Transform assistedEnemy = null;

        foreach (Enemy enemy in enemies)
        {
            Vector3 dirToEnemy = enemy.transform.position - firePoint.position;
            float distance = dirToEnemy.magnitude;

            if (distance <= attackRange)
            {
                Vector3 flatDirToEnemy = new Vector3(dirToEnemy.x, 0f, dirToEnemy.z).normalized;
                float angle = Vector3.Angle(flatCameraForward, flatDirToEnemy);

                if (angle < bestAngle)
                {
                    bestAngle = angle;
                    assistedEnemy = enemy.transform;
                }
            }
        }

        if (assistedEnemy != null)
        {
            return assistedEnemy.position + Vector3.up * 0.5f;
        }

        return defaultAimPoint;
    }

    private void Shoot(Vector3 targetPoint)
    {
        if (projectilePrefab == null) return;

        Vector3 direction = (targetPoint - firePoint.position).normalized;
        GameObject projObj = Instantiate(projectilePrefab, firePoint.position, Quaternion.LookRotation(direction));

        Projectile proj = projObj.GetComponent<Projectile>();
        if (proj == null) proj = projObj.AddComponent<Projectile>();

        float finalDamage = baseDamage * (ownerStats != null ? ownerStats.damageMultiplier : 1f);
        proj.Initialize(finalDamage, projectileSpeed);
    }

    // --- PROFESYONEL VÝZUALÝZASYON (Sadece Editörde Görünür) ---
    private void OnDrawGizmosSelected()
    {
        if (firePoint == null) return;

        // Karakterin yönünü bul
        Transform referenceTransform = transform.parent != null ? transform.parent : transform;
        Vector3 forward = referenceTransform.forward * attackRange;

        // Sað ve Sol sýnýr çizgilerini hesapla
        Quaternion leftRayRotation = Quaternion.Euler(0, -maxTargetAngle, 0);
        Quaternion rightRayRotation = Quaternion.Euler(0, maxTargetAngle, 0);

        Vector3 leftRayDirection = leftRayRotation * forward;
        Vector3 rightRayDirection = rightRayRotation * forward;

        // Koninin sýnýrlarýný kýrmýzý çizgilerle çiz
        Gizmos.color = new Color(1f, 0f, 0f, 0.4f);
        Gizmos.DrawRay(firePoint.position, leftRayDirection);
        Gizmos.DrawRay(firePoint.position, rightRayDirection);
        Gizmos.DrawRay(firePoint.position, forward);
    }
}