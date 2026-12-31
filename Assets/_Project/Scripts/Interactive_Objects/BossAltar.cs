using System.Collections;
using UnityEngine;
using TMPro;

[RequireComponent(typeof(SphereCollider))]
public class BossAltar : MonoBehaviour
{
    public static BossAltar ActiveInstance;

    [Header("Boss Çaðýrma Ayarlarý")]
    [SerializeField] private GameObject bossPrefab;
    [SerializeField] private float bossSpawnDistance = 6f;

    [Header("Süre Ayarlarý (Saniye)")]
    [SerializeField] private float initialLockDuration = 300f;    // Ýlk 5 dakika (300 sn) kullanýlamaz
    [SerializeField] private float sharedCooldownDuration = 300f; // Kullanýldýktan sonra 5 dakika (300 sn) cooldown

    [Header("Zemin ve Yazý Hizalama")]
    [SerializeField] private float groundHeightOffset = 0.05f;
    [SerializeField] private float interactionRadius = 7.5f;      // Etkileþim ve yazý görme mesafesi
    [SerializeField] private float textForwardOffset = 2.6f;
    [SerializeField] private float textHeightOffset = 3.5f;

    [Header("Kýrmýzý Altar Halkasý Efekti Ayarlarý")]
    [SerializeField] private int ringCount = 6;
    [SerializeField] private float ringSpawnInterval = 0.2f;
    [SerializeField] private float ringRiseDuration = 1.1f;
    [SerializeField] private float startHeight = 0.5f;
    [SerializeField] private float endHeight = 5.5f;
    [SerializeField] private float startRadius = 3.8f;
    [SerializeField] private float endRadius = 0.5f;

    private float remainingLockOrCooldown = 0f;
    private bool isInitialLockPhase = true;
    private PlayerStats localPlayerInRange;
    private TextMeshPro statusText3D;
    private static Material cachedRedRingMaterial;

    public bool IsUnavailable => remainingLockOrCooldown > 0f;

    private void Awake()
    {
        ActiveInstance = this;

        isInitialLockPhase = true;
        remainingLockOrCooldown = initialLockDuration;

        SetupCollidersCorrectly();
        CreateFloatingStatusText();
    }

    private void SetupCollidersCorrectly()
    {
        // 1. Kök objedeki boþ MeshCollider varsa kaldýr
        MeshCollider rootMc = GetComponent<MeshCollider>();
        if (rootMc != null && rootMc.sharedMesh == null)
        {
            Destroy(rootMc);
        }

        // 2. SphereCollider'ý KESÝN OLARAK Trigger yap (Karakterin havada/küre üstünde kalmasýný önler!)
        SphereCollider[] spheres = GetComponents<SphereCollider>();
        foreach (SphereCollider sc in spheres)
        {
            sc.isTrigger = true;
            sc.center = new Vector3(0f, 2f, 0f);
            sc.radius = interactionRadius;
        }

        // 3. Alt taþ ve dikilitaþ modellerinde MeshCollider yoksa otomatik ekle ki içinden geçilmesin, basamaklara çýkýlabilsin
        MeshFilter[] meshFilters = GetComponentsInChildren<MeshFilter>();
        foreach (MeshFilter mf in meshFilters)
        {
            if (mf.sharedMesh != null && mf.GetComponent<Collider>() == null)
            {
                MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
            }
        }
    }

    private void Start()
    {
        AlignToGroundSlope();
    }

    private void AlignToGroundSlope()
    {
        Collider[] ownColliders = GetComponentsInChildren<Collider>();
        foreach (Collider col in ownColliders)
        {
            col.enabled = false;
        }

        Vector3 rayOrigin = transform.position + Vector3.up * 8f;
        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 20f))
        {
            transform.position = hit.point + hit.normal * groundHeightOffset;
            Quaternion slopeRotation = Quaternion.FromToRotation(Vector3.up, hit.normal);
            transform.rotation = slopeRotation * Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        }

        foreach (Collider col in ownColliders)
        {
            col.enabled = true;
        }
    }

    private void OnDestroy()
    {
        if (ActiveInstance == this) ActiveInstance = null;
    }

    private void Update()
    {
        if (remainingLockOrCooldown > 0f)
        {
            remainingLockOrCooldown -= Time.deltaTime;
            if (remainingLockOrCooldown <= 0f)
            {
                remainingLockOrCooldown = 0f;
                isInitialLockPhase = false;
            }
        }

        CheckLocalPlayerDistanceFallback();
        UpdateFloatingStatusText();

        if (!IsUnavailable && localPlayerInRange != null && !localPlayerInRange.IsIncapacitated)
        {
            if (!UIManager.IsGamePausedOrModalOpen && Input.GetKeyDown(KeyCode.E))
            {
                UseAltarByLocalPlayer();
            }
        }
    }

    // Trigger kaçýrmalarýna karþý doðrudan mesafe/Overlap kontrolü (Yazýnýn %100 çýkmasýný garanti eder)
    private void CheckLocalPlayerDistanceFallback()
    {
        if (localPlayerInRange != null)
        {
            float dist = Vector3.Distance(transform.position, localPlayerInRange.transform.position);
            if (dist > interactionRadius + 1.5f)
            {
                localPlayerInRange = null;
            }
            return;
        }

        Collider[] hits = Physics.OverlapSphere(transform.position + Vector3.up * 1.5f, interactionRadius);
        foreach (Collider col in hits)
        {
            PlayerStats stats = col.GetComponentInParent<PlayerStats>();
            if (stats != null && stats.isLocalPlayer)
            {
                localPlayerInRange = stats;
                break;
            }
        }
    }

    private void UseAltarByLocalPlayer()
    {
        var network = NetworkManager.Instance;
        if (network != null && network.isNetworkActive && !network.isRoomHost)
        {
            network.RequestBossAltar();
            return;
        }

        TryUseAltar(localPlayerInRange);
    }

    internal void TryUseAltar(PlayerStats player)
    {
        if (IsUnavailable || !player || player.IsIncapacitated || !bossPrefab ||
            Vector3.Distance(player.transform.position, transform.position) > interactionRadius + 1.5f) return;

        StartSharedCooldown();
        StartCoroutine(PlayAltarRedRingsEffect());
        SpawnBossNearAltar();
    }

    public static void TriggerSharedCooldownFromNetwork()
    {
        if (ActiveInstance != null)
        {
            ActiveInstance.StartSharedCooldown();
            ActiveInstance.StartCoroutine(ActiveInstance.PlayAltarRedRingsEffect());
        }
    }

    public void StartSharedCooldown()
    {
        isInitialLockPhase = false;
        remainingLockOrCooldown = sharedCooldownDuration;
    }

    private void SpawnBossNearAltar()
    {
        if (bossPrefab == null)
        {
            Debug.LogWarning("[BossAltar] Boss Prefab atanmamýþ!");
            return;
        }

        Vector2 randCircle = Random.insideUnitCircle.normalized;
        if (randCircle.sqrMagnitude < 0.01f) randCircle = Vector2.up;

        // The altar trigger and its stone roof cover the original spawn radius.
        var capsule = bossPrefab.GetComponentInChildren<CapsuleCollider>();
        float clearance = capsule ? capsule.radius : 1.5f;
        float distance = Mathf.Max(bossSpawnDistance, interactionRadius + clearance);
        Vector3 direction = new Vector3(randCircle.x, 0f, randCircle.y);
        Vector3 targetPos = transform.position + direction * distance;
        for (int i = 0; i < 12; i++)
        {
            Vector3 point = transform.position + Quaternion.AngleAxis(i * 30f, Vector3.up) * direction * distance;
            if (!Physics.Raycast(point + Vector3.up * 10f, Vector3.down, out RaycastHit hit, 25f,
                ~0, QueryTriggerInteraction.Ignore)) continue;
            if (hit.collider.name != "Floor" && hit.collider.name != "SmoothSlope") continue;
            if (Mathf.Abs(hit.point.y - transform.position.y) > 1.8f) continue;
            targetPos = hit.point + Vector3.up * 0.15f;
            break;
        }

        Quaternion rot = Quaternion.LookRotation((transform.position - targetPos).normalized, Vector3.up);
        rot = Quaternion.Euler(0f, rot.eulerAngles.y, 0f);

        var boss = Instantiate(bossPrefab, targetPos, rot).GetComponentInChildren<Enemy>();
        var network = NetworkManager.Instance;
        if (boss && network != null && network.isNetworkActive && network.isRoomHost)
            network.BroadcastAltarBoss(NetworkManager.RegisterSpawnedEnemy(boss), targetPos, rot.eulerAngles.y);
    }

    internal void SpawnNetworkBoss(int id, Vector3 position, float yaw)
    {
        if (!bossPrefab || NetworkManager.NetworkedEnemies.ContainsKey(id)) return;
        var boss = Instantiate(bossPrefab, position, Quaternion.Euler(0f, yaw, 0f)).GetComponentInChildren<Enemy>();
        if (boss) NetworkManager.RegisterSpawnedEnemy(boss, id);
        TriggerSharedCooldownFromNetwork();
    }

    private IEnumerator PlayAltarRedRingsEffect()
    {
        GameObject effectRoot = new GameObject("AltarRedRingsVFX");
        effectRoot.transform.position = transform.position;

        CreateRedSparkleParticles(effectRoot.transform);

        for (int i = 0; i < ringCount; i++)
        {
            StartCoroutine(AnimateSingleRedRing(effectRoot.transform));
            yield return new WaitForSeconds(ringSpawnInterval);
        }

        yield return new WaitForSeconds(ringRiseDuration + 0.5f);
        if (effectRoot != null) Destroy(effectRoot);
    }

    private IEnumerator AnimateSingleRedRing(Transform parent)
    {
        if (parent == null) yield break;

        GameObject ringObj = new GameObject("AltarRedRing");
        ringObj.transform.SetParent(parent, false);

        LineRenderer lr = ringObj.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.loop = true;
        lr.positionCount = 48;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.material = GetOrCreateRedRingMaterial();

        float elapsed = 0f;
        while (elapsed < ringRiseDuration)
        {
            if (ringObj == null) yield break;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / ringRiseDuration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            float currentWorldY = transform.position.y + Mathf.Lerp(startHeight, endHeight, smoothT);
            float radiusT = Mathf.Pow(t, 1.15f);
            float currentRadius = Mathf.Lerp(startRadius, endRadius, radiusT);

            float alpha = Mathf.Sin(t * Mathf.PI);
            Color ringColor = new Color(1f, 0.12f, 0.18f, alpha * 0.95f);
            lr.startColor = ringColor;
            lr.endColor = ringColor;

            float width = Mathf.Lerp(0.14f, 0.04f, t);
            lr.startWidth = width;
            lr.endWidth = width;

            int segments = lr.positionCount;
            for (int i = 0; i < segments; i++)
            {
                float angle = (float)i / segments * Mathf.PI * 2f;
                float x = transform.position.x + Mathf.Cos(angle) * currentRadius;
                float z = transform.position.z + Mathf.Sin(angle) * currentRadius;
                lr.SetPosition(i, new Vector3(x, currentWorldY, z));
            }

            yield return null;
        }

        if (ringObj != null) Destroy(ringObj);
    }

    private void CreateRedSparkleParticles(Transform parent)
    {
        GameObject pObj = new GameObject("AltarRedSparkles");
        pObj.transform.SetParent(parent, false);
        pObj.transform.position = transform.position + Vector3.up * startHeight;
        pObj.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);

        ParticleSystem ps = pObj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.duration = ringCount * ringSpawnInterval + 0.3f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.0f, 3.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
        main.startColor = new Color(1f, 0.15f, 0.2f, 0.9f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 45f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = startRadius * 0.85f;

        var colOverLife = ps.colorOverLifetime;
        colOverLife.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[] { new GradientColorKey(new Color(1f, 0.1f, 0.15f), 0f), new GradientColorKey(new Color(1f, 0.4f, 0.2f), 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) }
        );
        colOverLife.color = grad;

        var renderer = pObj.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = GetOrCreateRedRingMaterial();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
    }

    private static Material GetOrCreateRedRingMaterial()
    {
        if (cachedRedRingMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            cachedRedRingMaterial = new Material(shader);
        }
        return cachedRedRingMaterial;
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerStats stats = other.GetComponentInParent<PlayerStats>();
        if (stats != null && stats.isLocalPlayer)
        {
            localPlayerInRange = stats;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        PlayerStats stats = other.GetComponentInParent<PlayerStats>();
        if (stats != null && stats == localPlayerInRange)
        {
            localPlayerInRange = null;
        }
    }

    private void CreateFloatingStatusText()
    {
        GameObject textObj = new GameObject("Altar_StatusText");
        textObj.transform.SetParent(transform, false);
        textObj.transform.localPosition = new Vector3(0f, textHeightOffset, 0f);

        statusText3D = textObj.AddComponent<TextMeshPro>();
        statusText3D.fontSize = 4.5f;
        statusText3D.alignment = TextAlignmentOptions.Center;
        statusText3D.textWrappingMode = TextWrappingModes.NoWrap;
        statusText3D.text = "";
    }

    private void UpdateFloatingStatusText()
    {
        if (statusText3D == null) return;

        if (Camera.main != null)
        {
            Vector3 toCam = Camera.main.transform.position - transform.position;
            Vector3 toCamFlat = new Vector3(toCam.x, 0f, toCam.z);

            if (toCamFlat.sqrMagnitude > 0.001f)
            {
                Vector3 dirToCam = toCamFlat.normalized;
                statusText3D.transform.position = transform.position + transform.up * textHeightOffset + dirToCam * textForwardOffset;
                statusText3D.transform.rotation = Quaternion.LookRotation(-dirToCam, Vector3.up);
            }
        }

        if (localPlayerInRange != null)
        {
            if (IsUnavailable)
            {
                int totalSecs = Mathf.CeilToInt(remainingLockOrCooldown);
                int mins = totalSecs / 60;
                int secs = totalSecs % 60;

                statusText3D.color = new Color(1f, 0.65f, 0.15f, 1f);
                string prefix = isInitialLockPhase ? "Mühürlü" : "Doluyor";
                statusText3D.text = $"{prefix} ({mins:00}:{secs:00})";
            }
            else
            {
                statusText3D.color = new Color(1f, 0.2f, 0.25f, 1f);
                statusText3D.text = "[E] Boss Çaðýr";
            }
        }
        else
        {
            statusText3D.text = "";
        }
    }
}