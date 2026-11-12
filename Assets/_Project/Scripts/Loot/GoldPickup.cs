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

    // Otomatik toplama süresi (Oyuncu uzakta kalsa bile 18 sn sonra sahibine uçar, asla kaybolmaz)
    private const float AUTO_HOMING_AFTER_SECONDS = 18f;
    private const int MAX_GROUND_COINS_BEFORE_AUTO_COLLECT = 55;

    private static MaterialPropertyBlock sharedPropBlock;

    private void Awake()
    {
        spawnTime = Time.time;

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.useGravity = false;
            rb.isKinematic = true;
        }

        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }

        Vector2 randomSpread = Random.insideUnitCircle * 1.4f;
        targetGroundPosition = new Vector3(transform.position.x + randomSpread.x, 0.5f, transform.position.z + randomSpread.y);
    }

    private void OnEnable()
    {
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

    public void ConfigureDrop(GoldPickupType type, int value, PlayerStats killerOwner)
    {
        pickupType = type;
        goldValue = Mathf.Max(1, value);
        ownerPlayer = killerOwner;

        if (pickupType == GoldPickupType.SharedJackpotGold)
        {
            // Ortak Kasa (Jackpot) altýný görsel olarak biraz daha büyük, hýzlý dönen ve Elmas/Turkuaz parýltýlýdýr
            transform.localScale *= 1.25f;
            rotationSpeed = 210f;
            ApplyVisualTint(new Color(0.25f, 0.95f, 1f, 1f));
        }
        else
        {
            // Kiþisel Maðaza Altýný klasik parlak altýn rengindedir
            ApplyVisualTint(new Color(1f, 0.84f, 0.15f, 1f));
        }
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
            if (!hasLanded)
            {
                transform.position = Vector3.MoveTowards(transform.position, targetGroundPosition, 8f * Time.deltaTime);
                if (Vector3.Distance(transform.position, targetGroundPosition) < 0.05f)
                {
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
                hasLanded = false;
                targetGroundPosition = new Vector3(transform.position.x, 0.5f, transform.position.z);
                return;
            }

            Vector3 targetPos = targetPlayerStats.transform.position + Vector3.up * 1f;
            float speedBonus = forceFlyToOwner ? 12f : 0f;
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
        // Pavlov Etkisi: Altýn toplandýðýnda her altýnda incelen kombo sesini çal!
        AudioManager.PlayGoldPickup(pickupType);

        if (pickupType == GoldPickupType.PersonalStoreGold)
        {
            PlayerStats recipient = ownerPlayer != null ? ownerPlayer : collector;
            if (recipient != null)
            {
                recipient.AddPersonalGold(goldValue);
            }
        }
        else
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

        Destroy(gameObject);
    }
}