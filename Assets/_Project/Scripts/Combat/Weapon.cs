using System.Collections;
using UnityEngine;
using static LocalizationManager;

public enum WeaponCharacterPreset
{
    Custom,
    Archaeologist,
    Archer,
    Chimpanzee,
    Diver,
    Knight,
    Magician,
    Soldier,
    Alien,
    Magma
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
    private Enemy currentTarget;
    private int targetLife;
    private bool waitForManualRelease;

    private void Awake()
    {
        ownerStats = GetComponentInParent<PlayerStats>();
        ResolveTrueWeaponTipFirePoint();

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

        if (checkName.Contains("magma") || checkName.Contains("pyro") || checkName.Contains("fire") || checkName.Contains("ates") || checkName.Contains("ateþ") || checkName.Contains("lav"))
            characterPreset = WeaponCharacterPreset.Magma;
        else if (checkName.Contains("alien") || checkName.Contains("uzay") || checkName.Contains("plazma"))
            characterPreset = WeaponCharacterPreset.Alien;
        else if (checkName.Contains("soldier") || checkName.Contains("asker"))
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

    // Eldeki mýzraðýn/asanýn (MagicStaff_Blue vb.) gerçek ucunu bulur ve FirePoint'i otomatik olarak asanýn ucuna kilitler!
    private void ResolveTrueWeaponTipFirePoint()
    {
        Transform[] allTransforms = transform.root.GetComponentsInChildren<Transform>(true);
        Transform bestFirePoint = null;
        Transform staffMeshTransform = null;
        int maxDepth = -1;

        for (int i = 0; i < allTransforms.Length; i++)
        {
            Transform t = allTransforms[i];
            if (t == null || t == transform.root) continue;

            string n = t.name.Trim();
            if (n.IndexOf("MagicStaff", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Staff", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Spear", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (t.GetComponent<MeshFilter>() != null || t.GetComponent<Renderer>() != null)
                {
                    staffMeshTransform = t;
                }
            }

            if (n.IndexOf("FirePoint", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Fire_Point", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Muzzle", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                int depth = 0;
                Transform p = t.parent;
                while (p != null) { depth++; p = p.parent; }

                if (depth > maxDepth)
                {
                    maxDepth = depth;
                    bestFirePoint = t;
                }
            }
        }

        // Eðer karakterde MagicStaff_Blue (Asa) varsa ve FirePoint asanýn içinde deðilse (Kök objede kalmýþsa),
        // asanýn Mesh sýnýrlarýndan en üst ucunu (Tip) bul ve FirePoint'i doðrudan asanýn ucuna baðla!
        if (staffMeshTransform != null && (bestFirePoint == null || !bestFirePoint.IsChildOf(staffMeshTransform)))
        {
            if (bestFirePoint == null)
            {
                GameObject fpObj = new GameObject("FirePoint_AutoStaffTip");
                bestFirePoint = fpObj.transform;
            }

            MeshFilter mf = staffMeshTransform.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                Bounds lb = mf.sharedMesh.bounds;
                Vector3 localTip = lb.center;

                // Asanýn en uzun eksenini tespit edip uç noktasýný hesapla
                if (lb.extents.y >= lb.extents.x && lb.extents.y >= lb.extents.z)
                    localTip += new Vector3(0f, lb.extents.y * 0.92f, 0f);
                else if (lb.extents.z >= lb.extents.x && lb.extents.z >= lb.extents.y)
                    localTip += new Vector3(0f, 0f, lb.extents.z * 0.92f);
                else
                    localTip += new Vector3(lb.extents.x * 0.92f, 0f, 0f);

                bestFirePoint.SetParent(staffMeshTransform, false);
                bestFirePoint.localPosition = localTip;
                bestFirePoint.localRotation = Quaternion.identity;
            }
            else
            {
                bestFirePoint.SetParent(staffMeshTransform, true);
            }
        }

        if (bestFirePoint != null)
        {
            firePoint = bestFirePoint;
        }
        else if (firePoint == null)
        {
            firePoint = transform;
        }
    }

    private Vector3 lateResolvedMuzzlePos;
    private int lastMuzzleResolveFrame = -1;

    private void LateUpdate()
    {
        if (firePoint != null)
        {
            lateResolvedMuzzlePos = firePoint.position;
            lastMuzzleResolveFrame = Time.frameCount;
        }
    }

    public void ApplyCharacterPreset(WeaponCharacterPreset preset)
    {
        minFireCooldown = 0.22f;
        useCooldownInSeconds = true;
        baseProjectileCount = 1;
        baseProjectileSize = 1f;

        switch (preset)
        {
            case WeaponCharacterPreset.Archaeologist:
                baseDamage = 30f;
                baseFireCooldown = 1.8f;
                fireRate = 2f;
                projectileSpeed = 15f;
                attackRange = 25f;
                isMeleeWeapon = false;
                break;

            case WeaponCharacterPreset.Archer:
                baseDamage = 30f;
                baseFireCooldown = 1.6f;
                fireRate = 2.2f;
                projectileSpeed = 30f;
                attackRange = 32f;
                isMeleeWeapon = false;
                break;

            case WeaponCharacterPreset.Chimpanzee:
                baseDamage = 24f;
                baseFireCooldown = 1.35f;
                fireRate = 2.5f;
                projectileSpeed = 18f;
                attackRange = 24f;
                isMeleeWeapon = false;
                break;

            case WeaponCharacterPreset.Diver:
                baseDamage = 36f;
                baseFireCooldown = 1.9f;
                fireRate = 1.8f;
                projectileSpeed = 16f;
                attackRange = 25f;
                baseProjectileSize = 1.2f;
                isMeleeWeapon = false;
                break;

            case WeaponCharacterPreset.Knight:
                baseDamage = 34f;
                baseFireCooldown = 1.4f;
                fireRate = 1.5f;
                projectileSpeed = 14f;
                attackRange = 7.5f;
                baseProjectileSize = 1.25f;
                isMeleeWeapon = true;
                break;

            case WeaponCharacterPreset.Magician:
                baseDamage = 20f;
                baseFireCooldown = 1.75f;
                fireRate = 2f;
                projectileSpeed = 15f;
                attackRange = 26f;
                baseProjectileCount = 2;
                isMeleeWeapon = false;
                break;

            case WeaponCharacterPreset.Soldier:
                baseDamage = 52f;
                baseFireCooldown = 2.8f;
                fireRate = 1.5f;
                projectileSpeed = 45f;
                attackRange = 35f;
                isMeleeWeapon = false;
                break;

            case WeaponCharacterPreset.Alien:
                 baseDamage = 30f;
                baseFireCooldown = 1.65f;
                fireRate = 2.0f;
                projectileSpeed = 28f;
                attackRange = 28f;
                baseProjectileSize = 0.32f;
                isMeleeWeapon = false;
                break;

            case WeaponCharacterPreset.Magma:
                baseDamage = 27f;
                baseFireCooldown = 1.75f;
                fireRate = 1.9f;
                projectileSpeed = 27f;
                attackRange = 27f;
                baseProjectileSize = 0.34f;
                isMeleeWeapon = false;
                break;
        }
    }

    public float GetCurrentFireCooldown()
    {
        float atkSpeedMult = ownerStats != null ? Mathf.Max(0.1f, ownerStats.EffectiveAttackSpeed) : 1f;
        float cdReduction = ownerStats != null ? ownerStats.fireCooldownReduction : 0f;

        if (useCooldownInSeconds)
        {
            float reducedBase = Mathf.Max(baseFireCooldown * 0.55f, baseFireCooldown - cdReduction);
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
        if (UIManager.IsOnlinePauseMenuOpen) waitForManualRelease = true;
        if (IsOwnerInSafeZone()) return;

        // ESC Duraklatma menüsü açýkken sol týkla butonlara basýldýðýnda silah ateþlemesin!
        if (EmoteWheelManager.IsWheelOpen || (UIManager.IsGamePausedOrModalOpen && !UIManager.IsOnlinePauseMenuOpen)) return;

        // Ayarlardaki Niþan Modunu (Auto Aim / Manual Aim) canlý senkronize et
        autoAimAndFire = !GameSettingsManager.IsManualAim;

        float fireCooldown = GetCurrentFireCooldown();

        if (autoAimAndFire)
        {
            if (Time.time >= nextFireTime)
            {
                FindNearestEnemyInCone();

                if (currentTarget != null)
                {
                    Vector3 aimPoint = isMeleeWeapon
                        ? currentTarget.transform.position + Vector3.up * 1.2f
                        : currentTarget.ProjectileAimPoint(1.2f);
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
            // MANUEL NÝÞAN MODU: Otomatik düþman kilitlemeyi sýfýrla, sol týk basýldýðýnda tam ekran ortasýndaki Crosshair'a ateþ et!
            currentTarget = null;
            if (UIManager.GameplayInputBlocked) return;
            if (waitForManualRelease)
            {
                waitForManualRelease = Input.GetMouseButton(0);
                return;
            }

            if (Camera.main != null && Input.GetMouseButton(0) && Time.time >= nextFireTime)
            {
                Vector3 aimPoint = GetComfortableTPPAimPoint();
                StartAttackSequence(aimPoint);
                nextFireTime = Time.time + fireCooldown;
                UIManager.NotifyManualShotFired();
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
        bool automaticBurst = autoAimAndFire;
        int pauseSequence = UIManager.OnlinePauseSequence;
        float maxAllowedInterval = fireCooldown / (count + 0.5f);
        float delay = Mathf.Min(burstInterval, maxAllowedInterval);

        for (int i = 0; i < count; i++)
        {
            if (IsOwnerInSafeZone()) yield break;
            if (UIManager.IsGamePausedOrModalOpen && (!UIManager.IsOnlinePauseMenuOpen || !autoAimAndFire)) yield break;
            if (!automaticBurst && pauseSequence != UIManager.OnlinePauseSequence) yield break;
            if (currentTarget && currentTarget.Flight && (currentTarget.IsDead || currentTarget.Flight.Life != targetLife))
                currentTarget = null;

            Vector3 aimPoint;
            if (!autoAimAndFire)
            {
                // Manuel niþanda her mermi o anki Crosshair noktasýna gider
                currentTarget = null;
                aimPoint = GetComfortableTPPAimPoint();
            }
            else if (isMeleeWeapon)
            {
                if (currentTarget != null)
                    aimPoint = currentTarget.transform.position + Vector3.up * 1.2f;
                else
                    aimPoint = firePoint.position + transform.forward * 5f;
            }
            else
            {
                if (currentTarget != null)
                    aimPoint = currentTarget.ProjectileAimPoint(1.2f);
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
        Enemy closestEnemy = null;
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

                // Sadece görüþ açýsýnda olan VE önünde duvar/engel OLMAYAN düþmaný hedef al!
                if (angle <= maxTargetAngle && HasClearLineOfSightToEnemy(enemy))
                {
                    closestDistance = distance;
                    closestEnemy = enemy;
                }
            }
        }

        currentTarget = closestEnemy;
        targetLife = closestEnemy && closestEnemy.Flight ? closestEnemy.Flight.Life : 0;
    }

    private bool HasClearLineOfSightToEnemy(Enemy enemy)
    {
        if (enemy == null) return false;

        Vector3 startPos = firePoint != null ? firePoint.position : (transform.position + Vector3.up * 1.1f);
        if (startPos.y < transform.position.y + 0.95f)
            startPos.y = transform.position.y + 0.95f;

        Vector3 targetPos = isMeleeWeapon
            ? enemy.transform.position + Vector3.up * 1.05f
            : enemy.ProjectileAimPoint(1.05f);
        Vector3 toTarget = targetPos - startPos;
        float dist = toTarget.magnitude;
        if (dist < 0.2f) return true;

        RaycastHit[] hits = Physics.RaycastAll(startPos, toTarget / dist, dist, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider c = hits[i].collider;
            if (c == null || c.isTrigger) continue;
            if (c.GetComponentInParent<PlayerStats>() != null) continue;
            if (c.GetComponentInParent<Enemy>() != null) continue;
            if (c.GetComponentInParent<Projectile>() != null) continue;
            if (c.GetComponentInParent<GoldPickup>() != null) continue;

            // Arada duvar, dað, rampa, zemin veya aðaç var -> Düþman görünmüyor!
            return false;
        }
        return true;
    }

    private Vector3 GetComfortableTPPAimPoint()
    {
        if (Camera.main == null)
            return firePoint.position + transform.forward * 30f;

        // Ekranýn tam ortasýndaki Crosshair'dan (0.5, 0.5) ileriye ýþýn gönder
        Ray centerRay = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (isMeleeWeapon)
        {
            Vector3 flatCamForward = centerRay.direction;
            flatCamForward.y = 0f;
            if (flatCamForward.sqrMagnitude < 0.001f) flatCamForward = transform.forward;
            return firePoint.position + flatCamForward.normalized * 6f;
        }

        Vector3 spawnPos = firePoint != null ? firePoint.position : (transform.position + Vector3.up * 1.1f);
        float camToPlayerDist = Vector3.Distance(Camera.main.transform.position, spawnPos);

        // 1. Crosshair'ýn tam üzerindeki düþmaný bul
        Enemy bestEnemyOnCrosshair = null;
        float bestPerpDist = 1.15f;
        float bestDistAlongRay = float.MaxValue;

        for (int i = 0; i < Enemy.ActiveEnemies.Count; i++)
        {
            Enemy e = Enemy.ActiveEnemies[i];
            if (e == null) continue;

            Vector3 enemyChest = e.ProjectileAimPoint(1.05f);
            Vector3 toEnemy = enemyChest - centerRay.origin;
            float proj = Vector3.Dot(toEnemy, centerRay.direction);

            if (proj <= camToPlayerDist || proj > attackRange + 20f) continue;

            Vector3 closestPointOnRay = centerRay.origin + centerRay.direction * proj;
            float perpDist = Vector3.Distance(enemyChest, closestPointOnRay);

            if (proj >= bestDistAlongRay) continue;
            if (perpDist > bestPerpDist && !e.AimRayHitsBoss(centerRay, proj)) continue;
            if ((e.isBoss || e.Flight) && !HasClearLineOfSightToEnemy(e)) continue;

            bestPerpDist = Mathf.Min(bestPerpDist, perpDist);
            bestDistAlongRay = proj;
            bestEnemyOnCrosshair = e;
        }

        if (bestEnemyOnCrosshair != null)
        {
            return bestEnemyOnCrosshair.ProjectileAimPoint(1.05f);
        }

        // 2. Crosshair boþluða veya zemine bakýyorsa tam o noktaya niþan al
        RaycastHit[] hits = Physics.RaycastAll(centerRay, 150f, ~0, QueryTriggerInteraction.Ignore);
        float closestDist = float.MaxValue;
        Vector3 targetPoint = centerRay.GetPoint(60f);

        for (int i = 0; i < hits.Length; i++)
        {
            RaycastHit h = hits[i];
            if (h.collider == null) continue;
            if (h.distance < camToPlayerDist + 1.5f) continue;
            if (h.collider.GetComponentInParent<PlayerStats>() != null) continue;
            if (h.collider.GetComponentInParent<Projectile>() != null) continue;

            if (h.distance < closestDist)
            {
                closestDist = h.distance;
                targetPoint = h.point;
            }
        }

        // Zemine çarparsa merminin hemen önünde topraða gömülmemesi için yerden 0.85m (iskelet gövde hizasý) yukarýda tut
        if (targetPoint.y < transform.position.y + 0.85f)
        {
            targetPoint.y = transform.position.y + 0.85f;
        }

        return targetPoint;
    }

    private void ShootSingle(Vector3 targetPoint)
    {
        if (projectilePrefab == null || IsOwnerInSafeZone()) return;

        if (firePoint == null || firePoint == transform || firePoint == transform.root)
        {
            ResolveTrueWeaponTipFirePoint();
        }

        Vector3 spawnPos;
        if (firePoint != null && firePoint != transform && firePoint != transform.root)
        {
            spawnPos = (Time.frameCount - lastMuzzleResolveFrame <= 1) ? lateResolvedMuzzlePos : firePoint.position;
        }
        else
        {
            spawnPos = transform.position + Vector3.up * 1.15f + transform.forward * 0.45f;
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

        projObj.transform.position = spawnPos;

        Projectile proj = projObj.GetComponent<Projectile>();
        if (proj == null) proj = projObj.AddComponent<Projectile>();

        if (characterPreset == WeaponCharacterPreset.Alien)
        {
            proj.useChaoticSpin = false;
            proj.flyStraightWithAxialSpin = false;
            proj.useBlueLaserTrail = true;
            proj.isMagmaFireProjectile = false;
            proj.hasAreaDamage = true;
            proj.explosionRadius = 3.2f;
            proj.explosionDamageRatio = 0.75f;
            proj.InflictBurnOnHit = false;
        }
        else if (characterPreset == WeaponCharacterPreset.Magma)
        {
            proj.useChaoticSpin = false;
            proj.flyStraightWithAxialSpin = false;
            proj.useBlueLaserTrail = false;
            proj.isMagmaFireProjectile = true;
            proj.hasAreaDamage = true;
            proj.explosionRadius = 3.2f;
            proj.explosionDamageRatio = 0.75f;
            proj.InflictBurnOnHit = true;
            proj.burnDuration = 1.55f; // Çok uzun sürmez, kýsa sürede vurup biter
        }

        float finalDamage = baseDamage * (ownerStats != null ? ownerStats.EffectiveDamage : 1f);
        float finalSize = baseProjectileSize * (ownerStats != null ? ownerStats.projectileSizeMultiplier : 1f);
        float speedMult = ownerStats != null ? ownerStats.projectileSpeedMultiplier : 1f;
        int bounces = ownerStats != null ? ownerStats.GetTotalRicochetBounces() : 0;

        Enemy targetEnemy = isMeleeWeapon ? null : currentTarget;

        proj.SetOwner(ownerStats, bounces, targetEnemy);
        proj.Initialize(finalDamage, projectileSpeed, finalSize, speedMult);

        if (ownerStats == null || ownerStats.isLocalPlayer)
        {
            AudioManager.PlayWeaponAttack(characterPreset, isMeleeWeapon);
        }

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

        if (characterPreset == WeaponCharacterPreset.Alien)
        {
            proj.useChaoticSpin = false;
            proj.flyStraightWithAxialSpin = false;
            proj.useBlueLaserTrail = true;
            proj.hasAreaDamage = true;
            proj.explosionRadius = 3.2f;
        }

        else if (characterPreset == WeaponCharacterPreset.Magma)
        {
            proj.useChaoticSpin = false;
            proj.flyStraightWithAxialSpin = false;
            proj.isMagmaFireProjectile = true;
            proj.hasAreaDamage = true;
            proj.explosionRadius = 2.8f;
            proj.InflictBurnOnHit = true;
        }

        proj.SetOwner(ownerStats, bounces, null, true);
        proj.Initialize(dmg, spd, size, spdMult);
    }


    private Transform FindChildRecursive(Transform parent, string targetName)
    {
        if (parent == null) return null;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform ch = parent.GetChild(i);
            if (string.Equals(ch.name, targetName, System.StringComparison.OrdinalIgnoreCase))
                return ch;
            Transform found = FindChildRecursive(ch, targetName);
            if (found != null) return found;
        }
        return null;
    }
}