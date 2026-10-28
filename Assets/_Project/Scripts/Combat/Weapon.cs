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
            // OPTÝMÝZASYON: Sadece ateþ etme sýrasý geldiðinde hedef ara!
            if (Time.time >= nextFireTime)
            {
                FindNearestEnemyInCone();

                if (currentTarget != null)
                {
                    Vector3 aimPoint = currentTarget.position + Vector3.up * 1.2f;
                    Shoot(aimPoint);
                    nextFireTime = Time.time + fireCooldown;
                }
                else
                {
                    // Hedef yoksa her frame sahneyi taramamak için 0.1 saniye bekle
                    nextFireTime = Time.time + 0.1f;
                }
            }
        }
        else
        {
            if (Camera.main != null && Input.GetMouseButton(0) && Time.time >= nextFireTime)
            {
                Vector3 aimPoint = GetComfortableTPPAimPoint();
                Shoot(aimPoint);
                nextFireTime = Time.time + fireCooldown;
            }
        }
    }

    private void FindNearestEnemyInCone()
    {
        float closestDistance = attackRange;
        Transform closestEnemy = null;
        Vector3 forwardDirection = transform.forward;
        Vector3 flatForward = new Vector3(forwardDirection.x, 0f, forwardDirection.z).normalized;

        foreach (Enemy enemy in Enemy.ActiveEnemies)
        {
            if (enemy == null) continue;

            Vector3 dirToEnemy = enemy.transform.position - firePoint.position;
            float distance = dirToEnemy.magnitude;

            if (distance <= closestDistance)
            {
                Vector3 flatDirToEnemy = new Vector3(dirToEnemy.x, 0f, dirToEnemy.z).normalized;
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
            flatCameraForward = transform.forward;

        flatCameraForward.Normalize();

        Vector3 defaultAimPoint = firePoint.position + flatCameraForward * 30f;
        float bestAngle = manualAimAssistAngle;
        Transform assistedEnemy = null;

        foreach (Enemy enemy in Enemy.ActiveEnemies)
        {
            if (enemy == null) continue;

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
            return assistedEnemy.position + Vector3.up * 1.2f;

        return defaultAimPoint;
    }

    private void Shoot(Vector3 targetPoint)
    {
        if (projectilePrefab == null) return;

        Vector3 direction = (targetPoint - firePoint.position).normalized;
        Quaternion rot = Quaternion.LookRotation(direction);

        GameObject projObj = ObjectPoolManager.Instance != null
            ? ObjectPoolManager.Instance.Spawn(projectilePrefab, firePoint.position, rot)
            : Instantiate(projectilePrefab, firePoint.position, rot);

        Projectile proj = projObj.GetComponent<Projectile>();
        if (proj == null) proj = projObj.AddComponent<Projectile>();

        float finalDamage = baseDamage * (ownerStats != null ? ownerStats.damageMultiplier : 1f);
        proj.Initialize(finalDamage, projectileSpeed);
    }
}