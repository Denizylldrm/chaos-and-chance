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

    [Header("Havada Ayak Bileði Düzeltmesi")]
    [Tooltip("Açýksa havada süzülürken (Falling Idle) içe bükülen ayak bileklerini düzeltir.")]
    public bool fixAirborneFeet = true;
    [Range(0f, 1f)] public float footFixStrength = 0.85f;
    [Range(-40f, 40f)] public float airFootPitchOffset = 8f;

    private CharacterController controller;
    private PlayerStats stats;
    private Vector3 velocity;
    private Vector3 jumpForwardMomentum;

    private Animator animator;
    private Vector3 initialModelLocalPos;
    private Quaternion initialModelLocalRot;

    // Ayak kemikleri ve yerdeki doðal açýlarý
    private Transform leftFootBone;
    private Transform rightFootBone;
    private Quaternion groundedLeftFootLocalRot;
    private Quaternion groundedRightFootLocalRot;
    private bool hasCapturedGroundedFootPose = false;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        stats = GetComponent<PlayerStats>();
        animator = GetComponentInChildren<Animator>();

        if (animator != null)
        {
            // Alt modelin prefabdaki orijinal duruþunu kaydet ve Root Motion kaymasýný kapat
            animator.applyRootMotion = false;
            initialModelLocalPos = animator.transform.localPosition;
            initialModelLocalRot = animator.transform.localRotation;

            if (animator.isHuman)
            {
                leftFootBone = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                rightFootBone = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            }
        }

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
    }

    private void Update()
    {
        bool isGrounded = controller.isGrounded;

        if (isGrounded && velocity.y < 0f)
        {
            velocity.y = -2f;
            jumpForwardMomentum = Vector3.zero;
        }

        // Eðer bu karakter baþka bir bilgisayardaki oyuncuya aitse klavye komutlarýný okuma
        if (stats != null && !stats.isLocalPlayer)
        {
            if (animator != null)
            {
                animator.SetFloat("InputX", 0f);
                animator.SetFloat("InputY", 0f);
                animator.SetBool("IsGrounded", isGrounded);
            }

            velocity.y += gravity * Time.deltaTime;
            controller.Move(new Vector3(0f, velocity.y, 0f) * Time.deltaTime);
            return;
        }

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        Vector3 inputDir = new Vector3(horizontal, 0f, vertical);
        if (inputDir.sqrMagnitude > 1f) inputDir.Normalize();

        Vector3 moveDir = Vector3.zero;

        if (animator != null)
        {
            animator.SetFloat("InputX", horizontal);
            animator.SetFloat("InputY", vertical);
            animator.SetBool("IsGrounded", isGrounded);
        }

        // 1. Hareket Yönünü Hesaplama
        if (inputDir.magnitude >= 0.1f)
        {
            float camYaw = cameraTransform != null ? cameraTransform.eulerAngles.y : transform.eulerAngles.y;
            float moveAngle = Mathf.Atan2(inputDir.x, inputDir.z) * Mathf.Rad2Deg + camYaw;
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

        Vector3 finalMovement = (moveDir.normalized * (inputDir.magnitude >= 0.1f ? stats.moveSpeed : 0f)) + jumpForwardMomentum + new Vector3(0f, velocity.y, 0f);
        controller.Move(finalMovement * Time.deltaTime);
    }

    private void LateUpdate()
    {
        if (animator == null) return;

        // Alt modelin kendi kendine saða/sola dönmesini engelle, prefabdaki orijinal konumunda sabit tut
        if (animator.transform != transform)
        {
            animator.transform.localPosition = initialModelLocalPos;
            animator.transform.localRotation = initialModelLocalRot;
        }

        if (leftFootBone == null || rightFootBone == null) return;

        // Karakter yerdeyken doðal ayak bileði açýsýný referans olarak kaydet
        if (controller.isGrounded)
        {
            groundedLeftFootLocalRot = leftFootBone.localRotation;
            groundedRightFootLocalRot = rightFootBone.localRotation;
            hasCapturedGroundedFootPose = true;
        }
        // Karakter havadayken (Falling Idle) içe burkulan bilekleri yerdeki doðal açýsýna göre düzelt
        else if (fixAirborneFeet && hasCapturedGroundedFootPose)
        {
            Quaternion pitchOffset = Quaternion.Euler(airFootPitchOffset, 0f, 0f);

            leftFootBone.localRotation = Quaternion.Slerp(
                leftFootBone.localRotation,
                groundedLeftFootLocalRot * pitchOffset,
                footFixStrength
            );

            rightFootBone.localRotation = Quaternion.Slerp(
                rightFootBone.localRotation,
                groundedRightFootLocalRot * pitchOffset,
                footFixStrength
            );
        }
    }
}