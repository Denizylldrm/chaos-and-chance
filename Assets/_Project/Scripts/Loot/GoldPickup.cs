using UnityEngine;

public class GoldPickup : MonoBehaviour
{
    [Header("Altýn Ayarlarý")]
    public int goldValue = 10;
    public float magnetRange = 5f;
    public float moveSpeed = 14f;
    public float collectDistance = 0.8f;
    public float rotationSpeed = 120f;

    private Transform targetPlayer;
    private bool isMagnetized = false;

    // Fake Fizik Deðiþkenleri
    private Vector3 targetGroundPosition;
    private bool hasLanded = false;

    private void Awake()
    {
        // FÝZÝÐÝ TAMAMEN KAPAT! (Bug'larý ve kasýntýyý engeller)
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.useGravity = false;
            rb.isKinematic = true;
        }

        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true; // Her zaman hayalet (Trigger) modunda kalacak
        }

        // Altýn düþtüðünde hepsi üst üste binmesin diye rastgele bir zemine yayýlma noktasý seç
        Vector2 randomSpread = Random.insideUnitCircle * 1.5f;
        targetGroundPosition = new Vector3(transform.position.x + randomSpread.x, 0.5f, transform.position.z + randomSpread.y);
    }

    private void Update()
    {
        // Kendi etrafýnda sürekli dön
        transform.Rotate(Vector3.up * rotationSpeed * Time.deltaTime, Space.World);

        if (!isMagnetized)
        {
            // 1. AÞAMA: Fizik motoru kullanmadan yere yumuþakça saçýlma animasyonu
            if (!hasLanded)
            {
                transform.position = Vector3.MoveTowards(transform.position, targetGroundPosition, 7f * Time.deltaTime);
                if (Vector3.Distance(transform.position, targetGroundPosition) < 0.05f)
                {
                    hasLanded = true;
                }
            }

            FindClosestLivingPlayer();

            if (targetPlayer != null)
            {
                isMagnetized = true;
            }
        }
        else
        {
            // 2. AÞAMA: Oyuncuya Mýknatýslanma
            if (targetPlayer == null || targetPlayer.GetComponent<PlayerStats>().isDead)
            {
                isMagnetized = false;
                hasLanded = false;
                targetGroundPosition = new Vector3(transform.position.x, 0.5f, transform.position.z);
                return;
            }

            Vector3 targetPos = targetPlayer.position + Vector3.up * 1f;
            transform.position = Vector3.MoveTowards(transform.position, targetPos, moveSpeed * Time.deltaTime);

            if (Vector3.Distance(transform.position, targetPos) <= collectDistance)
            {
                Collect(targetPlayer);
            }
        }
    }

    private void FindClosestLivingPlayer()
    {
        PlayerStats[] players = FindObjectsByType<PlayerStats>(FindObjectsSortMode.None);
        float closestDist = magnetRange;
        Transform bestTarget = null;

        foreach (PlayerStats player in players)
        {
            if (player.isDead) continue;

            float dist = Vector3.Distance(transform.position, player.transform.position);
            if (dist <= closestDist)
            {
                closestDist = dist;
                bestTarget = player.transform;
            }
        }

        targetPlayer = bestTarget;
    }

    private void Collect(Transform playerTransform)
    {
        PlayerStats stats = playerTransform.GetComponent<PlayerStats>();
        if (stats != null)
        {
            stats.AddGold(goldValue);
        }

        Destroy(gameObject);
    }
}