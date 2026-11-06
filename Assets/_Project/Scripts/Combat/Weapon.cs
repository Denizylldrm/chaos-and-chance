using System.Collections;
using UnityEngine;

public enum WeaponCharacterPreset
{
    Custom,
    Archaeologist,
    Archer,
    Chimpanzee,
    Diver,
    Knight,
    Magician,
    Soldier
}

public class Weapon : MonoBehaviour
{
    [Header("Karaktere Özel Otomatik Silah Profili")]
    [Tooltip("Karakterin adýna göre (Archaeologist, Archer, Chimpanzee, Diver, Knight, Magician, Soldier) istatistikleri otomatik atar")]
    public bool autoDetectCharacterPreset = true;
    public WeaponCharacterPreset characterPreset = WeaponCharacterPreset.Custom;

    [Header("Silah Türü ve Modu")]
    public bool autoAimAndFire = true;
    [Tooltip("Þövalye gibi yakýn dövüþ karakterleri için AÇIN. Menzilli karakterlerde KAPALI kalsýn.")]
    public bool isMeleeWeapon = false;
    [Tooltip("Yakýn dövüþte menzilde düþman olmasa bile MegaBonk gibi önüne doðru sürekli kýlýç savursun mu?")]
    public bool alwaysSwingMelee = true;

    [Header("Silah Ýstatistikleri")]
    public float baseDamage = 25f;
    [Tooltip("Açýksa atýþ hýzýný baseFireCooldown (Saniye) deðerine göre hesaplar")]
    public bool useCooldownInSeconds = true;
    [Tooltip("Baþlangýçta kaç saniyede bir ateþ etsin? (Soldier: 4, Diðerleri: 2)")]
    public float baseFireCooldown = 2.0f;
    [Tooltip("Tüm karakterler için minimum atýþ cooldown sýnýrý (0.22)")]
    public float minFireCooldown = 0.22f;
    public float fireRate = 2f;
    public float projectileSpeed = 12f;
    public float attackRange = 25f;

    [Header("Çoklu Atýþ / Savurma ve Boyut Ayarlarý")]
    public int baseProjectileCount = 1;
    public float baseProjectileSize = 1f;
    public float burstInterval = 0.12f;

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

        if (autoDetectCharacterPreset)
        {
            DetectAndApplyPresetFromHierarchy();
        }
        else if (characterPreset != WeaponCharacterPreset.Custom)
        {
            ApplyCharacterPreset(characterPreset);
        }
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    private void OnValidate()
    {
        if (autoDetectCharacterPreset)
        {
            DetectAndApplyPresetFromHierarchy();
        }
        else if (characterPreset != WeaponCharacterPreset.Custom)
        {
            ApplyCharacterPreset(characterPreset);
        }
    }

    [ContextMenu("Karakter Adýndan Silah Deðerlerini Otomatik Algýla ve Doldur")]
    public void DetectAndApplyPresetFromHierarchy()
    {
        string checkName = transform.root.name.ToLowerInvariant();

        if (checkName.Contains("soldier") || checkName.Contains("asker"))
            characterPreset = WeaponCharacterPreset.Soldier;
        else if (checkName.Contains("archer") || checkName.Contains("okcu") || checkName.Contains("okçu") || checkName.Contains("bow"))
            characterPreset = WeaponCharacterPreset.Archer;
        else if (checkName.Contains("knight") || checkName.Contains("sovalye") || checkName.Contains("þövalye") || checkName.Contains("tank") || isMeleeWeapon)
            characterPreset = WeaponCharacterPreset.Knight;
        else if (checkName.Contains("chimp") || checkName.Contains("sempanze") || checkName.Contains("þempanze") || checkName.Contains("monkey") || checkName.Contains("maymun") || checkName.Contains("muz"))
            characterPreset = WeaponCharacterPreset.Chimpanzee;
        else if (checkName.Contains("diver") || checkName.Contains("dalgic") || checkName.Contains("dalgýç"))
            characterPreset = WeaponCharacterPreset.Diver;
        else if (checkName.Contains("magic") || checkName.Contains("mage") || checkName.Contains("buyucu") || checkName.Contains("büyücü") || checkName.Contains("wizard"))
            characterPreset = WeaponCharacterPreset.Magician;
        else if (checkName.Contains("arch") || checkName.Contains("arkeolog"))
            characterPreset = WeaponCharacterPreset.Archaeologist;

        if (characterPreset != WeaponCharacterPreset.Custom)
        {
            ApplyCharacterPreset(characterPreset);
        }
    }

    public void ApplyCharacterPreset(WeaponCharacterPreset preset)
    {
        minFireCooldown = 0.22f;
        useCooldownInSeconds = true;

        switch (preset)
        {
            case WeaponCharacterPreset.Archaeologist:
                baseDamage = 25f;
                baseFireCooldown = 2f;
                fireRate = 2f;
                projectileSpeed = 12f;
                attackRange = 25f;
                isMeleeWeapon = false;
                break;

            case WeaponCharacterPreset.Archer:
                baseDamage = 25f;
                baseFireCooldown = 2f;
                fireRate = 2f;
                projectileSpeed = 25f;
                attackRange = 25f;
                isMeleeWeapon = false;
                break;

            case WeaponCharacterPreset.Chimpanzee:
                baseDamage = 25f;
                baseFireCooldown = 2f;
                fireRate = 2f;
                projectileSpeed = 12f;
                attackRange = 25f;
                isMeleeWeapon = false;
                break;

            case WeaponCharacterPreset.Diver:
                baseDamage = 25f;
                baseFireCooldown = 2f;
                fireRate = 2f;
                projectileSpeed = 12f;
                attackRange = 25f;
                isMeleeWeapon = false;
                break;

            case WeaponCharacterPreset.Knight:
                baseDamage = 25f;
                baseFireCooldown = 2f;
                fireRate = 1.2f;
                projectileSpeed = 12f;
                attackRange = 6f;
                isMeleeWeapon = true;
                break;

            case WeaponCharacterPreset.Magician:
                baseDamage = 25f;
                baseFireCooldown = 2f;
                fireRate = 2f;
                projectileSpeed = 12f;
                attackRange = 25f;
                isMeleeWeapon = false;
                break;

            case WeaponCharacterPreset.Soldier:
                baseDamage = 25f;
                baseFireCooldown = 4f;
                fireRate = 2f;
                projectileSpeed = 40f;
                attackRange = 25f;
                isMeleeWeapon = false;
                break;
        }
    }

    public float GetCurrentFireCooldown()
    {
        float atkSpeedMult = ownerStats != null ? Mathf.Max(0.1f, ownerStats.attackSpeedMultiplier) : 1f;
        float cdReduction = ownerStats != null ? ownerStats.fireCooldownReduction : 0f;

        if (useCooldownInSeconds)
        {
            float reducedBase = Mathf.Max(minFireCooldown, baseFireCooldown - cdReduction);
            return Mathf.Max(minFireCooldown, reducedBase / atkSpeedMult);
        }
        else
        {
            float currentRate = fireRate * atkSpeedMult;
            float rawCd = 1f / Mathf.Max(0.01f, currentRate);
            return Mathf.Max(minFireCooldown, rawCd - cdReduction);
        }
    }

    private bool IsOwnerInSafeZone()
    {
        // Oyuncu yerdeyse (knockdown), ölüyse, yerden kalkýyorsa veya güvenli bölgedeyse ASLA ateþ edemez!
        if (ownerStats != null && (ownerStats.IsIncapacitated || ownerStats.isInSafeZone))
            return true;

        Vector3 checkPos = ownerStats != null ? ownerStats.transform.position : transform.position;
        return MarketSafeZone.IsPositionInAnySafeZone(checkPos);
    }


    private void Update()
    {
        if (ownerStats != null && !ownerStats.isLocalPlayer && NetworkManager.Instance != null && NetworkManager.Instance.isNetworkActive) return;
        if (IsOwnerInSafeZone()) return;

        float fireCooldown = GetCurrentFireCooldown();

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
        if (IsOwnerInSafeZone()) return;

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
        float fireCooldown = GetCurrentFireCooldown();
        float maxAllowedInterval = fireCooldown / (count + 0.5f);
        float delay = Mathf.Min(burstInterval, maxAllowedInterval);

        for (int i = 0; i < count; i++)
        {
            if (IsOwnerInSafeZone()) yield break;

            Vector3 aimPoint;
            if (isMeleeWeapon)
            {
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
        if (projectilePrefab == null || IsOwnerInSafeZone()) return;

        Vector3 spawnPos = firePoint != null ? firePoint.position : (transform.position + Vector3.up * 1.1f);
        float minSpawnY = transform.position.y + 0.95f;
        if (spawnPos.y < minSpawnY)
        {
            spawnPos.y = minSpawnY;
        }

        Vector3 direction = (targetPoint - spawnPos);
        if (isMeleeWeapon)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f) direction = transform.forward;
        }
        else if (direction.sqrMagnitude < 0.001f)
        {
            direction = transform.forward;
        }
        direction.Normalize();

        Quaternion rot = Quaternion.LookRotation(direction);

        GameObject projObj = ObjectPoolManager.Instance != null
            ? ObjectPoolManager.Instance.Spawn(projectilePrefab, spawnPos, rot)
            : Instantiate(projectilePrefab, spawnPos, rot);

        Projectile proj = projObj.GetComponent<Projectile>();
        if (proj == null) proj = projObj.AddComponent<Projectile>();

        float finalDamage = baseDamage * (ownerStats != null ? ownerStats.damageMultiplier : 1f);
        float finalSize = baseProjectileSize * (ownerStats != null ? ownerStats.projectileSizeMultiplier : 1f);
        float speedMult = ownerStats != null ? ownerStats.projectileSpeedMultiplier : 1f;
        int bounces = ownerStats != null ? ownerStats.GetTotalRicochetBounces() : 0;

        Enemy targetEnemy = (!isMeleeWeapon && currentTarget != null) ? currentTarget.GetComponentInParent<Enemy>() : null;

        proj.SetOwner(ownerStats, bounces, targetEnemy);
        proj.Initialize(finalDamage, projectileSpeed, finalSize, speedMult);

        if (ownerStats != null && ownerStats.isLocalPlayer && NetworkManager.Instance != null)
        {
            NetworkManager.Instance.BroadcastWeaponFire(ownerStats.playerSlotIndex, spawnPos, direction, finalDamage, projectileSpeed, finalSize, speedMult, bounces);
        }
    }

    public void SpawnNetworkProjectileVisual(Vector3 spawnPos, Vector3 direction, float dmg, float spd, float size, float spdMult, int bounces)
    {
        if (projectilePrefab == null) return;
        Quaternion rot = Quaternion.LookRotation(direction.sqrMagnitude > 0.001f ? direction : transform.forward);
        GameObject projObj = ObjectPoolManager.Instance != null
            ? ObjectPoolManager.Instance.Spawn(projectilePrefab, spawnPos, rot)
            : Instantiate(projectilePrefab, spawnPos, rot);

        Projectile proj = projObj.GetComponent<Projectile>();
        if (proj == null) proj = projObj.AddComponent<Projectile>();

        proj.SetOwner(ownerStats, bounces, null, true);
        proj.Initialize(dmg, spd, size, spdMult);
    }


}