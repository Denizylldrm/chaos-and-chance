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

    private void Start()
    {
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

        lastTargetRoot = rootTransform;
        CharacterController cc = rootTransform.GetComponent<CharacterController>();
        float h = (cc != null && cc.height > 0.5f) ? (cc.height * rootTransform.localScale.y) : 2.0f;

        Renderer[] rends = rootTransform.GetComponentsInChildren<Renderer>();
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
        if (target == null) return;

        // ESC Duraklatma Menüsü veya Oyun Sonu ekranı açıksa kamerayı fareyle döndürme!
        if (UIManager.IsGamePausedOrModalOpen)
            return;

        mouseSensitivity = GameSettingsManager.CameraSensitivity;
        distance = GameSettingsManager.CameraDistance;

        PlayerStats playerStats = target.GetComponentInParent<PlayerStats>();
        Transform rootTr = playerStats != null ? playerStats.transform : target;
        Vector3 playerRootPos = rootTr.position;

        float charHeight = GetCharacterStandingHeight(rootTr);

        MarketSafeZone activeCabinZone = null;
        for (int i = 0; i < MarketSafeZone.ActiveZones.Count; i++)
        {
            MarketSafeZone z = MarketSafeZone.ActiveZones[i];
            if (z != null && z.IsPlayerInsideCabinRoom(playerRootPos))
            {
                activeCabinZone = z;
                break;
            }
        }

        bool isManualAim = GameSettingsManager.IsManualAim;

        if (!EmoteWheelManager.BlocksCameraLook)
        {
            yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
            pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
        }

        // Manuel modda kameranın karakterin kalçasının altına inip aşağıdan yukarı bakmasını (3. Fotoğrafı) kesin olarak engelle!
        float effectiveMinPitch = activeCabinZone != null
            ? 8f
            : (isManualAim ? -6f : -4f);

        float effectiveMaxPitch = isManualAim ? 45f : maxVerticalAngle;
        pitch = Mathf.Clamp(pitch, effectiveMinPitch, effectiveMaxPitch);

        currentRotation = Vector3.SmoothDamp(currentRotation, new Vector3(pitch, yaw, 0f), ref smoothVelocity, smoothTime);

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

        if (activeCabinZone != null)
        {
            targetPivotLocalY = charHeight * 0.78f;
            targetRight = isManualAim ? (manualShoulderOffset.x * 0.45f) : 0f;
            targetModeDist = distance;
            targetOrbitBoost = 0f;
        }
        else if (isManualAim)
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

        currentPivotY = Mathf.Lerp(currentPivotY, targetPivotLocalY, 12f * Time.deltaTime);
        currentRightOffset = Mathf.Lerp(currentRightOffset, targetRight, 12f * Time.deltaTime);
        currentOrbitBoost = Mathf.Lerp(currentOrbitBoost, targetOrbitBoost, 12f * Time.deltaTime);

        Quaternion yawRot = Quaternion.Euler(0f, currentRotation.y, 0f);
        Vector3 lookPivot = new Vector3(playerRootPos.x, playerRootPos.y + currentPivotY, playerRootPos.z)
                            + (yawRot * new Vector3(currentRightOffset, 0f, 0f));

        // Kamera pozisyonu sırtın/omzun hafif üstünde (orbitRot) dururken, mercek (viewRot) tam boyun/omuz hizasından Crosshair'a bakar!
        Quaternion viewRot = Quaternion.Euler(currentRotation.x, currentRotation.y, 0f);
        Quaternion orbitRot = Quaternion.Euler(currentRotation.x + currentOrbitBoost, currentRotation.y, 0f);

        transform.rotation = viewRot;
        Vector3 camDir = -(orbitRot * Vector3.forward);

        if (activeCabinZone != null)
        {
            float cabinMaxDist = activeCabinZone.GetMaxCameraDistanceInsideCabin(lookPivot, camDir, targetModeDist);
            if (cabinMaxDist < currentDistance)
                currentDistance = cabinMaxDist;
            else
                currentDistance = Mathf.Lerp(currentDistance, cabinMaxDist, 14f * Time.deltaTime);
        }
        else
        {
            currentDistance = Mathf.Lerp(currentDistance, targetModeDist, 10f * Time.deltaTime);

            if (enableWallCollision)
            {
                RaycastHit[] hits = Physics.SphereCastAll(lookPivot, collisionRadius, camDir, currentDistance, collisionLayers, QueryTriggerInteraction.Ignore);
                float closestHit = currentDistance;
                for (int i = 0; i < hits.Length; i++)
                {
                    Collider c = hits[i].collider;
                    if (c == null) continue;
                    if (c.GetComponentInParent<PlayerStats>() != null) continue;
                    if (c.GetComponentInParent<Enemy>() != null) continue;
                    if (c.GetComponentInParent<Projectile>() != null) continue;
                    if (c.GetComponentInParent<GoldPickup>() != null) continue;

                    if (hits[i].distance < closestHit)
                        closestHit = hits[i].distance;
                }

                if (closestHit < currentDistance)
                {
                    currentDistance = Mathf.Clamp(closestHit - wallPullOffset, minCameraDistance, targetModeDist);
                }
            }
        }

        Vector3 desiredPosition = lookPivot + camDir * currentDistance;

        // Kameranın hiçbir zaman karakterin bel/kalça hizasının altına inmesine izin verme!
        float minAllowedCamY = activeCabinZone != null
            ? (playerRootPos.y + 1.40f)
            : (playerRootPos.y + (charHeight * 0.65f));

        if (desiredPosition.y < minAllowedCamY)
        {
            desiredPosition.y = minAllowedCamY;
        }

        // Milisaniyelik Tok Kamera Sarsıntısı (Hit / Crit / Heavy Shot)
        if (enableCameraShake && currentShakeDuration > 0f && !UIManager.IsGamePausedOrModalOpen)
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

        transform.position = desiredPosition;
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