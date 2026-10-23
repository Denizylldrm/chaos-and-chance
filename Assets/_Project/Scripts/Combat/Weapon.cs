using UnityEngine;

public class Weapon : MonoBehaviour
{
    [Header("Silah Türü ve Modu")]
    public bool autoAimAndFire = true;

    [Header("Silah Ýstatistikleri")]
    public float baseDamage = 25f;
    public float fireRate = 2f;
    public float projectileSpeed = 25f;
    public float attackRange = 25f;

    [Header("Görüþ Açýsý Sýnýrý (Cone of Vision)")]
    public float maxTargetAngle = 60f;

    [Header("Manuel Niþan Asistaný")]
    public float manualAimAssistAngle = 20f;

    [Header("Referanslar")]
    public Transform firePoint;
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
            FindNearestEnemyInCone();

            if (currentTarget != null)
            {
                // Hedefin Göðsüne Niþan Al
                Vector3 aimPoint = currentTarget.position + Vector3.up * 1.2f;

                // KARAKTERÝ DÖNDÜRME KOMUTLARI TAMAMEN SÝLÝNDÝ. 
                // Karakter sadece hareket tuþlarýna itaat eder.

                if (Time.time >= nextFireTime)
                {
                    Shoot(aimPoint);
                    nextFireTime = Time.time + fireCooldown;
                }
            }
        }
        else
        {
            if (Camera.main != null)
            {
                Vector3 aimPoint = GetComfortableTPPAimPoint();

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

        // Karakterin o an yürüdüðü/baktýðý yönü merkez alýr
        Vector3 forwardDirection = transform.forward;

        foreach (Enemy enemy in enemies)
        {
            Vector3 dirToEnemy = enemy.transform.position - firePoint.position;
            float distance = dirToEnemy.magnitude;

            if (distance <= closestDistance)
            {
                Vector3 flatDirToEnemy = new Vector3(dirToEnemy.x, 0f, dirToEnemy.z).normalized;
                Vector3 flatForward = new Vector3(forwardDirection.x, 0f, forwardDirection.z).normalized;

                float angle = Vector3.Angle(flatForward, flatDirToEnemy);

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
            return assistedEnemy.position + Vector3.up * 1.2f;
        }

        return defaultAimPoint;
    }

    private void Shoot(Vector3 targetPoint)
    {
        if (projectilePrefab == null) return;

        // Merminin fýrlatýlacaðý yönü hesaplar (Mermi kendi baþýna hedefe döner)
        Vector3 direction = (targetPoint - firePoint.position).normalized;
        GameObject projObj = Instantiate(projectilePrefab, firePoint.position, Quaternion.LookRotation(direction));

        Projectile proj = projObj.GetComponent<Projectile>();
        if (proj == null) proj = projObj.AddComponent<Projectile>();

        float finalDamage = baseDamage * (ownerStats != null ? ownerStats.damageMultiplier : 1f);
        proj.Initialize(finalDamage, projectileSpeed);
    }
}