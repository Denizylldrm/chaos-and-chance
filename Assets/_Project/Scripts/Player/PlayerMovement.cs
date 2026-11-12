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

    [Header("Yere Düþme (Knockdown) Zemin Uyum Ayarý")]
    [Header("Yere Düþme (Knockdown) Zemin ve Duruþ Otomatik Hizalama")]
    [Tooltip("Yere düþtüðünde ellerin yerin altýna girmemesi için ekstra yükseklik (Otomatik hesaba eklenir)")]
    public float knockdownHeightOffset = 0.22f;
    [Tooltip("Yere düþtüðünde havada kalan ayaklarý yere indiren eðim açýsý")]
    public float knockdownFootDownPitch = 12f;
    private float currentKnockdownVerticalLift = 0f;

    private CharacterController controller;
    private PlayerStats stats;
    private Vector3 velocity;
    private Vector3 jumpForwardMomentum;
    private int currentAirJumpsUsed = 0;

    private Animator animator;
    private Vector3 initialModelLocalPos;
    private Quaternion initialModelLocalRot;

    private Transform leftFootBone;
    private Transform rightFootBone;
    private Quaternion groundedLeftFootLocalRot;
    private Quaternion groundedRightFootLocalRot;
    private bool hasCapturedGroundedFootPose = false;

    private bool isSoldierCharacter = false;
    private int soldierGroundedBlendTreeHash = 0;
    private bool hasCapturedSoldierBlendTree = false;
    private bool wasGroundedLastFrame = true;
    private ParticleSystem footstepDustPS;
    private bool leftFootWasDown = true;
    private bool rightFootWasDown = true;
    private float lastLeftStepTime = 0f;
    private float lastRightStepTime = 0f;
    private float fallbackStepTimer = 0f; private float[] initialLayerWeights;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        stats = GetComponent<PlayerStats>();
        animator = GetComponentInChildren<Animator>();

        if (animator != null)
        {
            animator.applyRootMotion = false;
            initialModelLocalPos = animator.transform.localPosition;
            initialModelLocalRot = animator.transform.localRotation;

            if (animator.layerCount > 0)
            {
                initialLayerWeights = new float[animator.layerCount];
                for (int i = 0; i < animator.layerCount; i++)
                {
                    initialLayerWeights[i] = animator.GetLayerWeight(i);
                }
            }

            if (animator.isHuman)
            {
                leftFootBone = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                rightFootBone = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            }
        }

        DetectIfSoldierAndCaptureGroundedState();

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
        SetupFootstepDustVFX();
    }

    private void Start()
    {
        DetectIfSoldierAndCaptureGroundedState();
    }

    private void DetectIfSoldierAndCaptureGroundedState()
    {
        string checkName = gameObject.name.ToLowerInvariant();
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            checkName += " " + animator.runtimeAnimatorController.name.ToLowerInvariant();
        }
        if (stats != null && stats.assignedCharacterData != null)
        {
            checkName += " " + stats.assignedCharacterData.characterName.ToLowerInvariant();
        }

        Weapon weapon = GetComponentInChildren<Weapon>(true);
        if (checkName.Contains("soldier") || checkName.Contains("asker") ||
            (weapon != null && weapon.characterPreset == WeaponCharacterPreset.Soldier))
        {
            isSoldierCharacter = true;
        }

        if (isSoldierCharacter && animator != null && !hasCapturedSoldierBlendTree)
        {
            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            if (stateInfo.shortNameHash != 0)
            {
                soldierGroundedBlendTreeHash = stateInfo.shortNameHash;
                hasCapturedSoldierBlendTree = true;
            }
        }
    }

    public void PlayKnockdownAnimation()
    {
        if (animator == null) return;

        animator.SetFloat("InputX", 0f);
        animator.SetFloat("InputY", 0f);

        // Üst gövde katmanlarýný (GripLayer, EsyaTutma, KartTutma, KilicTutma) sýfýrla
        for (int i = 1; i < animator.layerCount; i++)
        {
            animator.SetLayerWeight(i, 0f);
        }

        // Animator'da kutunun adý ne olursa olsun otomatik bul ve oynat
        string[] possibleStateNames = { "Knockdown", "Knocked Down", "Falling Down", "KnockedDown", "FallingDown", "mixamo.com" };
        bool foundState = false;

        foreach (string stName in possibleStateNames)
        {
            int hash = Animator.StringToHash(stName);
            if (animator.HasState(0, hash))
            {
                // mixamo.com sadece Locomotion dýþýndaysa kullanýlsýn
                if (stName == "mixamo.com" && animator.GetCurrentAnimatorStateInfo(0).IsName("mixamo.com"))
                    continue;

                animator.CrossFadeInFixedTime(hash, 0.12f, 0);
                foundState = true;
                break;
            }
        }

        if (!foundState)
        {
            Debug.LogWarning($"[{gameObject.name}] Animator Controller ({animator.runtimeAnimatorController.name}) içinde 'Knockdown' kutusu bulunamadý! Lütfen Base Layer'a Knockdown kutusunu yapýþtýrýn.");
        }
    }

    public void PlayStandUpAnimation()
    {
        if (gameObject.activeInHierarchy)
            StartCoroutine(StandUpRoutine());
    }

    private System.Collections.IEnumerator StandUpRoutine()
    {
        if (stats != null) stats.isStandingUp = true;
        currentKnockdownVerticalLift = 0f;

        if (animator != null)
        {
            string[] standUpNames = { "StandUp", "Stand Up", "Standing Up", "Getting Up", "GettingUp" };
            foreach (string sName in standUpNames)
            {
                int hash = Animator.StringToHash(sName);
                if (animator.HasState(0, hash))
                {
                    animator.CrossFadeInFixedTime(hash, 0.15f, 0);
                    yield return new WaitForSeconds(1.35f);
                    break;
                }
            }

            if (initialLayerWeights != null)
            {
                for (int i = 1; i < initialLayerWeights.Length && i < animator.layerCount; i++)
                {
                    animator.SetLayerWeight(i, initialLayerWeights[i]);
                }
            }

            if (hasCapturedSoldierBlendTree && soldierGroundedBlendTreeHash != 0)
                animator.CrossFadeInFixedTime(soldierGroundedBlendTreeHash, 0.15f, 0);
            else if (animator.HasState(0, Animator.StringToHash("Locomotion")))
                animator.CrossFadeInFixedTime("Locomotion", 0.15f, 0);
            else if (animator.HasState(0, Animator.StringToHash("Blend Tree")))
                animator.CrossFadeInFixedTime("Blend Tree", 0.15f, 0);
        }

        if (stats != null) stats.isStandingUp = false;
    }

    private void UpdateCharacterAnimatorGroundedState(bool isGroundedNow)
    {
        if (animator == null) return;

        if (!isSoldierCharacter)
        {
            animator.SetBool("IsGrounded", isGroundedNow);
            wasGroundedLastFrame = isGroundedNow;
            return;
        }

        if (!hasCapturedSoldierBlendTree && isGroundedNow)
        {
            AnimatorStateInfo initInfo = animator.GetCurrentAnimatorStateInfo(0);
            if (initInfo.shortNameHash != 0)
            {
                soldierGroundedBlendTreeHash = initInfo.shortNameHash;
                hasCapturedSoldierBlendTree = true;
            }
        }

        animator.SetBool("IsGrounded", isGroundedNow);

        if (isGroundedNow && hasCapturedSoldierBlendTree)
        {
            AnimatorStateInfo currentState = animator.GetCurrentAnimatorStateInfo(0);
            bool justLanded = !wasGroundedLastFrame && isGroundedNow;

            if (justLanded)
            {
                animator.CrossFadeInFixedTime(soldierGroundedBlendTreeHash, 0.10f, 0);
            }
            else if (!animator.IsInTransition(0) && currentState.shortNameHash != soldierGroundedBlendTreeHash)
            {
                animator.CrossFadeInFixedTime(soldierGroundedBlendTreeHash, 0.08f, 0);
            }

            if (initialLayerWeights != null)
            {
                for (int i = 1; i < initialLayerWeights.Length && i < animator.layerCount; i++)
                {
                    animator.SetLayerWeight(i, initialLayerWeights[i]);
                }
            }
        }

        wasGroundedLastFrame = isGroundedNow;
    }

    private void Update()
    {
        bool isGrounded = controller.isGrounded;

        if (isGrounded && velocity.y < 0f)
        {
            velocity.y = -2f;
            jumpForwardMomentum = Vector3.zero;
            currentAirJumpsUsed = 0;
        }

        if (stats != null && stats.IsIncapacitated)
        {
            velocity.y += gravity * Time.deltaTime;
            controller.Move(new Vector3(0f, velocity.y, 0f) * Time.deltaTime);
            return;
        }

        if (stats != null && !stats.isLocalPlayer)
        {

            if (stats != null && stats.IsIncapacitated)
            {
                velocity.y += gravity * Time.deltaTime;
                controller.Move(new Vector3(0f, velocity.y, 0f) * Time.deltaTime);
                return;
            }

            if (NetworkManager.RemoteStates.TryGetValue(stats.playerSlotIndex, out var remoteState) && remoteState.hasReceivedData)
            {
                transform.position = Vector3.Lerp(transform.position, remoteState.targetPos, 15f * Time.deltaTime);
                transform.rotation = Quaternion.Slerp(transform.rotation, remoteState.targetRot, 15f * Time.deltaTime);

                if (animator != null)
                {
                    animator.SetFloat("InputX", remoteState.inputX);
                    animator.SetFloat("InputY", remoteState.inputY);
                    UpdateCharacterAnimatorGroundedState(remoteState.isGrounded);
                }
                return;
            }

            if (animator != null)
            {
                animator.SetFloat("InputX", 0f);
                animator.SetFloat("InputY", 0f);
                UpdateCharacterAnimatorGroundedState(isGrounded);
            }

            velocity.y += gravity * Time.deltaTime;
            controller.Move(new Vector3(0f, velocity.y, 0f) * Time.deltaTime);
            return;
        }

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        // --- DEÐÝÞEN KISIM BAÞLANGICI ---
        float horizontal = 0f;
        float vertical = 0f;
        bool jumpPressed = false;

        // SADECE ESC menüsü, Ayarlar veya Game Over paneli KAPALIYSA oyuncu girdilerini (WASD, Zýplama) oku!
        if (!UIManager.IsGamePausedOrModalOpen)
        {
            horizontal = Input.GetAxis("Horizontal");
            vertical = Input.GetAxis("Vertical");
            jumpPressed = Input.GetButtonDown("Jump");
        }

        Vector3 inputDir = new Vector3(horizontal, 0f, vertical);
        if (inputDir.sqrMagnitude > 1f) inputDir.Normalize();

        Vector3 moveDir = Vector3.zero;

        if (animator != null)
        {
            animator.SetFloat("InputX", horizontal);
            animator.SetFloat("InputY", vertical);
        }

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

        if (faceCameraDirection && cameraTransform != null)
        {
            float cameraYaw = cameraTransform.eulerAngles.y;
            Quaternion targetRotation = Quaternion.Euler(0f, cameraYaw, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        // Zýplama kontrolünü Input.GetButtonDown yerine bizim kilitli jumpPressed deðiþkenine baðladýk
        if (jumpPressed)
        {
            if (isGrounded)
            {
                PerformJump(moveDir);
                isGrounded = false;
            }
            else if (stats != null && currentAirJumpsUsed < stats.bonusAirJumps)
            {
                currentAirJumpsUsed++;
                PerformJump(moveDir);
                isGrounded = false;
            }
        }
        // --- DEÐÝÞEN KISIM BÝTÝÞÝ ---

        UpdateCharacterAnimatorGroundedState(isGrounded);

        UpdateCharacterAnimatorGroundedState(isGrounded);

        if (!isGrounded)
        {
            jumpForwardMomentum = Vector3.Lerp(jumpForwardMomentum, Vector3.zero, airDrag * Time.deltaTime);
        }

        velocity.y += gravity * Time.deltaTime;

        Vector3 finalMovement = (moveDir.normalized * (inputDir.magnitude >= 0.1f ? stats.moveSpeed : 0f)) + jumpForwardMomentum + new Vector3(0f, velocity.y, 0f);
        controller.Move(finalMovement * Time.deltaTime);

        HandleAnimationSyncedFootsteps(inputDir.magnitude, wasGroundedLastFrame, controller.isGrounded);
    }

    private void HandleAnimationSyncedFootsteps(float inputMagnitude, bool wasGroundedBeforeMove, bool isGroundedNow)
    {
        // 1. Zýplayýp yere indiði an: Ýniþ sesi ve tok toz bulutu
        if (!wasGroundedBeforeMove && isGroundedNow)
        {
            if (footstepDustPS != null) footstepDustPS.Emit(10);
            if (stats == null || stats.isLocalPlayer) AudioManager.PlayLand();
            leftFootWasDown = true;
            rightFootWasDown = true;
            return;
        }

        // Havadaysa veya karakter duruyorsa adým sesi çalma
        if (!isGroundedNow || inputMagnitude < 0.15f)
        {
            leftFootWasDown = false;
            rightFootWasDown = false;
            return;
        }

        // 2. Humanoid Ayak Kemikleri Varsa: Gerçek Sað ve Sol Ayak Yere Basma Anýný Yakala!
        if (leftFootBone != null && rightFootBone != null && animator != null)
        {
            // Ýki ayaðýn birbirine göre dikey yüksekliðini karþýlaþtýr (Hangi ayak aþaðýdaysa o basýyordur)
            float leftY = leftFootBone.position.y;
            float rightY = rightFootBone.position.y;
            float diff = leftY - rightY;

            // Sol ayak sað ayaktan belirgin þekilde aþaðý indiyse -> SOL ADIM!
            bool isLeftDownNow = diff < -0.025f;
            // Sað ayak sol ayaktan belirgin þekilde aþaðý indiyse -> SAÐ ADIM!
            bool isRightDownNow = diff > 0.025f;

            if (isLeftDownNow && !leftFootWasDown && Time.time - lastLeftStepTime > 0.22f)
            {
                lastLeftStepTime = Time.time;
                if (footstepDustPS != null) footstepDustPS.Emit(2);
                if (stats == null || stats.isLocalPlayer) AudioManager.PlayFootstep(false);
            }

            if (isRightDownNow && !rightFootWasDown && Time.time - lastRightStepTime > 0.22f)
            {
                lastRightStepTime = Time.time;
                if (footstepDustPS != null) footstepDustPS.Emit(2);
                if (stats == null || stats.isLocalPlayer) AudioManager.PlayFootstep(true);
            }

            leftFootWasDown = isLeftDownNow;
            rightFootWasDown = isRightDownNow;
        }
        else
        {
            // Yedek (Humanoid olmayan model varsa): Doðal koþma ritmi (Saniyede ~2.6 adým)
            fallbackStepTimer -= Time.deltaTime;
            if (fallbackStepTimer <= 0f)
            {
                rightFootWasDown = !rightFootWasDown;
                if (footstepDustPS != null) footstepDustPS.Emit(2);
                if (stats == null || stats.isLocalPlayer) AudioManager.PlayFootstep(rightFootWasDown);
                fallbackStepTimer = 0.38f;
            }
        }
    }

    private void SetupFootstepDustVFX()
    {
        Transform existing = transform.Find("VFX_FootstepDust");
        if (existing != null)
        {
            footstepDustPS = existing.GetComponent<ParticleSystem>();
            return;
        }

        GameObject dustObj = new GameObject("VFX_FootstepDust");
        dustObj.transform.SetParent(transform, false);
        dustObj.transform.localPosition = new Vector3(0f, 0.08f, 0f);

        footstepDustPS = dustObj.AddComponent<ParticleSystem>();
        var main = footstepDustPS.main;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.3f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.32f);
        main.gravityModifier = -0.15f;
        main.startColor = new Color(0.88f, 0.86f, 0.82f, 0.55f);

        var emission = footstepDustPS.emission;
        emission.rateOverTime = 0f;

        var shape = footstepDustPS.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.25f;

        var sizeOverLifetime = footstepDustPS.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.8f, 1f, 0f));

        var renderer = dustObj.GetComponent<ParticleSystemRenderer>();
        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        renderer.sharedMaterial = new Material(sh);
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private void PerformJump(Vector3 moveDir)
    {
        velocity.y = Mathf.Sqrt(stats.jumpForce * -2f * gravity);

        if (moveDir.magnitude >= 0.1f)
        {
            jumpForwardMomentum = moveDir.normalized * stats.jumpDistance;
        }

        if (stats == null || stats.isLocalPlayer)
        {
            AudioManager.PlayJump();
        }
    }

    private void LateUpdate()
    {
        if (animator == null) return;

        bool isDown = stats != null && (stats.isKnockedDown || stats.isDead);

        if (isDown)
        {
            // Karakter yerdeyken Hips (Kalça) ve Ellerin yerin altýna girmesini engelleyen canlý kemik hizalama:
            Transform hips = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
            if (hips != null)
            {
                // 1. Kalçayý ve elleri yerin üstüne çýkar
                Transform leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                Transform rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);

                float groundY = transform.position.y;
                float lowestBoneY = hips.position.y;
                if (leftHand != null) lowestBoneY = Mathf.Min(lowestBoneY, leftHand.position.y);
                if (rightHand != null) lowestBoneY = Mathf.Min(lowestBoneY, rightHand.position.y);

                float neededLift = (groundY + 0.08f) - lowestBoneY;
                float targetLift = Mathf.Max(knockdownHeightOffset, neededLift);
                currentKnockdownVerticalLift = Mathf.Lerp(currentKnockdownVerticalLift, Mathf.Clamp(targetLift, 0.05f, 0.65f), 12f * Time.deltaTime);

                hips.position += Vector3.up * currentKnockdownVerticalLift;

                // 2. Havada kalan bacaklarý/ayaklarý zemine doðru doðal açýyla indir
                Transform leftUpperLeg = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                Transform rightUpperLeg = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                if (leftUpperLeg != null)
                    leftUpperLeg.localRotation *= Quaternion.Euler(knockdownFootDownPitch, 0f, 0f);
                if (rightUpperLeg != null)
                    rightUpperLeg.localRotation *= Quaternion.Euler(knockdownFootDownPitch, 0f, 0f);
            }
            return;
        }

        currentKnockdownVerticalLift = 0f;

        if (animator.transform != transform)
        {
            animator.transform.localPosition = initialModelLocalPos;
            animator.transform.localRotation = initialModelLocalRot;
        }

        if (leftFootBone == null || rightFootBone == null) return;

        if (controller.isGrounded)
        {
            groundedLeftFootLocalRot = leftFootBone.localRotation;
            groundedRightFootLocalRot = rightFootBone.localRotation;
            hasCapturedGroundedFootPose = true;
        }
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