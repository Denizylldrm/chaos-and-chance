using System.Collections.Generic;
using UnityEngine;

public enum GoldPickupType
{
    PersonalStoreGold, // Düþmaný öldüren oyuncuya özel maðaza altýný
    SharedJackpotGold  // Ortak kasaya giden Jackpot altýný (Farklý oranda düþer)
}

public class GoldPickup : MonoBehaviour
{
    private static readonly List<GoldPickup> ActivePickups = new List<GoldPickup>();

    [Header("Altýn Türü ve Deðer Ayarlarý")]
    public GoldPickupType pickupType = GoldPickupType.PersonalStoreGold;
    public int goldValue = 8;
    public float magnetRange = 5.5f;
    public float moveSpeed = 15f;
    public float collectDistance = 0.85f;
    public float rotationSpeed = 135f;

    [Header("Kiþisel Altýn Sahibi (Öldüren Oyuncu)")]
    [Tooltip("Doluysa bu kiþisel altýný sadece düþmaný öldüren oyuncu toplayabilir")]
    public PlayerStats ownerPlayer;

    private PlayerStats targetPlayerStats;
    private bool isMagnetized = false;
    private Vector3 targetGroundPosition;
    private bool hasLanded = false;
    private float spawnTime;
    private bool forceFlyToOwner = false;

    [Header("Özel 3D Altýn Modelleri (Atanýrsa Renk Boyamayý Kapatýr)")]
    public GameObject personalGold3DVisual;
    public GameObject sharedJackpot3DVisual;

    // Otomatik toplama süresi (Oyuncu uzakta kalsa bile 18 sn sonra sahibine uçar, asla kaybolmaz)
    private const float AUTO_HOMING_AFTER_SECONDS = 18f;
    private const int MAX_GROUND_COINS_BEFORE_AUTO_COLLECT = 55;

    private static MaterialPropertyBlock sharedPropBlock;

    private void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.useGravity = false;
            rb.isKinematic = true;
        }

        Collider col = GetComponent<Collider>();
        if (col == null)
        {
            SphereCollider sc = gameObject.AddComponent<SphereCollider>();
            sc.radius = 0.6f;
            sc.isTrigger = true;
        }
        else
        {
            col.isTrigger = true;
        }
    }

    private void OnEnable()
    {
        spawnTime = Time.time;
        isMagnetized = false;
        forceFlyToOwner = false;
        hasLanded = false;
        targetPlayerStats = null;

        ActivePickups.Add(this);
        if (ActivePickups.Count > MAX_GROUND_COINS_BEFORE_AUTO_COLLECT)
        {
            GoldPickup oldest = ActivePickups[0];
            if (oldest != null && oldest != this)
            {
                oldest.TriggerAutoFlyToOwner();
            }
        }
    }

    private void OnDisable()
    {
        ActivePickups.Remove(this);
    }

    private float FindTrueGroundY(float x, float refY, float z)
    {
        // Yukarýdan (refY + 15m) aþaðýya tüm katmanlarý tarýyoruz
        Vector3 rayOrigin = new Vector3(x, Mathf.Max(refY + 12f, 22f), z);
        RaycastHit[] hits = Physics.RaycastAll(rayOrigin, Vector3.down, 45f, ~0, QueryTriggerInteraction.Ignore);

        float bestFloorY = -999f;
        float minVerticalDiff = float.MaxValue;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider c = hits[i].collider;
            if (c == null || c.isTrigger) continue;

            // Düþman, Oyuncu, Mermi, Altýn veya Dekoratif Aðaç/Kaya ise KESÝNLÝKLE zemin olarak kabul etme!
            if (c.GetComponentInParent<Enemy>() != null) continue;
            if (c.GetComponentInParent<PlayerStats>() != null) continue;
            if (c.GetComponentInParent<Projectile>() != null) continue;
            if (c.GetComponentInParent<GoldPickup>() != null) continue;

            // Sadece yürünebilir eðimdeki düz zeminleri ve rampalarý kabul et
            if (hits[i].normal.y >= 0.65f)
            {
                float hitY = hits[i].point.y;
                // Düþmanýn öldüðü yüksekliðe (refY) en yakýn olan alt zemini seç
                if (hitY <= refY + 2.5f)
                {
                    float diff = Mathf.Abs(refY - hitY);
                    if (diff < minVerticalDiff)
                    {
                        minVerticalDiff = diff;
                        bestFloorY = hitY;
                    }
                }
            }
        }

        if (bestFloorY > -900f)
        {
            return bestFloorY + 0.05f;
        }

        return 0.05f;
    }

    public void ConfigureDrop(GoldPickupType type, int value, PlayerStats killerOwner)
    {
        pickupType = type;
        goldValue = Mathf.Max(1, value);
        ownerPlayer = killerOwner;
        spawnTime = Time.time;
        isMagnetized = false;
        forceFlyToOwner = false;
        hasLanded = false;
        targetPlayerStats = null;

        rotationSpeed = (pickupType == GoldPickupType.SharedJackpotGold) ? 165f : 135f;

        // Havuzdan (Pool) çýktýðý an yeni konumuna göre gerçek zemini bul ve oturt!
        Vector2 randomSpread = Random.insideUnitCircle * 1.15f;
        float targetX = transform.position.x + randomSpread.x;
        float targetZ = transform.position.z + randomSpread.y;
        float groundY = FindTrueGroundY(targetX, transform.position.y, targetZ);

        targetGroundPosition = new Vector3(targetX, groundY, targetZ);
        transform.position = new Vector3(targetX, groundY + 0.35f, targetZ);
    }

    private void ApplyVisualTint(Color tint)
    {
        MeshRenderer[] renderers = GetComponentsInChildren<MeshRenderer>(true);
        if (renderers == null || renderers.Length == 0) return;

        if (sharedPropBlock == null)
            sharedPropBlock = new MaterialPropertyBlock();

        foreach (MeshRenderer mr in renderers)
        {
            if (mr == null) continue;
            mr.GetPropertyBlock(sharedPropBlock);
            sharedPropBlock.SetColor("_BaseColor", tint);
            sharedPropBlock.SetColor("_Color", tint);
            mr.SetPropertyBlock(sharedPropBlock);
        }
    }

    public void TriggerAutoFlyToOwner()
    {
        forceFlyToOwner = true;
        isMagnetized = true;
        if (ownerPlayer != null && !ownerPlayer.isDead)
        {
            targetPlayerStats = ownerPlayer;
        }
        else
        {
            FindEligibleLivingPlayer(true);
        }
    }

    private void Update()
    {
        transform.Rotate(Vector3.up * rotationSpeed * Time.deltaTime, Space.World);

        if (!forceFlyToOwner && Time.time - spawnTime >= AUTO_HOMING_AFTER_SECONDS)
        {
            TriggerAutoFlyToOwner();
        }

        if (!isMagnetized)
        {
            // Eðer altýn herhangi bir sebeple (havada ölen düþman vb.) zeminden yüksekteyse her zaman gerçek zemine düþsün!
            if (!hasLanded || Mathf.Abs(transform.position.y - targetGroundPosition.y) > 0.04f)
            {
                transform.position = Vector3.MoveTowards(transform.position, targetGroundPosition, 18f * Time.deltaTime);
                if (Vector3.Distance(transform.position, targetGroundPosition) <= 0.02f)
                {
                    transform.position = targetGroundPosition;
                    hasLanded = true;
                }
            }

            FindEligibleLivingPlayer(false);

            if (targetPlayerStats != null)
            {
                isMagnetized = true;
            }
        }
        else
        {
            if (targetPlayerStats == null || targetPlayerStats.isDead)
            {
                if (pickupType == GoldPickupType.PersonalStoreGold && ownerPlayer != null)
                {
                    Collect(ownerPlayer);
                    return;
                }

                isMagnetized = false;
                forceFlyToOwner = false;
                targetGroundPosition = new Vector3(
                    transform.position.x,
                    FindTrueGroundY(transform.position.x, transform.position.y, transform.position.z),
                    transform.position.z
                );
                hasLanded = false;
                return;
            }

            Vector3 targetPos = targetPlayerStats.transform.position + Vector3.up * 1f;
            float speedBonus = forceFlyToOwner ? 14f : 0f;
            float pullSpeed = moveSpeed + speedBonus + (targetPlayerStats.bonusGoldMagnetRange * 0.65f);
            transform.position = Vector3.MoveTowards(transform.position, targetPos, pullSpeed * Time.deltaTime);

            if (Vector3.Distance(transform.position, targetPos) <= collectDistance)
            {
                Collect(targetPlayerStats);
            }
        }
    }

    private void FindEligibleLivingPlayer(bool ignoreRangeLimit)
    {
        // 1. KÝÞÝSEL MAÐAZA ALTINI: Sadece düþmaný öldüren oyuncuya (ownerPlayer) çekilir!
        if (pickupType == GoldPickupType.PersonalStoreGold && ownerPlayer != null)
        {
            if (ownerPlayer.isDead)
            {
                targetPlayerStats = ownerPlayer;
                return;
            }

            float effectiveRange = magnetRange + ownerPlayer.bonusGoldMagnetRange;
            float dist = Vector3.Distance(transform.position, ownerPlayer.transform.position);
            if (ignoreRangeLimit || dist <= effectiveRange)
            {
                targetPlayerStats = ownerPlayer;
            }
            return;
        }

        // 2. ORTAK KASA (JACKPOT) ALTINI: Menzildeki en yakýn yaþayan oyuncu tarafýndan çekilebilir
        float closestDist = Mathf.Infinity;
        PlayerStats bestTarget = null;

        for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
        {
            PlayerStats player = PlayerStats.ActivePlayers[i];
            if (player == null || player.isDead) continue;

            float effectiveRange = magnetRange + player.bonusGoldMagnetRange;
            float dist = Vector3.Distance(transform.position, player.transform.position);

            if ((ignoreRangeLimit || dist <= effectiveRange) && dist < closestDist)
            {
                closestDist = dist;
                bestTarget = player;
            }
        }

        targetPlayerStats = bestTarget;
    }

    private void Collect(PlayerStats collector)
    {
        PlayerStats recipient = ownerPlayer != null ? ownerPlayer : collector;

        // 1. KÝÞÝSEL MAÐAZA ALTINI: Sadece düþmaný öldüren oyuncuya aittir ve SADECE onun altýnýný artýrýr!
        if (pickupType == GoldPickupType.PersonalStoreGold)
        {
            if (recipient != null)
            {
                // Sadece altýnýn sahibi olan oyuncuda ses çalsýn ve kiþisel altýný artsýn
                if (recipient.isLocalPlayer)
                {
                    AudioManager.PlayGoldPickup(pickupType);
                    recipient.AddPersonalGold(goldValue);
                }
                else if (GameSessionManager.Instance == null || !GameSessionManager.Instance.isMultiplayer)
                {
                    AudioManager.PlayGoldPickup(pickupType);
                    recipient.AddPersonalGold(goldValue);
                }
            }
        }
        // 2. ORTAK KASA (JACKPOT) ALTINI: Toplandýðýnda 4 oyuncunun tamamýnda ortak kasayý artýrýr!
        else
        {
            AudioManager.PlayGoldPickup(pickupType);

            // Multiplayer'da ayný ortak altýnýn 2 kiþi tarafýndan ayný anda toplanýp çift sayýlmasýný önlemek için:
            // Toplama iþlemini toplayan yerel oyuncu (veya Singleplayer) tetikler, BroadcastSharedGold ile 4 oyuncuda birden artar!
            bool shouldProcessSharedAdd = (collector == null) || collector.isLocalPlayer ||
                                          (GameSessionManager.Instance == null || !GameSessionManager.Instance.isMultiplayer);

            if (shouldProcessSharedAdd)
            {
                if (collector != null)
                {
                    collector.AddSharedJackpotGold(goldValue);
                }
                else if (GameManager.Instance != null)
                {
                    GameManager.Instance.AddSharedGold(goldValue);
                }
            }
        }

        // Destroy yerine Sýfýr-GC ObjectPoolManager ile havuza geri gönder!
        if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.Despawn(gameObject);
        else
            Destroy(gameObject);
    }
}