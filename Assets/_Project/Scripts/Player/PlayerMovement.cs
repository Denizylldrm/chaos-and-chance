using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerStats))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Referanslar")]
    public Transform cameraTransform;

    [Header("Fizik Hissiyatý Ayarlarý")]
    [Tooltip("Yerçekimi (Megabonk tarzý seri düþüþ için -35 idealdir)")]
    public float gravity = -35f;

    [Tooltip("Karakterin bastýðýn yöne dönme hýzý")]
    public float rotationSpeed = 15f;

    [Tooltip("Zýplama uzaklýðý ivmesinin havada azalma hýzý")]
    public float airDrag = 2.5f;

    private CharacterController controller;
    private PlayerStats stats;
    private Vector3 velocity;
    private Vector3 jumpForwardMomentum;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        stats = GetComponent<PlayerStats>();

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
    }

    private void Update()
    {
        bool isGrounded = controller.isGrounded;

        // Yere deðdiðinde dikey hýzý ve ileri fýrlama ivmesini sýfýrla
        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
            jumpForwardMomentum = Vector3.zero;
        }

        // WASD Girdileri
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");
        Vector3 inputDir = new Vector3(horizontal, 0f, vertical).normalized;

        Vector3 moveDir = Vector3.zero;

        // Karakteri kameranýn baktýðý yöne göre hareket ettir ve döndür
        if (inputDir.magnitude >= 0.1f)
        {
            float targetAngle = Mathf.Atan2(inputDir.x, inputDir.z) * Mathf.Rad2Deg + cameraTransform.eulerAngles.y;
            Quaternion targetRotation = Quaternion.Euler(0f, targetAngle, 0f);

            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            moveDir = Quaternion.Euler(0f, targetAngle, 0f) * Vector3.forward;
        }

        // Zýplama (Space)
        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            // Zýplama Þiddeti (Yükseklik)
            velocity.y = Mathf.Sqrt(stats.jumpForce * -2f * gravity);

            // Zýplama Uzaklýðý (Ýleri doðru ekstra ivme)
            if (moveDir.magnitude >= 0.1f)
            {
                jumpForwardMomentum = moveDir.normalized * stats.jumpDistance;
            }
        }

        // Havada ileri fýrlama gücünü yumuþakça sönümle
        if (!isGrounded)
        {
            jumpForwardMomentum = Vector3.Lerp(jumpForwardMomentum, Vector3.zero, airDrag * Time.deltaTime);
        }

        // Yerçekimi
        velocity.y += gravity * Time.deltaTime;

        // Koþu Hýzý + Zýplama Uzaklýðý + Yerçekimi birleþimi
        Vector3 finalMovement = (moveDir.normalized * stats.moveSpeed) + jumpForwardMomentum + new Vector3(0f, velocity.y, 0f);
        controller.Move(finalMovement * Time.deltaTime);
    }
}