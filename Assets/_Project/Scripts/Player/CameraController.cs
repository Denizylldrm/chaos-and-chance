using UnityEngine;
using static LocalizationManager;

public class CameraController : MonoBehaviour
{
    [Header("Takip Edilecek Nokta")]
    public Transform target;

    [Header("1. Otomatik Mod Kamera Ayarları (Klasik Ferah TPP)")]
    public float distance = 6.5f;
    [Tooltip("Otomatik modda kamerayı karakterden biraz daha geriye çeker (+1.15m)")]
    public float autoModeExtraDistance = 1.15f;
    [Tooltip("Otomatik modda kamerayı biraz daha yukarı kaldırır ki ayakların gerisi çok görünmesin")]
    public float autoModeExtraHeight = 0.50f;
    [Tooltip("Otomatik modda kameranın yukarıdan bakış eğimi (Derece)")]
    public float autoModeElevationAngle = 6f;

    [Header("2. Manuel Nişan Modu (Boyun/Omuz Hizası Crosshair)")]
    [Tooltip("X: Sağ omuz açıklığı, Y: Karakteri ekranda aşağı-ortaya indiren boyun üstü yüksekliği")]
    public Vector2 manualShoulderOffset = new Vector2(0.68f, 0.28f);
    [Tooltip("Manuel modda kameranın karaktere olan mesafe çarpanı")]
    public float manualDistanceMultiplier = 0.82f;
    [Tooltip("Kamera sırtın biraz üstünde dursun ama Crosshair tam karşıya (boyun/omuz çizgisine) baksın")]
    public float manualOrbitAboveShoulderAngle = 7f;

    [Header("Genel Hassasiyet ve Açı Sınırları")]
    public float mouseSensitivity = 3f;
    public float minVerticalAngle = -15f;
    public float maxVerticalAngle = 60f;
    public float smoothTime = 0.04f;

    [Header("Bina İçi ve Duvar Çarpışma Koruması")]
    public bool enableWallCollision = true;
    public float collisionRadius = 0.25f;
    public float minCameraDistance = 0.45f;
    public float wallPullOffset = 0.2f;
    public LayerMask collisionLayers = ~0;

    [Header("Masa Altı & Zemin Koruması (Anti-Clip)")]
    public float minYOffsetFromTarget = -0.35f;

    [Header("3. Tok Kamera Sarsıntısı (Juice - İsteğe Bağlı Kapatılabilir)")]
    [Tooltip("Beğenmezsen bu tiki kaldırarak kamera sarsıntısını tamamen kapatabilirsin.")]
    public bool enableCameraShake = true;
    [Range(0.1f, 2.5f)] public float shakeIntensityMultiplier = 1.0f;

    private static float currentShakeTrauma = 0f;
    private static float currentShakeDuration = 0f;
    private static float maxShakeDuration = 0.08f;

    private float yaw;
    private float pitch = 6f;
    private Vector3 currentRotation;
    private Vector3 smoothVelocity;
    private float currentDistance;
    private float currentRightOffset = 0f;
    private float currentPivotY = 1.8f;
    private float currentOrbitBoost = 0f;
    private float cachedCharHeight = -1f;
    private Transform lastTargetRoot;
    private bool distanceInitialized = false;
    private bool wasPaused;
    private readonly RaycastHit[] wallHits = new RaycastHit[24];
    private readonly Collider[] wallOverlaps = new Collider[16];
    private Camera viewCamera;
    private float normalNearClip;
    private float shoulderClearance;
    private float pivotHeightOffset;
    private Vector3 pivotSideOffset;

    private Renderer[] bodyRenderers;
    private bool[] hiddenRenderers;
    private bool hideLocalBody;
    private Transform head;
    private CharacterController playerCapsule;

    private void OnEnable()
    {
        UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += BeforeCameraRender;
        UnityEngine.Rendering.RenderPipelineManager.endCameraRendering += AfterCameraRender;
    }

    private void OnDisable()
    {
        UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= BeforeCameraRender;
        UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= AfterCameraRender;
        RestoreBody();
        if (viewCamera && normalNearClip > 0f) viewCamera.nearClipPlane = normalNearClip;
        hideLocalBody = false;
    }

    private void BeforeCameraRender(UnityEngine.Rendering.ScriptableRenderContext context, Camera camera)
    {
        if (camera != viewCamera || !hideLocalBody || bodyRenderers == null) return;
        for (int i = 0; i < bodyRenderers.Length; i++)
        {
            var part = bodyRenderers[i];
            if (!part || part.forceRenderingOff) continue;
            part.forceRenderingOff = true;
            hiddenRenderers[i] = true;
        }
    }

    private void AfterCameraRender(UnityEngine.Rendering.ScriptableRenderContext context, Camera camera)
    {
        if (camera == viewCamera) RestoreBody();
    }

    private void RestoreBody()
    {
        if (hiddenRenderers == null) return;
        for (int i = 0; i < hiddenRenderers.Length; i++)
        {
            if (!hiddenRenderers[i]) continue;
            if (bodyRenderers[i]) bodyRenderers[i].forceRenderingOff = false;
            hiddenRenderers[i] = false;
        }
    }

    private bool TouchesBody(Vector3 position, float radius)
    {
        float margin = radius + (hideLocalBody ? 0.16f : 0.04f);
        if (head && (head.position - position).sqrMagnitude < (margin + 0.4f) * (margin + 0.4f)) return true;
        if (!playerCapsule) return false;
        Bounds body = playerCapsule.bounds;
        float half = Mathf.Max(0f, body.extents.y - body.extents.x);
        Vector3 axis = body.center;
        axis.y = Mathf.Clamp(position.y, axis.y - half, axis.y + half);
        float safe = body.extents.x + margin;
        return (position - axis).sqrMagnitude < safe * safe;
    }

    private bool OverlapsObstacle(Vector3 position, float radius)
    {
        int count = Physics.OverlapSphereNonAlloc(position, radius, wallOverlaps, collisionLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
            if (IsObstacle(wallOverlaps[i])) return true;
        if (count == wallOverlaps.Length) return true;

        // The open market door intentionally has no gameplay collider.
        for (int i = 0; i < MarketSafeZone.ActiveZones.Count; i++)
        {
            var zone = MarketSafeZone.ActiveZones[i];
            var door = zone ? zone.CameraDoor : null;
            if (door && door.enabled && door.gameObject.activeInHierarchy &&
                (collisionLayers.value & (1 << door.gameObject.layer)) != 0 &&
                door.bounds.SqrDistance(position) < radius * radius) return true;
        }
        return false;
    }

    private Vector3 ResolvePivot(Vector3 center, float height, float radius, float delta)
    {
        // Sphere casts miss initial overlaps. Keep the pivot on the player axis
        // and recover its original height gradually once there is room.
        float offset = Mathf.MoveTowards(pivotHeightOffset, 0f, delta * 3f);
        Vector3 point = center + Vector3.up * offset;
        if (!OverlapsObstacle(point, radius))
        {
            pivotHeightOffset = offset;
            return point;
        }

        for (int i = 1; i <= 5; i++)
        {
            float step = height * 0.1f * i;
            point = center - Vector3.up * step;
            if (OverlapsObstacle(point, radius)) continue;
            pivotHeightOffset = -step;
            return point;
        }
        return center;
    }

    private Vector3 ResolveTightPivot(Vector3 center, float radius, float delta)
    {
        Vector3 offset = Vector3.MoveTowards(pivotSideOffset, Vector3.zero, delta * 2f);
        if (!OverlapsObstacle(center + offset, radius))
        {
            pivotSideOffset = offset;
            return center + offset;
        }

        // A door or a corner can overlap the entire vertical axis.
        // Search only within the shoulder area and retain a valid offset.
        if (pivotSideOffset != Vector3.zero && !OverlapsObstacle(center + pivotSideOffset, radius))
            return center + pivotSideOffset;

        for (int i = 1; i <= 3; i++)
        {
            float step = 0.25f * i;
            for (int dir = 0; dir < 4; dir++)
            {
                Vector3 axis = dir < 2 ? Vector3.right : Vector3.forward;
                offset = axis * (dir % 2 == 0 ? step : -step);
                if (OverlapsObstacle(center + offset, radius)) continue;
                pivotSideOffset = offset;
                return center + offset;
            }
        }
        return center;
    }

    private void Start()
    {
        viewCamera = GetComponent<Camera>();
        normalNearClip = viewCamera ? viewCamera.nearClipPlane : 0.3f;
        GameSettingsManager.Init();
        mouseSensitivity = GameSettingsManager.CameraSensitivity;
        distance = GameSettingsManager.CameraDistance;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        currentDistance = distance + autoModeExtraDistance;
        distanceInitialized = true;

        pitch = 6f;
        currentRotation = new Vector3(pitch, yaw, 0f);
    }

    // Karakterin gerçek boyunu (şapkası/kafası dahil) ölçer ki pivot asla belde/çantada kalmasın!
    private float GetCharacterStandingHeight(Transform rootTransform)
    {
        if (rootTransform == null) return 2.0f;
        if (lastTargetRoot == rootTransform && cachedCharHeight > 0.5f)
            return cachedCharHeight;

        RestoreBody();
        lastTargetRoot = rootTransform;
        pivotHeightOffset = shoulderClearance = 0f;
        pivotSideOffset = Vector3.zero;
        playerCapsule = rootTransform.GetComponent<CharacterController>();
        CharacterController cc = playerCapsule;
        var rig = rootTransform.GetComponentInChildren<Animator>();
        head = rig && rig.isHuman ? rig.GetBoneTransform(HumanBodyBones.Head) : null;
        float h = (cc != null && cc.height > 0.5f) ? (cc.height * rootTransform.localScale.y) : 2.0f;

        Renderer[] rends = rootTransform.GetComponentsInChildren<Renderer>();
        bodyRenderers = rends;
        hiddenRenderers = new bool[rends.Length];
        if (rends != null && rends.Length > 0)
        {
            float maxY = rootTransform.position.y;
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] != null && !(rends[i] is ParticleSystemRenderer))
                    maxY = Mathf.Max(maxY, rends[i].bounds.max.y);
            }
            float measured = maxY - rootTransform.position.y;
            if (measured > 1.0f && measured < 4.5f)
                h = Mathf.Max(h, measured);
        }

        cachedCharHeight = Mathf.Clamp(h, 1.75f, 3.2f);
        return cachedCharHeight;
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            hideLocalBody = false;
            return;
        }

        bool paused = UIManager.IsGamePausedOrModalOpen;
        float followDelta = paused && !UIManager.IsOnlinePauseMenuOpen ? 0f : Time.deltaTime;
        if (!paused)
        {
            mouseSensitivity = GameSettingsManager.CameraSensitivity;
            distance = GameSettingsManager.CameraDistance;
        }

        PlayerStats playerStats = target.GetComponentInParent<PlayerStats>();
        Transform rootTr = playerStats != null ? playerStats.transform : target;
        Vector3 playerRootPos = rootTr.position;

        float charHeight = GetCharacterStandingHeight(rootTr);

        bool isManualAim = GameSettingsManager.IsManualAim;

        if (!paused && !wasPaused && !EmoteWheelManager.BlocksCameraLook)
        {
            yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
            pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
        }

        // Manuel modda kameranın karakterin kalçasının altına inip aşağıdan yukarı bakmasını (3. Fotoğrafı) kesin olarak engelle!
        float effectiveMinPitch = isManualAim ? -6f : -4f;

        float effectiveMaxPitch = isManualAim ? 45f : maxVerticalAngle;
        if (paused)
        {
            // Takip sürerken bekleyen kamera dönüşünü ve fare kilidinin ilk hareketini yut.
            pitch = currentRotation.x;
            yaw = currentRotation.y;
            smoothVelocity = Vector3.zero;
        }
        else
        {
            pitch = Mathf.Clamp(pitch, effectiveMinPitch, effectiveMaxPitch);
            currentRotation = Vector3.SmoothDamp(currentRotation, new Vector3(pitch, yaw, 0f), ref smoothVelocity, smoothTime);
        }
        wasPaused = paused;

        // =========================================================================================
        // PİVOT YÜKSEKLİĞİ VE OMUZ HİZALAMASI:
        // - Manuel Modda: Pivot karakterin boyun/kafa hizasına (charHeight * 0.88 + manualShoulderOffset.y) çıkar.
        //   Böylece karakter ekranda aşağı-ortaya iner (kafası tavana değmez) ve Crosshair tam OMUZ/BOYUN hizasında durur!
        // - Otomatik Modda: Pivot yukarı kaldırılır (+autoModeExtraHeight) ve kamera biraz geriye çekilir (+autoModeExtraDistance).
        // =========================================================================================
        float targetPivotLocalY;
        float targetRight;
        float targetModeDist;
        float targetOrbitBoost;

        if (isManualAim)
        {
            targetPivotLocalY = (charHeight * 0.86f) + manualShoulderOffset.y;
            targetRight = manualShoulderOffset.x;
            targetModeDist = distance * manualDistanceMultiplier;
            targetOrbitBoost = manualOrbitAboveShoulderAngle; // Kamera sırtın biraz üstünde durur, boyundan Crosshair'a düz çizgi oluşur
        }
        else
        {
            targetPivotLocalY = (charHeight * 0.78f) + autoModeExtraHeight;
            targetRight = 0f;
            targetModeDist = distance + autoModeExtraDistance;
            targetOrbitBoost = autoModeElevationAngle;
        }

        if (!distanceInitialized)
        {
            currentDistance = targetModeDist;
            currentPivotY = targetPivotLocalY;
            currentRightOffset = targetRight;
            currentOrbitBoost = targetOrbitBoost;
            distanceInitialized = true;
        }

        currentPivotY = Mathf.Lerp(currentPivotY, targetPivotLocalY, 12f * followDelta);
        currentRightOffset = Mathf.Lerp(currentRightOffset, targetRight, 12f * followDelta);
        currentOrbitBoost = Mathf.Lerp(currentOrbitBoost, targetOrbitBoost, 12f * followDelta);

        Quaternion viewRot = Quaternion.Euler(currentRotation.x, currentRotation.y, 0f);
        transform.rotation = viewRot;
        Vector3 camDir = -(Quaternion.Euler(currentRotation.x + currentOrbitBoost, currentRotation.y, 0f) * Vector3.forward);
        Vector3 center = playerRootPos + Vector3.up * currentPivotY;
        Vector3 right = Quaternion.Euler(0f, currentRotation.y, 0f) * Vector3.right;

        float near = normalNearClip;
        float halfHeight = viewCamera ? Mathf.Tan(viewCamera.fieldOfView * Mathf.Deg2Rad * 0.5f) : 0f;
        float aspect = viewCamera ? viewCamera.aspect : 1f;
        float lensScale = Mathf.Sqrt(1f + halfHeight * halfHeight * (1f + aspect * aspect));
        float radius = Mathf.Max(collisionRadius, near * lensScale);
        float recovery = 1f - Mathf.Exp(-8f * followDelta);

        Vector3 lookPivot = center;
        float clearance = targetModeDist;
        if (enableWallCollision)
        {
            lookPivot = ResolvePivot(center, charHeight, radius, followDelta);
            if (OverlapsObstacle(lookPivot, radius))
            {
                // Only a cramped pivot needs a smaller near plane.
                near = Mathf.Min(normalNearClip, 0.08f);
                radius = near * lensScale;
                lookPivot = ResolvePivot(center, charHeight, radius, followDelta);
            }
            if (pivotSideOffset != Vector3.zero || OverlapsObstacle(lookPivot, radius))
                lookPivot = ResolveTightPivot(lookPivot, radius, followDelta);
            if (currentRightOffset > 0f)
            {
                float shoulder = ClearDistance(lookPivot, right, currentRightOffset, radius);
                shoulderClearance = Mathf.Min(shoulder, Mathf.Lerp(shoulderClearance, shoulder, recovery));
                lookPivot += right * shoulderClearance;
            }
            else shoulderClearance = 0f;
            clearance = ClearDistance(lookPivot, camDir, targetModeDist, radius);
        }
        else lookPivot += right * currentRightOffset;

        if (viewCamera) viewCamera.nearClipPlane = near;
        currentDistance = Mathf.Min(clearance, Mathf.Lerp(currentDistance, clearance, recovery));
        Vector3 desiredPosition = lookPivot + camDir * currentDistance;

        // Milisaniyelik Tok Kamera Sarsıntısı (Hit / Crit / Heavy Shot)
        if (enableCameraShake && currentShakeDuration > 0f && !paused)
        {
            currentShakeDuration -= Time.deltaTime;
            float damper = Mathf.Clamp01(currentShakeDuration / maxShakeDuration);
            float mag = currentShakeTrauma * damper * shakeIntensityMultiplier;

            Vector3 shakeOffset = (transform.right * Random.Range(-1f, 1f) + transform.up * Random.Range(-1f, 1f)) * mag;
            desiredPosition += shakeOffset;

            if (currentShakeDuration <= 0f)
                currentShakeTrauma = 0f;
        }
        else
        {
            currentShakeDuration = 0f;
            currentShakeTrauma = 0f;
        }

        if (enableWallCollision && OverlapsObstacle(desiredPosition, radius))
        {
            // A shake or a moving surface can invalidate the swept end point.
            desiredPosition = lookPivot + camDir * currentDistance;
            if (OverlapsObstacle(desiredPosition, radius))
            {
                currentDistance = 0f;
                desiredPosition = lookPivot;
            }
        }
        hideLocalBody = playerStats && playerStats.isLocalPlayer &&
            (currentDistance < minCameraDistance || TouchesBody(desiredPosition, radius));
        transform.position = desiredPosition;
    }

    private float ClearDistance(Vector3 origin, Vector3 direction, float length, float radius)
    {
        if (length <= 0f) return 0f;
        int count = Physics.SphereCastNonAlloc(origin, radius, direction, wallHits, length, collisionLayers, QueryTriggerInteraction.Ignore);
        if (count == wallHits.Length) return 0f;
        float clear = length;
        for (int i = 0; i < count; i++)
        {
            if (wallHits[i].distance < clear && IsObstacle(wallHits[i].collider))
                clear = Mathf.Max(0f, wallHits[i].distance - wallPullOffset);
        }
        for (int i = 0; i < MarketSafeZone.ActiveZones.Count; i++)
        {
            var zone = MarketSafeZone.ActiveZones[i];
            var door = zone ? zone.CameraDoor : null;
            if (!door || !door.enabled || !door.gameObject.activeInHierarchy ||
                (collisionLayers.value & (1 << door.gameObject.layer)) == 0) continue;
            Bounds bounds = door.bounds;
            bounds.Expand(radius * 2f);
            if (bounds.IntersectRay(new Ray(origin, direction), out float hit))
                clear = Mathf.Min(clear, Mathf.Max(0f, hit - wallPullOffset));
        }
        return clear;
    }

    private static bool IsObstacle(Collider col)
    {
        return col && !col.GetComponentInParent<PlayerStats>() && !col.GetComponentInParent<Enemy>() &&
            !col.GetComponentInParent<Projectile>() && !col.GetComponentInParent<GoldPickup>();
    }

    public static void TriggerShake(float intensity = 0.12f, float duration = 0.07f)
    {
        if (intensity > currentShakeTrauma)
        {
            currentShakeTrauma = Mathf.Clamp(intensity, 0f, 0.45f);
            maxShakeDuration = Mathf.Max(0.03f, duration);
            currentShakeDuration = maxShakeDuration;
        }
    }
}
