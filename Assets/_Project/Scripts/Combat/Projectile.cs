using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
[RequireComponent(typeof(Rigidbody))]
public class Projectile : MonoBehaviour
{
    [Header("Model Yön Düzeltmesi (Yan Giden Oklar Ýçin)")]
    public Vector3 modelRotationOffset = Vector3.zero;

    [Header("Görsel Hareket Ayarý (Menzilli Silahlar)")]
    public bool useChaoticSpin = true;
    public float lifeTime = 4.5f;

    [Header("Ok ve Mermi Ayarlarý (Uçuþ)")]
    public bool flyStraightWithAxialSpin = false;
    public float axialSpinSpeed = 1000f;

    [Header("Mermi Sekmesi (Ricochet) ve Hedef Takip Ayarlarý")]
    public float bounceSearchRadius = 20f;
    public float minFlightHeight = 0.85f;

    [Header("Yakýn Dövüþ / Kýlýç Savurma Modu (MegaBonk Tarzý)")]
    public bool isMeleeSlash = false;
    public bool autoGenerateCrescentMesh = true;
    public float slashSweepAngle = 110f;
    public Color slashColor = new Color(0.65f, 0.92f, 1f, 0.95f);

    [HideInInspector] public bool isVisualOnly = false;

    [Header("Alan Hasarý (AoE) ve Mavi Plazma Patlamasý (Alien Karakteri)")]
    public bool hasAreaDamage = false;
    public float explosionRadius = 3.6f;
    public float explosionDamageRatio = 0.75f;
    public bool useBlueLaserTrail = false;
    private static ParticleSystem sharedBlueAoEPS;

    [Header("Magma Alev Patlamasý ve Yanma (Burn DoT) Ayarlarý")]
    public bool isMagmaFireProjectile = false;
    public bool InflictBurnOnHit = false;
    [Tooltip("Her 0.5 saniyede bir vuracaðý yanma hasarýnýn ana mermi hasarýna oraný (0.14 = %14, dengeli)")]
    public float burnTickDamageRatio = 0.14f;
    public float burnDuration = 2.5f;

    private static readonly Queue<GameObject> blueAoESpherePool = new Queue<GameObject>();
    private static Mesh sharedSphereMesh;
    private static Material sharedBlueAoEMaterial;

    private float damage;
    private float speed;
    private float lifeTimer;
    private float currentMaxLifeTime;
    private bool hasHit = false;
    private int remainingBounces = 0;

    private Vector3 moveDirection;
    private Vector3 chaoticSpin;
    private Vector3 baseScale;

    private Quaternion slashCenterRotation;
    private readonly HashSet<Enemy> hitEnemiesInSlash = new HashSet<Enemy>();

    private PlayerStats ownerStats;
    private Enemy trackedTarget;
    private Rigidbody rb;
    private SphereCollider col;
    private bool crescentCreated = false;
    private TrailRenderer projectileTrail;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = true;

        col = GetComponent<SphereCollider>();
        col.isTrigger = true;
        if (col.radius < 0.35f) col.radius = 0.45f;

        Collider[] allCols = GetComponentsInChildren<Collider>(true);
        foreach (Collider c in allCols)
        {
            if (c != null) c.isTrigger = true;
        }

        if (!isMeleeSlash)
        {
            CenterProjectileMeshesToOrigin();
        }

        baseScale = transform.localScale;

        if (isMeleeSlash && autoGenerateCrescentMesh)
        {
            EnsureCrescentVisualExists();
        }

        if (!isMeleeSlash)
        {
            EnsureProjectileTrailExists();
        }
    }

    public void SetOwner(PlayerStats owner, int ricochetBounces = 0, Enemy initialTarget = null, bool visualOnly = false)
    {
        ownerStats = owner;
        remainingBounces = Mathf.Max(0, ricochetBounces);
        trackedTarget = initialTarget;
        isVisualOnly = visualOnly;
    }

    // Mavi yýldýz modelinin pivot kayýklýðýný (ýþýnýn aþaðýdan ayrý gitmesini) %100 çözen otomatik merkezleyici!
    private void CenterProjectileMeshesToOrigin()
    {
        MeshFilter[] filters = GetComponentsInChildren<MeshFilter>(true);
        foreach (MeshFilter mf in filters)
        {
            if (mf == null || mf.sharedMesh == null) continue;

            if (mf.transform != transform)
            {
                mf.transform.localPosition = -mf.sharedMesh.bounds.center;
            }
            else if (mf.sharedMesh.bounds.center.sqrMagnitude > 0.001f)
            {
                // Eðer Mesh doðrudan ana objedeyse ve merkezi kayýksa, alt objeye taþýyýp tam (0,0,0)'a oturt!
                MeshRenderer mr = GetComponent<MeshRenderer>();
                GameObject centeredChild = new GameObject("CenteredProjectileMesh");
                centeredChild.transform.SetParent(transform, false);
                centeredChild.transform.localRotation = Quaternion.identity;
                centeredChild.transform.localScale = Vector3.one;

                MeshFilter childMf = centeredChild.AddComponent<MeshFilter>();
                childMf.sharedMesh = mf.sharedMesh;

                if (mr != null)
                {
                    MeshRenderer childMr = centeredChild.AddComponent<MeshRenderer>();
                    childMr.sharedMaterials = mr.sharedMaterials;
                    childMr.shadowCastingMode = mr.shadowCastingMode;
                    childMr.receiveShadows = mr.receiveShadows;
                    mr.enabled = false;
                }

                centeredChild.transform.localPosition = -mf.sharedMesh.bounds.center;
            }
        }
    }

    public void Initialize(float projectileDamage, float projectileSpeed)
    {
        Initialize(projectileDamage, projectileSpeed, 1f, 1f);
    }

    public void Initialize(float projectileDamage, float projectileSpeed, float sizeMultiplier, float speedMultiplier)
    {
        damage = projectileDamage;
        speed = projectileSpeed * speedMultiplier;
        hasHit = false;
        hitEnemiesInSlash.Clear();

        moveDirection = transform.forward;
        if (moveDirection.sqrMagnitude < 0.001f) moveDirection = Vector3.forward;
        moveDirection.Normalize();

        slashCenterRotation = Quaternion.LookRotation(moveDirection, Vector3.up);

        if (!isMeleeSlash)
        {
            transform.rotation = slashCenterRotation;
            if (modelRotationOffset != Vector3.zero)
            {
                transform.rotation *= Quaternion.Euler(modelRotationOffset);
            }
        }

        float safeSize = Mathf.Max(0.05f, sizeMultiplier);

        if (isMeleeSlash)
        {
            if (autoGenerateCrescentMesh && !crescentCreated)
            {
                EnsureCrescentVisualExists();
            }

            currentMaxLifeTime = Mathf.Max(0.08f, lifeTime / Mathf.Max(0.5f, speedMultiplier));
            lifeTimer = currentMaxLifeTime;

            transform.localScale = new Vector3(baseScale.x * safeSize, baseScale.y, baseScale.z * safeSize);

            float startYaw = slashSweepAngle * 0.5f;
            transform.rotation = slashCenterRotation * Quaternion.Euler(0f, startYaw, 0f);
        }
        else
        {
            currentMaxLifeTime = lifeTime;
            lifeTimer = currentMaxLifeTime;

            // Merminin FirePoint (Asa ucu) pozisyonunu ASLA deðiþtirme, olduðu yerden çýksýn!
            transform.localScale = baseScale * safeSize;

            if (useChaoticSpin && !useBlueLaserTrail && !isMagmaFireProjectile)
            {
                float spinX = Random.Range(300f, 700f) * (Random.value > 0.5f ? 1 : -1);
                float spinY = Random.Range(-400f, 400f);
                float spinZ = Random.Range(-400f, 400f);
                chaoticSpin = new Vector3(spinX, spinY, spinZ);
            }
            else
            {
                chaoticSpin = Vector3.zero;
            }
        }

        if (projectileTrail != null && !isMeleeSlash)
        {
            UpdateTrailColorAndWidth(safeSize);
            projectileTrail.Clear();
        }
    }

    private void Update()
    {
        if (ownerStats != null && (ownerStats.isInSafeZone || MarketSafeZone.IsPositionInAnySafeZone(ownerStats.transform.position)))
        {
            ReturnToPool();
            return;
        }

        if (isMeleeSlash)
        {
            transform.position += moveDirection * (speed * Time.deltaTime);

            float progress = 1f - Mathf.Clamp01(lifeTimer / currentMaxLifeTime);
            float currentYaw = Mathf.Lerp(slashSweepAngle * 0.5f, -slashSweepAngle * 0.5f, progress);
            transform.rotation = slashCenterRotation * Quaternion.Euler(0f, currentYaw, 0f);
        }
        else
        {
            if (trackedTarget != null && !hitEnemiesInSlash.Contains(trackedTarget))
            {
                Vector3 targetCenter = trackedTarget.transform.position + Vector3.up * 1.0f;
                Vector3 toTarget = targetCenter - transform.position;
                if (toTarget.sqrMagnitude > 0.001f)
                {
                    moveDirection = Vector3.Slerp(moveDirection, toTarget.normalized, 18f * Time.deltaTime).normalized;
                }
            }

            Vector3 prevPos = transform.position;
            float stepDist = speed * Time.deltaTime;
            Vector3 nextPos = prevPos + moveDirection * stepDist;

            // DUVAR, DAÐ, TAÞ VE ZEMÝN ÇARPIÞMA KONTROLÜ:
            if (CheckEnvironmentObstacleHit(prevPos, moveDirection, stepDist))
            {
                if (hasAreaDamage)
                {
                    TriggerBlueAreaExplosion(transform.position, null);
                }
                hasHit = true;
                ReturnToPool();
                return;
            }

            transform.position = nextPos;

            if (useChaoticSpin)
            {
                transform.Rotate(chaoticSpin * Time.deltaTime, Space.Self);
            }
            else if (flyStraightWithAxialSpin)
            {
                transform.Rotate(moveDirection, axialSpinSpeed * Time.deltaTime, Space.World);
            }

            CheckProximityHit();
        }

        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0f)
        {
            ReturnToPool();
        }
    }

    private bool CheckEnvironmentObstacleHit(Vector3 origin, Vector3 dir, float distance)
    {
        RaycastHit[] hits = Physics.SphereCastAll(origin, 0.16f, dir, distance, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider c = hits[i].collider;
            if (c == null || c.isTrigger) continue;
            if (c.GetComponentInParent<PlayerStats>() != null) continue;
            if (c.GetComponentInParent<Enemy>() != null) continue;
            if (c.GetComponentInParent<Projectile>() != null) continue;
            if (c.GetComponentInParent<GoldPickup>() != null) continue;

            // Yere, duvara, daða, taþa veya aðaca çarptý!
            return true;
        }
        return false;
    }

    private void CheckProximityHit()
    {
        if (hasHit) return;

        float baseHitRadius = 0.75f * Mathf.Max(1f, transform.localScale.x);

        for (int i = 0; i < Enemy.ActiveEnemies.Count; i++)
        {
            Enemy enemy = Enemy.ActiveEnemies[i];
            if (enemy == null || hitEnemiesInSlash.Contains(enemy)) continue;

            // Dev Boss veya Elit ise vuruþ merkezini ve yarýçapýný boyuna göre büyüt ki mermiler içinden geçmesin!
            float enemyCenterY = enemy.isBoss ? 2.5f : 1.0f;
            float effectiveHitRadius = enemy.isBoss ? (baseHitRadius + 2.2f) : (enemy.isElite ? baseHitRadius + 0.35f : baseHitRadius);

            Vector3 enemyCenter = enemy.transform.position + Vector3.up * enemyCenterY;
            Vector3 diff = enemyCenter - transform.position;
            diff.y *= 0.5f;

            if (diff.magnitude <= effectiveHitRadius)
            {
                ProcessEnemyHit(enemy);
                if (hasHit) break;
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!isMeleeSlash && hasHit) return;

        if (other.CompareTag("Player1") || other.CompareTag("Player2") ||
            other.CompareTag("Player3") || other.CompareTag("Player4") ||
            other.GetComponentInParent<PlayerStats>() != null)
        {
            return;
        }

        Enemy enemy = other.GetComponentInParent<Enemy>();
        if (enemy != null)
        {
            ProcessEnemyHit(enemy);
            return;
        }

        if (!isMeleeSlash && !other.isTrigger &&
            other.GetComponentInParent<Projectile>() == null &&
            other.GetComponentInParent<GoldPickup>() == null)
        {
            if (hasAreaDamage)
            {
                TriggerBlueAreaExplosion(transform.position, null);
            }
            hasHit = true;
            ReturnToPool();
        }
    }

    private void ProcessEnemyHit(Enemy enemy)
    {
        if (enemy == null) return;

        if (ownerStats != null && (ownerStats.isInSafeZone || MarketSafeZone.IsPositionInAnySafeZone(ownerStats.transform.position)))
        {
            ReturnToPool();
            return;
        }

        if (hitEnemiesInSlash.Contains(enemy)) return;
        hitEnemiesInSlash.Add(enemy);

        if (!isVisualOnly)
        {
            float finalHitDamage = damage;
            bool isCrit = false;

            if (ownerStats != null)
            {
                finalHitDamage = ownerStats.RollDamageWithCrit(finalHitDamage, out isCrit);
                if (enemy.isElite)
                {
                    finalHitDamage *= ownerStats.eliteDamageMultiplier;
                }
            }

            enemy.TakeDamage(finalHitDamage, ownerStats, isCrit);
            if (ownerStats != null) ownerStats.OnDealDamage(finalHitDamage);

            // Her vuruþta deðil, %42 þansla kýsa süreli (1.55sn) yanma uygular!
            if (InflictBurnOnHit && Random.value <= 0.42f)
            {
                float tickDmg = Mathf.Max(2f, damage * burnTickDamageRatio);
                enemy.ApplyBurnEffect(tickDmg, Mathf.Min(1.6f, burnDuration), ownerStats);
            }
        }

        if (hasAreaDamage)
        {
            TriggerBlueAreaExplosion(enemy.transform.position + Vector3.up * 0.9f, enemy);
        }

        if (!isMeleeSlash)
        {
            if (remainingBounces > 0 && TryRicochetToNextEnemy(enemy.transform.position))
            {
                remainingBounces--;
                lifeTimer = currentMaxLifeTime;
            }
            else
            {
                hasHit = true;
                ReturnToPool();
            }
        }
    }

    private void TriggerBlueAreaExplosion(Vector3 explosionCenter, Enemy directHitEnemy)
    {
        float sizeBonus = ownerStats != null ? Mathf.Clamp(ownerStats.projectileSizeMultiplier, 0.8f, 2.8f) : 1f;
        float effectiveRadius = explosionRadius * sizeBonus;

        SpawnZeroGCBlueZoneIndicator(explosionCenter, effectiveRadius, isMagmaFireProjectile);

        if (ownerStats == null || ownerStats.isLocalPlayer)
        {
            AudioManager.PlayAreaExplosion(isMagmaFireProjectile);
        }

        if (isVisualOnly) return;

        float rSqr = effectiveRadius * effectiveRadius;
        float baseSplashDmg = damage * explosionDamageRatio;

        for (int i = Enemy.ActiveEnemies.Count - 1; i >= 0; i--)
        {
            if (i >= Enemy.ActiveEnemies.Count) continue;
            Enemy e = Enemy.ActiveEnemies[i];
            if (e == null || e == directHitEnemy) continue;

            Vector3 diff = (e.transform.position + Vector3.up * 0.9f) - explosionCenter;
            if (diff.sqrMagnitude <= rSqr)
            {
                float splashDmg = baseSplashDmg;
                bool isCrit = false;
                if (ownerStats != null)
                {
                    splashDmg = ownerStats.RollDamageWithCrit(splashDmg, out isCrit);
                    if (e.isElite) splashDmg *= ownerStats.eliteDamageMultiplier;
                }

                e.TakeDamage(splashDmg, ownerStats, isCrit);
                if (ownerStats != null) ownerStats.OnDealDamage(splashDmg * 0.35f);

                if (InflictBurnOnHit && Random.value <= 0.42f)
                {
                    float splashBurnTick = Mathf.Max(2f, damage * burnTickDamageRatio * 0.85f);
                    e.ApplyBurnEffect(splashBurnTick, Mathf.Min(1.6f, burnDuration), ownerStats);
                }
            }
        }
    }

    private static void SpawnZeroGCBlueZoneIndicator(Vector3 centerPos, float radius, bool isMagmaOrange = false)
    {
        if (sharedSphereMesh == null)
        {
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sharedSphereMesh = temp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(temp);
        }

        if (sharedBlueAoEMaterial == null)
        {
            Shader sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
            sharedBlueAoEMaterial = new Material(sh);
            sharedBlueAoEMaterial.enableInstancing = true;
        }

        GameObject sphereObj = null;
        while (blueAoESpherePool.Count > 0 && sphereObj == null)
        {
            sphereObj = blueAoESpherePool.Dequeue();
        }

        if (sphereObj == null)
        {
            sphereObj = new GameObject("Pooled_AoE_ZoneSphere");
            MeshFilter mf = sphereObj.AddComponent<MeshFilter>();
            mf.sharedMesh = sharedSphereMesh;

            MeshRenderer mr = sphereObj.AddComponent<MeshRenderer>();
            mr.sharedMaterial = sharedBlueAoEMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        sphereObj.transform.position = centerPos;
        sphereObj.SetActive(true);

        if (UIManager.IsGamePausedOrModalOpen == false && GameManager.Instance != null)
        {
            GameManager.Instance.StartCoroutine(AnimateBlueAoESphereRoutine(sphereObj, radius, isMagmaOrange));
        }
        else
        {
            sphereObj.SetActive(false);
            blueAoESpherePool.Enqueue(sphereObj);
        }
    }

    private static System.Collections.IEnumerator AnimateBlueAoESphereRoutine(GameObject sphereObj, float radius, bool isMagmaOrange = false)
    {
        MeshRenderer mr = sphereObj.GetComponent<MeshRenderer>();
        MaterialPropertyBlock propBlock = new MaterialPropertyBlock();

        float duration = 0.22f;
        float elapsed = 0f;
        float targetDiameter = radius * 2f;

        while (elapsed < duration)
        {
            if (sphereObj == null) yield break;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            float scaleCurve = Mathf.Lerp(0.35f, 1.0f, Mathf.Sin(t * Mathf.PI * 0.5f));
            sphereObj.transform.localScale = Vector3.one * (targetDiameter * scaleCurve);

            if (mr != null)
            {
                float alpha = Mathf.Lerp(0.62f, 0.0f, t * t);
                // Magma için sarýdan koyu alev turuncusuna doðru sýcak alan patlama rengi
                Color zoneColor = isMagmaOrange
                    ? Color.Lerp(new Color(1.00f, 0.82f, 0.14f, alpha), new Color(1.00f, 0.34f, 0.04f, alpha), t)
                    : new Color(0.12f, 0.78f, 1.00f, alpha);
                mr.GetPropertyBlock(propBlock);
                propBlock.SetColor("_Color", zoneColor);
                propBlock.SetColor("_BaseColor", zoneColor);
                mr.SetPropertyBlock(propBlock);
            }

            yield return null;
        }

        if (sphereObj != null)
        {
            sphereObj.SetActive(false);
            blueAoESpherePool.Enqueue(sphereObj);
        }
    }

    private static void SpawnZeroGCBlueExplosionVFX(Vector3 pos, float radius)
    {
        if (sharedBlueAoEPS == null)
        {
            GameObject go = new GameObject("Global_SharedBlueAoE_VFX");
            sharedBlueAoEPS = go.AddComponent<ParticleSystem>();

            var main = sharedBlueAoEPS.main;
            main.loop = false;
            main.playOnAwake = false;
            main.maxParticles = 3000;
            // Çok hýzlý (0.18 - 0.28 sn) anlýk patlayýp sönen optimize yaþam süresi
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.16f, 0.28f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 10.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
            main.gravityModifier = 0.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            // Karakterin sýrtýndaki neon mavimtýrak-turkuaz enerji tonlarý
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.15f, 0.88f, 1.00f, 0.95f),
                new Color(0.05f, 0.48f, 0.95f, 0.90f)
            );

            var emission = sharedBlueAoEPS.emission;
            emission.enabled = false;

            var shape = sharedBlueAoEPS.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            var sizeOverLifetime = sharedBlueAoEPS.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            AnimationCurve curve = new AnimationCurve(new Keyframe(0f, 0.8f), new Keyframe(0.25f, 1.35f), new Keyframe(1f, 0f));
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            Shader sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            Material mat = new Material(sh);
            mat.enableInstancing = true;
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        sharedBlueAoEPS.transform.position = pos;
        // Asla yeni obje (Instantiate) üretmez, tek havuzdan 16 adet parlak mavi plazma parçacýðý patlatýr!
        var ep = new ParticleSystem.EmitParams
        {
            position = pos,
            applyShapeToPosition = true
        };
        sharedBlueAoEPS.Emit(ep, 16);
    }

    private bool TryRicochetToNextEnemy(Vector3 hitPosition)
    {
        Enemy nextEnemy = null;
        float closestDist = bounceSearchRadius;

        for (int i = 0; i < Enemy.ActiveEnemies.Count; i++)
        {
            Enemy candidate = Enemy.ActiveEnemies[i];
            if (candidate == null || hitEnemiesInSlash.Contains(candidate)) continue;

            float dist = Vector3.Distance(hitPosition, candidate.transform.position);
            if (dist <= closestDist)
            {
                closestDist = dist;
                nextEnemy = candidate;
            }
        }



        if (nextEnemy == null) return false;

        trackedTarget = nextEnemy;
        Vector3 targetPos = nextEnemy.transform.position + Vector3.up * 1.0f;
        Vector3 newDir = (targetPos - transform.position).normalized;
        if (newDir.sqrMagnitude < 0.001f) return false;

        moveDirection = newDir;
        transform.rotation = Quaternion.LookRotation(moveDirection, Vector3.up);
        if (modelRotationOffset != Vector3.zero)
        {
            transform.rotation *= Quaternion.Euler(modelRotationOffset);
        }

        return true;
    }

    private void ReturnToPool()
    {
        trackedTarget = null;
        isVisualOnly = false;
        if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.Despawn(gameObject);
        else
            Destroy(gameObject);
    }

    private void EnsureProjectileTrailExists()
    {
        projectileTrail = GetComponent<TrailRenderer>();
        if (projectileTrail == null)
        {
            projectileTrail = gameObject.AddComponent<TrailRenderer>();
        }

        projectileTrail.time = 0.20f;
        projectileTrail.minVertexDistance = 0.05f;
        projectileTrail.autodestruct = false;
        projectileTrail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        projectileTrail.receiveShadows = false;
        projectileTrail.numCornerVertices = 4;
        projectileTrail.numCapVertices = 4;
        projectileTrail.alignment = LineAlignment.View;

        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
        Material trailMat = new Material(sh);
        projectileTrail.material = trailMat;

        UpdateTrailColorAndWidth(1f);
    }

    private void EnsureCrescentVisualExists()
    {
        crescentCreated = true;
        if (GetComponentInChildren<MeshRenderer>() != null) return;

        GameObject visualObj = new GameObject("CrescentSlashVisual");
        visualObj.transform.SetParent(transform, false);
        visualObj.transform.localPosition = new Vector3(0f, 0.2f, 0f);
        visualObj.transform.localRotation = Quaternion.identity;

        MeshFilter mf = visualObj.AddComponent<MeshFilter>();
        MeshRenderer mr = visualObj.AddComponent<MeshRenderer>();

        mf.mesh = CreateCrescentMesh(28, 125f, 1.8f, 0.85f);

        Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Unlit/Color");

        Material mat = new Material(sh);
        mat.color = slashColor;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", slashColor);

        mr.material = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        col.center = new Vector3(0f, 0.2f, 1.2f);
        col.radius = 1.4f;
    }

    private void UpdateTrailColorAndWidth(float safeSize)
    {
        if (projectileTrail == null) return;

        Gradient grad = new Gradient();
        if (isMagmaFireProjectile)
        {
            // Magma mermisinin kendi ateþ/lav renginde parlak ýþýn izi!
            projectileTrail.time = 0.24f;
            projectileTrail.startWidth = 0.26f * Mathf.Clamp(safeSize * 2.2f, 0.5f, 1.6f);
            projectileTrail.endWidth = 0.0f;

            grad.SetKeys(
                new GradientColorKey[] {
                    new GradientColorKey(new Color(1.00f, 0.82f, 0.22f), 0f),
                    new GradientColorKey(new Color(1.00f, 0.34f, 0.04f), 0.55f),
                    new GradientColorKey(new Color(0.65f, 0.08f, 0.02f), 1f)
                },
                new GradientAlphaKey[] {
                    new GradientAlphaKey(0.94f, 0f),
                    new GradientAlphaKey(0.58f, 0.5f),
                    new GradientAlphaKey(0.0f, 1f)
                }
            );
        }
        else if (useBlueLaserTrail || hasAreaDamage)
        {
            projectileTrail.time = 0.24f;
            projectileTrail.startWidth = 0.26f * Mathf.Clamp(safeSize * 2.2f, 0.5f, 1.6f);
            projectileTrail.endWidth = 0.0f;

            grad.SetKeys(
                new GradientColorKey[] {
                    new GradientColorKey(new Color(0.20f, 0.92f, 1.00f), 0f),
                    new GradientColorKey(new Color(0.05f, 0.42f, 0.98f), 0.55f),
                    new GradientColorKey(new Color(0.02f, 0.20f, 0.75f), 1f)
                },
                new GradientAlphaKey[] {
                    new GradientAlphaKey(0.92f, 0f),
                    new GradientAlphaKey(0.55f, 0.5f),
                    new GradientAlphaKey(0.0f, 1f)
                }
            );
        }
        else
        {
            projectileTrail.time = 0.18f;
            projectileTrail.startWidth = 0.22f * Mathf.Clamp(safeSize, 0.7f, 2.2f);
            projectileTrail.endWidth = 0f;

            grad.SetKeys(
                new GradientColorKey[] {
                    new GradientColorKey(new Color(0.96f, 0.96f, 0.96f), 0f),
                    new GradientColorKey(new Color(0.78f, 0.78f, 0.80f), 1f)
                },
                new GradientAlphaKey[] {
                    new GradientAlphaKey(0.55f, 0f),
                    new GradientAlphaKey(0.0f, 1f)
                }
            );
        }
        projectileTrail.colorGradient = grad;
    }

    private Mesh CreateCrescentMesh(int segments, float arcAngleDeg, float outerRadius, float maxThickness)
    {
        Mesh mesh = new Mesh();
        mesh.name = "MegaBonk_CrescentSlash";

        int vertCount = (segments + 1) * 2;
        Vector3[] vertices = new Vector3[vertCount];
        Color[] colors = new Color[vertCount];
        Vector2[] uvs = new Vector2[vertCount];
        int[] triangles = new int[segments * 12];

        float halfArc = arcAngleDeg * 0.5f * Mathf.Deg2Rad;

        for (int i = 0; i <= segments; i++)
        {
            float t = (float)i / segments;
            float angle = Mathf.Lerp(-halfArc, halfArc, t);

            float profile = Mathf.Sin(t * Mathf.PI);
            float currentInnerRadius = outerRadius - (maxThickness * profile);

            Vector3 outerPt = new Vector3(Mathf.Sin(angle) * outerRadius, 0f, Mathf.Cos(angle) * outerRadius);
            Vector3 innerPt = new Vector3(Mathf.Sin(angle) * currentInnerRadius, 0f, Mathf.Cos(angle) * currentInnerRadius);

            vertices[i * 2] = outerPt;
            vertices[i * 2 + 1] = innerPt;

            colors[i * 2] = slashColor;
            colors[i * 2 + 1] = new Color(slashColor.r, slashColor.g, slashColor.b, 0.25f);

            uvs[i * 2] = new Vector2(t, 1f);
            uvs[i * 2 + 1] = new Vector2(t, 0f);
        }

        int triIdx = 0;
        for (int i = 0; i < segments; i++)
        {
            int v0 = i * 2;
            int v1 = v0 + 1;
            int v2 = v0 + 2;
            int v3 = v0 + 3;

            triangles[triIdx++] = v0; triangles[triIdx++] = v2; triangles[triIdx++] = v1;
            triangles[triIdx++] = v1; triangles[triIdx++] = v2; triangles[triIdx++] = v3;
            triangles[triIdx++] = v0; triangles[triIdx++] = v1; triangles[triIdx++] = v2;
            triangles[triIdx++] = v1; triangles[triIdx++] = v3; triangles[triIdx++] = v2;
        }

        mesh.vertices = vertices;
        mesh.colors = colors;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}