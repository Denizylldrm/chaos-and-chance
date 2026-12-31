using System.Collections;
using UnityEngine;
using TMPro;

[RequireComponent(typeof(SphereCollider))]
public class HealingFountain : MonoBehaviour
{
    public static HealingFountain ActiveInstance;

    [Header("Þifa ve Hýz Buff Ayarlarý")]
    [SerializeField] private float healAmount = 100f;
    [SerializeField] private float speedBonusMultiplier = 0.35f; // %35 Hýz artýþý
    [SerializeField] private float speedBuffDuration = 6f;       // 6 saniye sürer

    [Header("Ortak Cooldown (Tüm Oyuncular Ýçin)")]
    [SerializeField] private float sharedCooldownDuration = 45f; // 45 saniye ortak bekleme süresi

    [Header("Zemin ve Yazý Hizalama")]
    [SerializeField] private float groundHeightOffset = 0.12f;   // Sunaðý zeminden yukarý kaldýrma payý
    [SerializeField] private float textForwardOffset = 1.85f;    // Yazýyý heykelden kameraya doðru öne çekme payý
    [SerializeField] private float textHeightOffset = 2.8f;      // Yazýnýn yerden yüksekliði

    [Header("Þifa Halkasý Efekti Ayarlarý")]
    [SerializeField] private int ringCount = 5;                  // Peþ peþe çýkacak halka sayýsý
    [SerializeField] private float ringSpawnInterval = 0.18f;    // Halkalar arasý çýkýþ süresi
    [SerializeField] private float ringRiseDuration = 0.85f;     // Bir halkanýn kafa üstüne çýkma süresi
    [SerializeField] private float startHeight = 2f;           // Yedek baþlangýç yüksekliði (Collider bulunamazsa)
    [SerializeField] private float endHeight = 5f;             // Yedek bitiþ yüksekliði
    [SerializeField] private float startRadius = 0.85f;          // Baþlangýçtaki geniþ halka yarýçapý
    [SerializeField] private float endRadius = 0.18f;            // Tepedeki dar halka yarýçapý

    private float remainingCooldown = 0f;
    private PlayerStats localPlayerInRange;
    private TextMeshPro statusText3D;
    private static Material cachedRingMaterial;

    public bool IsOnCooldown => remainingCooldown > 0f;

    private void Awake()
    {
        ActiveInstance = this;

        SphereCollider[] spheres = GetComponents<SphereCollider>();
        foreach (SphereCollider sc in spheres)
        {
            if (sc.isTrigger)
            {
                sc.center = new Vector3(0f, 1.0f, 0f);
                if (sc.radius < 2.5f) sc.radius = 3.5f;
            }
        }

        CreateFloatingStatusText();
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

        Vector3 rayOrigin = transform.position + Vector3.up * 5f;
        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 15f))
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
        if (remainingCooldown > 0f)
        {
            remainingCooldown -= Time.deltaTime;
            if (remainingCooldown < 0f) remainingCooldown = 0f;
        }

        UpdateFloatingStatusText();

        if (!IsOnCooldown && localPlayerInRange != null && !localPlayerInRange.IsIncapacitated)
        {
            if (!UIManager.IsGamePausedOrModalOpen && Input.GetKeyDown(KeyCode.E))
            {
                UseFountainByLocalPlayer(localPlayerInRange);
            }
        }
    }

    private void UseFountainByLocalPlayer(PlayerStats player)
    {
        StartSharedCooldown();

        player.HealMissingHealthOnly(healAmount);
        player.StartCoroutine(ApplyTemporarySpeedBuff(player));

        // Karakterin ortasýndan kafasýnýn üstüne doðru yükselen yeþil halkalarý baþlat
        player.StartCoroutine(PlayHealingRingsEffect(player.transform));

        if (NetworkManager.Instance != null)
        {
            NetworkManager.Instance.SendMessage("BroadcastFountainUsed", SendMessageOptions.DontRequireReceiver);
        }
    }

    public static void TriggerSharedCooldownFromNetwork()
    {
        if (ActiveInstance != null)
        {
            ActiveInstance.StartSharedCooldown();
        }
    }

    public void StartSharedCooldown()
    {
        remainingCooldown = sharedCooldownDuration;
    }

    private IEnumerator ApplyTemporarySpeedBuff(PlayerStats player)
    {
        float speedToAdd = player.baseMoveSpeedRef * speedBonusMultiplier;
        player.moveSpeed += speedToAdd;

        yield return new WaitForSeconds(speedBuffDuration);

        if (player != null)
        {
            player.moveSpeed = Mathf.Max(1f, player.moveSpeed - speedToAdd);
        }
    }

    // Karakterin üzerinde yükselen ve daralan yeþil halkalar + ýþýltý partikülleri
    private IEnumerator PlayHealingRingsEffect(Transform targetPlayer)
    {
        if (targetPlayer == null) yield break;

        GameObject effectRoot = new GameObject("HealingRingsVFX");
        // Karakterin scale veya rotasyonundan etkilenmemesi için dünya uzayýnda takip ettiriyoruz
        effectRoot.transform.position = targetPlayer.position;

        CreateSparkleParticles(effectRoot.transform, targetPlayer);

        for (int i = 0; i < ringCount; i++)
        {
            if (targetPlayer == null) break;
            StartCoroutine(AnimateSingleHealingRing(effectRoot.transform, targetPlayer));
            yield return new WaitForSeconds(ringSpawnInterval);
        }

        yield return new WaitForSeconds(ringRiseDuration + 0.5f);
        if (effectRoot != null) Destroy(effectRoot);
    }

    private IEnumerator AnimateSingleHealingRing(Transform parent, Transform targetPlayer)
    {
        if (parent == null || targetPlayer == null) yield break;

        GameObject ringObj = new GameObject("HealRing");
        ringObj.transform.SetParent(parent, false);

        LineRenderer lr = ringObj.AddComponent<LineRenderer>();
        lr.useWorldSpace = true; // Dünya koordinatlarýnda kesin yükseklik!
        lr.loop = true;
        lr.positionCount = 40;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.material = GetOrCreateRingMaterial();

        // Karakterin tepe noktasýný referans al (SkinnedMeshRenderer varsa gerçek görsel boyunu bulur, yoksa transform.position alýr)
        Renderer charRenderer = targetPlayer.GetComponentInChildren<Renderer>();

        float elapsed = 0f;
        while (elapsed < ringRiseDuration)
        {
            if (ringObj == null || targetPlayer == null) yield break;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / ringRiseDuration);

            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            // Karakterin taban yüksekliðini (ayak bastýðý yeri) gerçek görsel sýnýrýndan al
            float basePosY = (charRenderer != null) ? charRenderer.bounds.min.y : targetPlayer.position.y;
            float currentWorldY = basePosY + Mathf.Lerp(startHeight, endHeight, smoothT);

            float radiusT = Mathf.Pow(t, 1.15f);
            float currentRadius = Mathf.Lerp(startRadius, endRadius, radiusT);

            float alpha = Mathf.Sin(t * Mathf.PI);
            Color ringColor = new Color(0.2f, 1f, 0.45f, alpha * 0.95f);
            lr.startColor = ringColor;
            lr.endColor = ringColor;

            float width = Mathf.Lerp(0.085f, 0.025f, t);
            lr.startWidth = width;
            lr.endWidth = width;

            Vector3 centerPos = new Vector3(targetPlayer.position.x, currentWorldY, targetPlayer.position.z);

            int segments = lr.positionCount;
            for (int i = 0; i < segments; i++)
            {
                float angle = (float)i / segments * Mathf.PI * 2f;
                float x = centerPos.x + Mathf.Cos(angle) * currentRadius;
                float z = centerPos.z + Mathf.Sin(angle) * currentRadius;
                lr.SetPosition(i, new Vector3(x, currentWorldY, z));
            }

            yield return null;
        }

        if (ringObj != null) Destroy(ringObj);
    }

    private void CreateSparkleParticles(Transform parent, Transform targetPlayer)
    {
        Renderer charRenderer = targetPlayer.GetComponentInChildren<Renderer>();
        float basePosY = (charRenderer != null) ? charRenderer.bounds.min.y : targetPlayer.position.y;

        GameObject pObj = new GameObject("HealSparkles");
        pObj.transform.SetParent(targetPlayer, false);
        pObj.transform.position = new Vector3(targetPlayer.position.x, basePosY + startHeight, targetPlayer.position.z);
        pObj.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);

        ParticleSystem ps = pObj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.duration = ringCount * ringSpawnInterval + 0.3f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.0f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
        main.startColor = new Color(0.35f, 1f, 0.55f, 0.9f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 28f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = startRadius * 0.85f;

        var colOverLife = ps.colorOverLifetime;
        colOverLife.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[] { new GradientColorKey(new Color(0.3f, 1f, 0.5f), 0f), new GradientColorKey(new Color(0.6f, 1f, 0.7f), 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) }
        );
        colOverLife.color = grad;

        var renderer = pObj.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = GetOrCreateRingMaterial();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
        Destroy(pObj, main.duration + main.startLifetime.constantMax);
    }

    private static Material GetOrCreateRingMaterial()
    {
        if (cachedRingMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            cachedRingMaterial = new Material(shader);
        }
        return cachedRingMaterial;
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
        GameObject textObj = new GameObject("Fountain_StatusText");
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
            if (IsOnCooldown)
            {
                int totalSecs = Mathf.CeilToInt(remainingCooldown);
                int mins = totalSecs / 60;
                int secs = totalSecs % 60;

                statusText3D.color = new Color(1f, 0.65f, 0.15f, 1f);
                statusText3D.text = $"Doluyor ({mins:00}:{secs:00})";
            }
            else
            {
                statusText3D.color = new Color(0.25f, 1f, 0.45f, 1f);
                statusText3D.text = "[E] Þifa al";
            }
        }
        else
        {
            statusText3D.text = "";
        }
    }
}