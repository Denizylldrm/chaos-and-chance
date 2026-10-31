using System.Collections;
using UnityEngine;

public class Weapon : MonoBehaviour
{
    [Header("Silah Türü ve Modu")]
    public bool autoAimAndFire = true;
    [Tooltip("Þövalye gibi yakýn dövüþ karakterleri için AÇIN. Menzilli karakterlerde KAPALI kalsýn.")]
    public bool isMeleeWeapon = false;
    [Tooltip("Yakýn dövüþte menzilde düþman olmasa bile MegaBonk gibi önüne doðru sürekli kýlýç savursun mu?")]
    public bool alwaysSwingMelee = true;

    [Header("Silah Ýstatistikleri")]
    public float baseDamage = 25f;
    public float fireRate = 2f;
    public float projectileSpeed = 25f;
    public float attackRange = 25f;

    [Header("Çoklu Atýþ / Savurma ve Boyut Ayarlarý")]
    [Tooltip("Silahýn baþlangýçtaki mermi veya kýlýç savurma sayýsý")]
    public int baseProjectileCount = 1;
    [Tooltip("Silahýn baþlangýçtaki mermi veya kýlýç dalgasý boyutu")]
    public float baseProjectileSize = 1f;
    [Tooltip("Birden fazla mermi/kýlýç atýlýrken aralarýndaki seri atýþ süresi (saniye)")]
    public float burstInterval = 0.09f;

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
            if (Time.time >= nextFireTime)
            {
                FindNearestEnemyInCone();

                if (currentTarget != null)
                {
                    Vector3 aimPoint = currentTarget.position + Vector3.up * 1.2f;
                    StartAttackSequence(aimPoint);
                    nextFireTime = Time.time + fireCooldown;
                }
                else if (isMeleeWeapon && alwaysSwingMelee)
                {
                    // Yakýn dövüþçü (Þövalye) baktýðý yöne doðru kýlýcýný savurur
                    Vector3 forwardPoint = firePoint.position + transform.forward * 5f;
                    StartAttackSequence(forwardPoint);
                    nextFireTime = Time.time + fireCooldown;
                }
                else
                {
                    nextFireTime = Time.time + 0.1f;
                }
            }
        }
        else
        {
            if (Camera.main != null && Input.GetMouseButton(0) && Time.time >= nextFireTime)
            {
                Vector3 aimPoint = GetComfortableTPPAimPoint();
                StartAttackSequence(aimPoint);
                nextFireTime = Time.time + fireCooldown;
            }
        }
    }

    private void StartAttackSequence(Vector3 initialAimPoint)
    {
        int totalCount = Mathf.Max(1, baseProjectileCount + (ownerStats != null ? ownerStats.bonusProjectileCount : 0));

        if (totalCount == 1)
        {
            ShootSingle(initialAimPoint);
        }
        else
        {
            StartCoroutine(BurstShootRoutine(totalCount));
        }
    }

    private IEnumerator BurstShootRoutine(int count)
    {
        float currentFireRate = fireRate * (ownerStats != null ? ownerStats.attackSpeedMultiplier : 1f);
        // Çoklu savurmalarýn toplam süresi bir sonraki ana saldýrý süresini taþmasýn
        float maxAllowedInterval = (1f / Mathf.Max(0.1f, currentFireRate)) / (count + 0.5f);
        float delay = Mathf.Min(burstInterval, maxAllowedInterval);

        for (int i = 0; i < count; i++)
        {
            if (ownerStats != null && ownerStats.isDead) yield break;

            Vector3 aimPoint;
            if (isMeleeWeapon)
            {
                // Þövalye her savurmada o an nereye bakýyorsa (veya hedef neredeyse) oraya savurur
                if (currentTarget != null)
                    aimPoint = currentTarget.position + Vector3.up * 1.2f;
                else
                    aimPoint = firePoint.position + transform.forward * 5f;
            }
            else
            {
                if (currentTarget != null)
                    aimPoint = currentTarget.position + Vector3.up * 1.2f;
                else
                    aimPoint = firePoint.position + transform.forward * 20f;
            }

            ShootSingle(aimPoint);

            if (i < count - 1)
            {
                yield return new WaitForSeconds(delay);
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

    private void ShootSingle(Vector3 targetPoint)
    {
        if (projectilePrefab == null) return;

        Vector3 direction = (targetPoint - firePoint.position);
        if (isMeleeWeapon)
        {
            // Kýlýç dalgasýnýn yere paralel (yatay) çýkmasýný garantile
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f) direction = transform.forward;
        }
        direction.Normalize();

        Quaternion rot = Quaternion.LookRotation(direction);

        GameObject projObj = ObjectPoolManager.Instance != null
            ? ObjectPoolManager.Instance.Spawn(projectilePrefab, firePoint.position, rot)
            : Instantiate(projectilePrefab, firePoint.position, rot);

        Projectile proj = projObj.GetComponent<Projectile>();
        if (proj == null) proj = projObj.AddComponent<Projectile>();

        float finalDamage = baseDamage * (ownerStats != null ? ownerStats.damageMultiplier : 1f);
        float finalSize = baseProjectileSize * (ownerStats != null ? ownerStats.projectileSizeMultiplier : 1f);
        float speedMult = ownerStats != null ? ownerStats.projectileSpeedMultiplier : 1f;

        proj.Initialize(finalDamage, projectileSpeed, finalSize, speedMult);
    }
}