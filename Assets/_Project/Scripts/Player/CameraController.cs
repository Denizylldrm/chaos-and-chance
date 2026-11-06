using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Takip Edilecek Nokta")]
    public Transform target;

    [Header("Kamera Ayarları")]
    public float distance = 6.5f;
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

    private float yaw;
    private float pitch;
    private Vector3 currentRotation;
    private Vector3 smoothVelocity;
    private float currentDistance;
    private bool distanceInitialized = false;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        currentDistance = distance;
        distanceInitialized = true;
    }

    private void LateUpdate()
    {
        if (target == null) return;

        if (!distanceInitialized)
        {
            currentDistance = distance;
            distanceInitialized = true;
        }

        // Karakterin kök objesini bul ve lookPivot'u her zaman göğüs/omuz hizasında (masaların üstünde) tut!
        PlayerStats playerStats = target.GetComponentInParent<PlayerStats>();
        Vector3 playerRootPos = playerStats != null ? playerStats.transform.position : target.position;
        Vector3 lookPivot = new Vector3(playerRootPos.x, Mathf.Max(target.position.y, playerRootPos.y + 1.45f), playerRootPos.z);

        // Oyuncu kabinin iç odasında mı kontrol et (Verandadayken false döner)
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

        yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
        pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;

        // Kabin içindeyken kameranın masaların altına girmemesi için dikey açıyı हमेशा yukarıda (>= 8 derece) tut
        float effectiveMinPitch = activeCabinZone != null ? Mathf.Max(8f, minVerticalAngle) : minVerticalAngle;
        pitch = Mathf.Clamp(pitch, effectiveMinPitch, maxVerticalAngle);

        currentRotation = Vector3.SmoothDamp(currentRotation, new Vector3(pitch, yaw, 0f), ref smoothVelocity, smoothTime);
        Quaternion rot = Quaternion.Euler(currentRotation.x, currentRotation.y, 0f);
        transform.rotation = rot;

        Vector3 camDir = -(rot * Vector3.forward);
        float targetDistance = distance;

        // SADECE karakter binanın iç odasına girdiğinde kamerayı bina duvarları ve tavanı içinde tut
        if (activeCabinZone != null)
        {
            targetDistance = activeCabinZone.GetMaxCameraDistanceInsideCabin(lookPivot, camDir, distance);
            // Bina içindeyken duvar dışına taşmaması için mesafeyi anında üst sınıra kilitle, açılırken yumuşak aç
            if (targetDistance < currentDistance)
                currentDistance = targetDistance;
            else
                currentDistance = Mathf.Lerp(currentDistance, targetDistance, 14f * Time.deltaTime);
        }
        else
        {
            // Bina dışındayken kamerayı yumuşakça normal mesafesine çıkar
            currentDistance = Mathf.Lerp(currentDistance, distance, 10f * Time.deltaTime);
        }

        // Kamera pozisyonunu DAİMA bakış ışını (camDir) üzerinde tut; asla LookAt ile açıyı bozma!
        Vector3 desiredPosition = lookPivot + camDir * currentDistance;

        // Zemin koruması
        float minAllowedY = activeCabinZone != null
            ? (playerRootPos.y + 1.35f) // Kabin içinde daima masa üstü hizasının üzerinde kalır
            : Mathf.Max(playerRootPos.y + 0.35f, lookPivot.y + minYOffsetFromTarget);

        if (desiredPosition.y < minAllowedY)
        {
            desiredPosition.y = minAllowedY;
        }

        transform.position = desiredPosition;
    }
}