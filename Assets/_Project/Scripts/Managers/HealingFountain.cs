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

    private float remainingCooldown = 0f;
    private PlayerStats localPlayerInRange;
    private TextMeshPro statusText3D;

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
            // Sunaðý zeminle iç içe girmemesi için yüzey normali yönünde yukarý kaldýrýyoruz (+0.12f)
            transform.position = hit.point + hit.normal * groundHeightOffset;

            // Mevcut Y dönüþünü koruyarak çeþmeyi rampanýn eðim açýsýna yatýr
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
                // Yazýyý heykelin merkezinden kameraya doðru 1.85 birim öne çýkarýyoruz
                statusText3D.transform.position = transform.position + transform.up * textHeightOffset + dirToCam * textForwardOffset;
                // TextMeshPro 3D metinlerinin düz okunmasý için -dirToCam yönüne baktýrýyoruz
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