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
            MeshRenderer[] childRenderers = GetComponentsInChildren<MeshRenderer>(true);
            foreach (MeshRenderer mr in childRenderers)
            {
                if (mr != null && mr.transform != transform && mr.transform.localPosition.magnitude > 0.25f)
                {
                    mr.transform.localPosition = Vector3.zero;
                }
            }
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

        if (!isMeleeSlash && transform.position.y < minFlightHeight)
        {
            transform.position = new Vector3(transform.position.x, minFlightHeight + 0.2f, transform.position.z);
        }

        moveDirection = transform.forward;
        if (moveDirection.sqrMagnitude < 0.001f) moveDirection = Vector3.forward;
        moveDirection.Normalize();

        slashCenterRotation = Quaternion.LookRotation(moveDirection, Vector3.up);

        if (modelRotationOffset != Vector3.zero && !isMeleeSlash)
        {
            transform.rotation *= Quaternion.Euler(modelRotationOffset);
        }

        float safeSize = Mathf.Max(0.1f, sizeMultiplier);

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

            transform.localScale = baseScale * safeSize;
            if (safeSize > 1f)
            {
                transform.position += moveDirection * ((safeSize - 1f) * 0.6f);
            }

            if (useChaoticSpin)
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
            projectileTrail.Clear();
            projectileTrail.startWidth = 0.22f * Mathf.Clamp(safeSize, 0.7f, 2.2f);
            projectileTrail.endWidth = 0f;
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

            // DUVAR, DAÐ, TAÞ VE ZEMÝN ÇARPIÞMA KONTROLÜ (Continuous Raycast):
            if (CheckEnvironmentObstacleHit(prevPos, moveDirection, stepDist))
            {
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

        float hitRadius = 0.75f * Mathf.Max(1f, transform.localScale.x);

        for (int i = 0; i < Enemy.ActiveEnemies.Count; i++)
        {
            Enemy enemy = Enemy.ActiveEnemies[i];
            if (enemy == null || hitEnemiesInSlash.Contains(enemy)) continue;

            Vector3 enemyCenter = enemy.transform.position + Vector3.up * 1.0f;
            Vector3 diff = enemyCenter - transform.position;
            diff.y *= 0.5f;

            if (diff.magnitude <= hitRadius)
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

        // Yakýn dövüþ kýlýcý deðilse ve fiziksel bir çevre objesine (duvar, zemin, dað, taþ, aðaç) deðdiyse mermiyi anýnda yok et!
        if (!isMeleeSlash && !other.isTrigger &&
            other.GetComponentInParent<Projectile>() == null &&
            other.GetComponentInParent<GoldPickup>() == null)
        {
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

        // Uzak oyuncunun görsel mermisi ise hasarý tekrar hesaplama (að üzerinden zaten EHIT paketi gelir)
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

        projectileTrail.time = 0.18f;
        projectileTrail.minVertexDistance = 0.08f;
        projectileTrail.autodestruct = false;
        projectileTrail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        projectileTrail.receiveShadows = false;
        projectileTrail.numCornerVertices = 3;
        projectileTrail.numCapVertices = 3;

        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
        Material trailMat = new Material(sh);
        projectileTrail.material = trailMat;

        // Rengarenk deðil, yumuþak beyaz/açýk gri duman izi
        Gradient grad = new Gradient();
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
        projectileTrail.colorGradient = grad;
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