using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerStats))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Referanslar")]
    public Transform cameraTransform;

    [Header("Hareket ve Yön Modu")]
    [Tooltip("Açýksa karakter daima kameranýn baktýðý yere (niþangaha) bakar. Vur-kaç (Kiting) için mükemmeldir.")]
    public bool faceCameraDirection = true;

    [Header("Fizik Hissiyatý Ayarlarý")]
    public float gravity = -35f;
    public float rotationSpeed = 15f;
    public float airDrag = 2.5f;

    private CharacterController controller;
    private PlayerStats stats;
    private Vector3 velocity;
    private Vector3 jumpForwardMomentum;

    // YENÝ: Arkeolog karakterinin animasyon beyni
    private Animator animator;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        stats = GetComponent<PlayerStats>();

        // YENÝ: Player'ýn içindeki (çocuðundaki) Animator bileþenini otomatik bulur
        animator = GetComponentInChildren<Animator>();

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
    }

    private void Update()
    {
        bool isGrounded = controller.isGrounded;

        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
            jumpForwardMomentum = Vector3.zero;
        }

        // YENÝ: Animasyonlarýn yumuþak (Smooth) geçmesi için GetAxisRaw yerine GetAxis kullanýyoruz
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        Vector3 inputDir = new Vector3(horizontal, 0f, vertical).normalized;
        Vector3 moveDir = Vector3.zero;

        // YENÝ: Klavyeden gelen WASD (X ve Y) deðerlerini doðrudan kurduðumuz Blend Tree'ye gönder
        if (animator != null)
        {
            animator.SetFloat("InputX", horizontal);
            animator.SetFloat("InputY", vertical);
        }

        // 1. Hareket Yönünü Hesaplama
        if (inputDir.magnitude >= 0.1f)
        {
            float moveAngle = Mathf.Atan2(inputDir.x, inputDir.z) * Mathf.Rad2Deg + cameraTransform.eulerAngles.y;
            moveDir = Quaternion.Euler(0f, moveAngle, 0f) * Vector3.forward;

            if (!faceCameraDirection)
            {
                Quaternion targetRotation = Quaternion.Euler(0f, moveAngle, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }
        }

        // 2. Kiting (Vur-Kaç) Yön Modu
        if (faceCameraDirection && cameraTransform != null)
        {
            float cameraYaw = cameraTransform.eulerAngles.y;
            Quaternion targetRotation = Quaternion.Euler(0f, cameraYaw, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        // Zýplama
        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            velocity.y = Mathf.Sqrt(stats.jumpForce * -2f * gravity);

            if (moveDir.magnitude >= 0.1f)
            {
                jumpForwardMomentum = moveDir.normalized * stats.jumpDistance;
            }
        }

        if (!isGrounded)
        {
            jumpForwardMomentum = Vector3.Lerp(jumpForwardMomentum, Vector3.zero, airDrag * Time.deltaTime);
        }

        velocity.y += gravity * Time.deltaTime;

        Vector3 finalMovement = (moveDir.normalized * stats.moveSpeed) + jumpForwardMomentum + new Vector3(0f, velocity.y, 0f);
        controller.Move(finalMovement * Time.deltaTime);
    }
}