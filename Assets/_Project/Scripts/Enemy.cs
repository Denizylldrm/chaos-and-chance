using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Enemy : MonoBehaviour
{
    [Header("Enemy Options")]
    [SerializeField] private float moveSpeed = 4f;

    [Header("Target Player Tags")]
    [SerializeField] private string[] playerTags = { "Player1", "Player2", "Player3", "Player4" };

    // Jackpot makinesinden çýkan oyuncunun tagý yazýlacak.
    // Boþ (null veya "") olduðu sürece herkes en yakýnýndakini kovalar.
    public static string ForcedTargetTag = "";

    private Transform currentTarget;
    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        //Kapsül yürürken Devrilmemesi için x ve z'yi kilitleme kodu
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
    }

    private void FixedUpdate()
    {
        UpdateTarget();
        MoveTorwardsTarget();
    }

    private void UpdateTarget()
    {
        //Jackpottan çýkan oyuncuya kilitlenme durumu
        if (!string.IsNullOrEmpty(ForcedTargetTag))
        {
            GameObject forcedPlayer = GameObject.FindGameObjectWithTag(ForcedTargetTag);
            if (forcedPlayer != null)
            {
                currentTarget = forcedPlayer.transform;
                return;
            }
        }
        //Normal akýþta listedeki taglara sahip oyunculardan en yakýný olaný bul
        float closestDistance = Mathf.Infinity;
        Transform closestPlayer = null;

        foreach (string tag in playerTags)
        {

            GameObject playerObj = GameObject.FindGameObjectWithTag(tag);
            if (playerObj != null)
            {
                float distance = Vector3.Distance(transform.position, playerObj.transform.position);
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestPlayer = playerObj.transform;
                }
            }
            
        }
        currentTarget = closestPlayer;
    }

    private void MoveTorwardsTarget()
    { 
        if(currentTarget == null) return;

        //oyuncu zýplayýnca enemy havaya bakmamasý için y'yi sýfýrlama
        Vector3 direction = currentTarget.position - transform.position;
        direction.y = 0f;
        direction.Normalize();
        //y ekseninin yerçekimi hýzýný koruma
        Vector3 velocity = direction *moveSpeed;
        rb.linearVelocity = new Vector3(velocity.x, rb.linearVelocity.y, velocity.z);
        //Oyuncuya doðru yavaþça dön
        if(direction != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 10f * Time.fixedDeltaTime);
        }
    }
}
