using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
[RequireComponent(typeof(Rigidbody))]
public class Projectile : MonoBehaviour
{
    [Header("Model Yön Düzeltmesi (Yan Giden Oklar Ýçin)")]
    [Tooltip("Ok yan gidiyorsa X, Y veya Z deðerlerine 90, -90 veya 180 yazarak ucunu ileriye baktýrabilirsiniz.")]
    public Vector3 modelRotationOffset = Vector3.zero;

    [Header("Görsel Hareket Ayarý (Menzilli Silahlar)")]
    [Tooltip("Muz, kemik, midye için AÇIK yapýn.")]
    public bool useChaoticSpin = true;
    public float lifeTime = 3.5f;

    [Header("Ok ve Mermi Ayarlarý (Uçuþ)")]
    [Tooltip("Açýksa ok/mermi kendi ekseni etrafýnda matkap gibi dönerek gider. Kapalýysa HÝÇ dönmeden dümdüz gider.")]
    public bool flyStraightWithAxialSpin = false;
    public float axialSpinSpeed = 1000f;

    [Header("Yakýn Dövüþ / Kýlýç Savurma Modu (MegaBonk Tarzý)")]
    [Tooltip("Þövalyenin kýlýç savurma efekti için bunu AÇIN. Diðer mermilerde KAPALI kalsýn.")]
    public bool isMeleeSlash = false;

    [Tooltip("Açýksa, ekstra 3D modele ihtiyaç duymadan otomatik parlak Hilal (Crescent) kýlýç dalgasý üretir.")]
    public bool autoGenerateCrescentMesh = true;

    [Tooltip("Kýlýcýn saðdan sola toplam savrulma açýsý")]
    public float slashSweepAngle = 110f;
    public Color slashColor = new Color(0.65f, 0.92f, 1f, 0.95f);

    private float damage;
    private float speed;
    private float lifeTimer;
    private float currentMaxLifeTime;
    private bool hasHit = false;

    private Vector3 moveDirection;
    private Vector3 chaoticSpin;
    private Vector3 baseScale;
    private float baseColliderRadius;

    private Quaternion slashCenterRotation;
    private readonly HashSet<Enemy> hitEnemiesInSlash = new HashSet<Enemy>();

    private Rigidbody rb;
    private SphereCollider col;
    private bool crescentCreated = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = true;

        col = GetComponent<SphereCollider>();
        col.isTrigger = true;
        baseColliderRadius = col.radius;

        baseScale = transform.localScale;

        if (isMeleeSlash && autoGenerateCrescentMesh)
        {
            EnsureCrescentVisualExists();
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

        // 1. Merminin uçacaðý ana rotayý belirle ve kaydet
        moveDirection = transform.forward;
        slashCenterRotation = Quaternion.LookRotation(moveDirection, Vector3.up);

        // 2. YÖN DÜZELTMESÝ: Rota belirlendikten sonra, eðer model yamuksa (ok yan duruyorsa) offset ile ucunu düzelt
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
    }

    private void Update()
    {
        if (isMeleeSlash)
        {
            transform.position += moveDirection * (speed * Time.deltaTime);

            float progress = 1f - Mathf.Clamp01(lifeTimer / currentMaxLifeTime);
            float currentYaw = Mathf.Lerp(slashSweepAngle * 0.5f, -slashSweepAngle * 0.5f, progress);
            transform.rotation = slashCenterRotation * Quaternion.Euler(0f, currentYaw, 0f);
        }
        else
        {
            // Kaydedilen uçuþ rotasýnda (dümdüz) ilerle
            transform.position += moveDirection * (speed * Time.deltaTime);

            if (useChaoticSpin)
            {
                // Rastgele takla at (Kemik, Muz)
                transform.Rotate(chaoticSpin * Time.deltaTime, Space.World);
            }
            else if (flyStraightWithAxialSpin)
            {
                // MATKAP GÝBÝ DÖN (Ok, Mermi): Doðrudan uçuþ rotasý etrafýnda döndür
                transform.Rotate(moveDirection, axialSpinSpeed * Time.deltaTime, Space.World);
            }
        }

        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0f)
        {
            ReturnToPool();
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
            if (isMeleeSlash)
            {
                if (!hitEnemiesInSlash.Contains(enemy))
                {
                    hitEnemiesInSlash.Add(enemy);
                    enemy.TakeDamage(damage);
                }
            }
            else
            {
                hasHit = true;
                enemy.TakeDamage(damage);
                ReturnToPool();
            }
        }
    }

    private void ReturnToPool()
    {
        if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.Despawn(gameObject);
        else
            Destroy(gameObject);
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

            triangles[triIdx++] = v0;
            triangles[triIdx++] = v2;
            triangles[triIdx++] = v1;

            triangles[triIdx++] = v1;
            triangles[triIdx++] = v2;
            triangles[triIdx++] = v3;

            triangles[triIdx++] = v0;
            triangles[triIdx++] = v1;
            triangles[triIdx++] = v2;

            triangles[triIdx++] = v1;
            triangles[triIdx++] = v3;
            triangles[triIdx++] = v2;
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