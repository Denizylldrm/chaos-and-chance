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

    [Header("Manuel Niþan Asistaný (TPP Kamera Rahatlýðý Ýçin)")]
    [Tooltip("Manuel ateþ ederken baktýðýn yöndeki düþmanlarýn yüksekliðine otomatik hizalanma açýsý")]
    public float manualAimAssistAngle = 20f;

    [Header("Referanslar")]
    [Tooltip("Merminin çýkacaðý namlu ucu")]
    public Transform firePoint;
    [Tooltip("Atýlacak mermi prefabý")]
    public GameObject projectilePrefab;

    private PlayerStats ownerStats;
    private float nextFireTime;
    private Transform currentTarget;

    private void Awake()
    {
        ownerStats = GetComponentInParent<PlayerStats>();
        if (firePoint == null) firePoint = transform;
    }

    private void Update()
    {
        if (ownerStats != null && ownerStats.isDead) return;

        float currentFireRate = fireRate * (ownerStats != null ? ownerStats.attackSpeedMultiplier : 1f);
        float fireCooldown = 1f / Mathf.Max(0.01f, currentFireRate);

        if (autoAimAndFire)
        {
            // MOD 1: Tam Otomatik (En yakýndaki düþmana döner ve ateþ eder)
            FindNearestEnemy();
            if (currentTarget != null)
            {
                Vector3 aimPoint = currentTarget.position + Vector3.up * 0.5f;
                transform.LookAt(aimPoint);

                if (Time.time >= nextFireTime)
                {
                    Shoot(aimPoint);
                    nextFireTime = Time.time + fireCooldown;
                }
            }
        }
        else
        {
            // MOD 2: Manuel Ateþ (Kamerayý istediðin kadar yukarýdan tutabilirsin)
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

    private Vector3 GetComfortableTPPAimPoint()
    {
        // 1. Kameranýn aþaðý/yukarý eðimini (Y eksenini) sýfýrlayýp sadece yatay bakýþ yönünü alýyoruz.
        // Böylece kamerayý tepeden tutsan bile mermiler yere saplanmaz, tam karþýya paralel gider.
        Vector3 flatCameraForward = Camera.main.transform.forward;
        flatCameraForward.y = 0f;

        if (flatCameraForward.sqrMagnitude < 0.001f)
        {
            flatCameraForward = transform.forward;
        }
        flatCameraForward.Normalize();

        // Varsayýlan hedef: Silahýn kendi yüksekliðinde, kameranýn baktýðý yönün 30 birim ilerisi
        Vector3 defaultAimPoint = firePoint.position + flatCameraForward * 30f;

        // 2. Akýllý Dikey Hizalama: Kamerayla baktýðýn koridorda bir düþman varsa mermiyi onun gövdesine hizala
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

        // Eðer baktýðýn yönde düþman varsa tam gövdesini hedefle (zýplarken bile vurur)
        if (assistedEnemy != null)
        {
            return assistedEnemy.position + Vector3.up * 0.5f;
        }

        return defaultAimPoint;
    }

    private void FindNearestEnemy()
    {
        Enemy[] enemies = FindObjectsByType<Enemy>(FindObjectsSortMode.None);
        float closestDistance = attackRange;
        Transform closestEnemy = null;

        foreach (Enemy enemy in enemies)
        {
            float dist = Vector3.Distance(transform.position, enemy.transform.position);
            if (dist <= closestDistance)
            {
                closestDistance = dist;
                closestEnemy = enemy.transform;
            }
        }

        currentTarget = closestEnemy;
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
}