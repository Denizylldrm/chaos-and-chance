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
    private bool isDancing = false;
    private float danceEndTime = 0f;
    private Transform danceHips;
    private SkinnedMeshRenderer[] danceRenderers;
    private Mesh dancePoseMesh;
    private readonly System.Collections.Generic.List<Vector3> dancePoseVertices = new();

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

    [Header("Model Yön Düzeltmesi (Sola Eðimli Koþan Mixamo Modelleri Ýçin)")]
    [Tooltip("Karakter W ile düz giderken sola dönük duruyorsa buradan açýsýný düzeltir (Alien için otomatik +32 derece uygulanýr)")]
    [Range(-90f, 90f)] public float modelYawCorrection = 0f;

    [Header("Zýplamada Sað El Asa / Silah Tutuþunu Koru (Alien & Magma)")]
    [Tooltip("Açýksa karakter zýpladýðýnda veya havada süzülürken sað kolu asayý koþarkenki açýsýyla tutmaya devam eder.")]
    public bool preserveRightHandWeaponGrip = false;
    private Transform rightShoulderBone;
    private Transform rightUpperArmBone;
    private Transform rightLowerArmBone;
    private Transform rightHandBone;
    private Quaternion groundedRightShoulderRot;
    private Quaternion groundedRightUpperArmRot;
    private Quaternion groundedRightLowerArmRot;
    private Quaternion groundedRightHandRot;
    private bool hasCapturedGroundedArmPose = false;

    private float jumpAnimGraceTimer = 0f;

    [SerializeField] private bool alignLeftFootWhenWalkingBackward;
    private Transform leftFootBone;
    private Transform rightFootBone;
    private Quaternion leftFootAxes;
    private bool hasLeftFootAxes;
    private Quaternion groundedLeftFootLocalRot;
    private Quaternion groundedRightFootLocalRot;
    private bool hasCapturedGroundedFootPose = false;

    private bool isSoldierCharacter = false;
    private int soldierGroundedBlendTreeHash = 0;
    private int soldierGroundedStatePathHash;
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
                danceHips = animator.GetBoneTransform(HumanBodyBones.Hips);
                leftFootBone = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                rightFootBone = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                if (alignLeftFootWhenWalkingBackward && leftFootBone != null)
                {
                    Transform leftToes = animator.GetBoneTransform(HumanBodyBones.LeftToes);
                    if (leftToes != null)
                    {
                        Vector3 toes = leftFootBone.InverseTransformDirection(leftToes.position - leftFootBone.position);
                        Vector3 side = leftFootBone.InverseTransformDirection(animator.transform.right);
                        leftFootAxes = Quaternion.LookRotation(toes, Vector3.Cross(toes, side));
                        hasLeftFootAxes = true;
                    }
                }
                rightShoulderBone = animator.GetBoneTransform(HumanBodyBones.RightShoulder);
                rightUpperArmBone = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                rightLowerArmBone = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
                rightHandBone = animator.GetBoneTransform(HumanBodyBones.RightHand);
            }
        }

        // Yeþil kapsülü (CharacterController) karakterin boyuna tam oturt ve çakýþan Rigidbody'yi düzelt!
        AutoFitCharacterControllerToMesh();

        DetectIfSoldierAndCaptureGroundedState();

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
        SetupFootstepDustVFX();
    }

    [ContextMenu("Yeþil Kapsülü (CharacterController) Karakter Boyuna Þimdi Oturt")]
    public void AutoFitCharacterControllerToMesh()
    {
        if (controller == null) controller = GetComponent<CharacterController>();
        if (controller == null) return;

        // 1. Eðer karakterde Rigidbody varsa, CharacterController ile çakýþmamasý için Kinematic yap ve yerçekimini kapat
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.useGravity = false;
            rb.isKinematic = true;
        }

        // 2. Ayaklarýn altýnda ikinci bir yeþil kapsül olarak görünen fazladan CapsuleCollider varsa devre dýþý býrak
        CapsuleCollider[] extraCapsules = GetComponentsInChildren<CapsuleCollider>(true);
        for (int i = 0; i < extraCapsules.Length; i++)
        {
            if (extraCapsules[i] != null && !extraCapsules[i].isTrigger)
            {
                extraCapsules[i].enabled = false;
            }
        }

        // 3. Karakterin gerçek Mesh yüksekliðini (ayak tabanýndan tepeye) ölç ve CharacterController'ý tam üstüne oturt
        SkinnedMeshRenderer[] skinnedMeshes = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        if (skinnedMeshes != null && skinnedMeshes.Length > 0)
        {
            Bounds combinedBounds = skinnedMeshes[0].bounds;
            for (int i = 1; i < skinnedMeshes.Length; i++)
            {
                if (skinnedMeshes[i] != null)
                    combinedBounds.Encapsulate(skinnedMeshes[i].bounds);
            }

            float scaleY = Mathf.Max(0.01f, transform.lossyScale.y);
            // Keep the prefab's sole alignment when resizing the capsule to the model.
            float capsuleBottom = controller.center.y - controller.height * 0.5f;
            float measuredHeight = Mathf.Clamp(combinedBounds.size.y / scaleY, 1.4f, 2.8f);

            controller.height = measuredHeight;
            controller.radius = Mathf.Clamp(measuredHeight * 0.18f, 0.28f, 0.45f);
            controller.center = new Vector3(0f, capsuleBottom + measuredHeight * 0.5f, 0f);
        }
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
        bool isAlien = checkName.Contains("alien") || checkName.Contains("uzay") ||
                       (weapon != null && weapon.characterPreset == WeaponCharacterPreset.Alien);
        bool isMagma = checkName.Contains("magma") || checkName.Contains("pyro") || checkName.Contains("fire") || checkName.Contains("ates") || checkName.Contains("ateþ") ||
                       (weapon != null && weapon.characterPreset == WeaponCharacterPreset.Magma);

        if (isAlien || isMagma)
        {
            preserveRightHandWeaponGrip = true;
        }

        // TÜM KARAKTERLER KAMERANIN BAKTIÐI YERE DÜMDÜZ (0 DERECE) BAKSIN:
        if (isAlien)
        {
            modelYawCorrection = 0f;
        }

        if (checkName.Contains("soldier") || checkName.Contains("asker") || isAlien || isMagma ||
            (weapon != null && weapon.characterPreset == WeaponCharacterPreset.Soldier))
        {
            isSoldierCharacter = true;
            faceCameraDirection = true;

            ShooterCameraSync camSync = GetComponent<ShooterCameraSync>();
            if (camSync == null) camSync = gameObject.AddComponent<ShooterCameraSync>();
            camSync.syncWithCamera = true;
        }

        if (isSoldierCharacter && animator != null && !hasCapturedSoldierBlendTree)
        {
            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            if (stateInfo.shortNameHash != 0)
            {
                soldierGroundedBlendTreeHash = stateInfo.shortNameHash;
                soldierGroundedStatePathHash = stateInfo.fullPathHash;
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

        if (jumpAnimGraceTimer > 0f)
        {
            jumpAnimGraceTimer -= Time.deltaTime;
            isGroundedNow = false;
        }

        // Dans aktifse Locomotion/BlendTree'ye zorla geri döndürme!
        if (isDancing)
        {
            float moveMag = Mathf.Abs(animator.GetFloat("InputX")) + Mathf.Abs(animator.GetFloat("InputY"));
            if (!isGroundedNow || moveMag > 0.15f || (stats != null && stats.IsIncapacitated) || Time.time >= danceEndTime)
            {
                StopDanceEmote();
            }

            animator.SetBool("IsGrounded", isGroundedNow);
            wasGroundedLastFrame = isGroundedNow;
            return;
        }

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
                soldierGroundedStatePathHash = initInfo.fullPathHash;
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

            if (isDancing)
            {
                float rawHorizontal = Input.GetAxisRaw("Horizontal");
                float rawVertical = Input.GetAxisRaw("Vertical");
                if (Mathf.Abs(rawHorizontal) + Mathf.Abs(rawVertical) > 0.15f)
                {
                    horizontal = rawHorizontal;
                    vertical = rawVertical;
                }
            }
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

        // SPACE'E BASILDIÐI AN (veya havada 2. kez zýplandýðýnda) ÖNCE YENÝ JUMP ANÝMASYONUNU OYNAT!
        // Ardýndan Animator'daki Exit Time geçiþiyle otomatik olarak süzülmeye (Falling Idle) geçer.
        jumpAnimGraceTimer = 0.15f;
        if (animator != null)
        {
            StopDanceEmote(returnToLocomotion: false);
            animator.SetBool("IsGrounded", false);
            int jumpHash = Animator.StringToHash(animator.GetLayerName(0) + ".Jump");
            if (animator.HasState(0, jumpHash))
            {
                animator.Play(jumpHash, 0, 0f);
            }
        }

        if (stats == null || stats.isLocalPlayer)
        {
            AudioManager.PlayJump();
        }
    }

    private void LateUpdate()
    {
        if (faceCameraDirection && !UIManager.IsGamePausedOrModalOpen &&
            (stats == null || (stats.isLocalPlayer && !stats.IsIncapacitated)))
        {
            Transform camTr = cameraTransform != null ? cameraTransform : (Camera.main != null ? Camera.main.transform : null);
            if (camTr != null)
            {
                Vector3 camForward = camTr.forward;
                camForward.y = 0f;
                if (camForward.sqrMagnitude > 0.001f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(camForward.normalized);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 25f * Time.deltaTime);
                }
            }
        }

        if (animator == null) return;

        bool isDown = stats != null && (stats.isKnockedDown || stats.isDead);

        if (isDown)
        {
            Transform hips = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
            if (hips != null)
            {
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
            animator.transform.localRotation = initialModelLocalRot * Quaternion.Euler(0f, modelYawCorrection, 0f);
        }
        else if (Mathf.Abs(modelYawCorrection) > 0.01f && animator.isHuman)
        {
            Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            if (hips != null)
            {
                hips.rotation = Quaternion.AngleAxis(modelYawCorrection, Vector3.up) * hips.rotation;
            }
        }

        if (isDancing && danceHips != null)
        {
            KeepDancePoseAboveGround();
            return;
        }

        // SAÐ EL ASA / MIZRAK TUTUÞ KÝLÝDÝ (Alien ve Magma zýpladýðýnda asayý asla býrakmaz / savurmaz):
        if (preserveRightHandWeaponGrip && rightUpperArmBone != null && rightLowerArmBone != null && rightHandBone != null)
        {
            if (controller.isGrounded && jumpAnimGraceTimer <= 0f)
            {
                if (rightShoulderBone != null) groundedRightShoulderRot = rightShoulderBone.localRotation;
                groundedRightUpperArmRot = rightUpperArmBone.localRotation;
                groundedRightLowerArmRot = rightLowerArmBone.localRotation;
                groundedRightHandRot = rightHandBone.localRotation;
                hasCapturedGroundedArmPose = true;
            }
            else if (hasCapturedGroundedArmPose)
            {
                if (rightShoulderBone != null) rightShoulderBone.localRotation = groundedRightShoulderRot;
                rightUpperArmBone.localRotation = groundedRightUpperArmRot;
                rightLowerArmBone.localRotation = groundedRightLowerArmRot;
                rightHandBone.localRotation = groundedRightHandRot;
            }
        }

        if (leftFootBone == null || rightFootBone == null) return;

        float currentInputY = animator.GetFloat("InputY");
        bool isMovingBackward = currentInputY < -0.1f;
        bool alignLeftFoot = hasLeftFootAxes && isMovingBackward && animator.GetBool("IsGrounded");
        if (alignLeftFoot)
        {
            // Keep the step's ankle pitch and remove the backward clip's sideways twist.
            Transform model = animator.transform;
            Vector3 animatedToes = leftFootBone.rotation * (leftFootAxes * Vector3.forward);
            Vector3 alignedToes = model.forward * Vector3.ProjectOnPlane(animatedToes, model.up).magnitude
                                + model.up * Vector3.Dot(animatedToes, model.up);
            leftFootBone.rotation = Quaternion.LookRotation(alignedToes, Vector3.Cross(alignedToes, model.right))
                                  * Quaternion.Inverse(leftFootAxes);
        }

        // Sadece düz/ileri giderken veya dururken referans saðlam ayak açýsýný kaydet
        if (controller.isGrounded && !isMovingBackward)
        {
            groundedLeftFootLocalRot = leftFootBone.localRotation;
            groundedRightFootLocalRot = rightFootBone.localRotation;
            hasCapturedGroundedFootPose = true;
        }
        else if (isMovingBackward && hasCapturedGroundedFootPose)
        {
            if (!alignLeftFoot)
            {
                leftFootBone.localRotation = Quaternion.Slerp(
                    leftFootBone.localRotation,
                    groundedLeftFootLocalRot,
                    0.95f
                );
            }
            rightFootBone.localRotation = Quaternion.Slerp(
                rightFootBone.localRotation,
                groundedRightFootLocalRot,
                0.55f
            );
        }
        else if (!controller.isGrounded && fixAirborneFeet && hasCapturedGroundedFootPose)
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

    private void KeepDancePoseAboveGround()
    {
        if (dancePoseMesh == null)
        {
            dancePoseMesh = new Mesh();
            danceRenderers = animator.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        }

        // Use the rendered pose so inverted dances can make contact with the head or hands.
        float groundY = controller.bounds.min.y;
        float lowestY = groundY;
        foreach (SkinnedMeshRenderer skin in danceRenderers)
        {
            if (skin == null || !skin.enabled || !skin.gameObject.activeInHierarchy || skin.sharedMesh == null) continue;

            skin.BakeMesh(dancePoseMesh);
            dancePoseMesh.GetVertices(dancePoseVertices);
            Vector4 worldY = skin.localToWorldMatrix.GetRow(1);
            foreach (Vector3 vertex in dancePoseVertices)
            {
                float vertexY = worldY.x * vertex.x + worldY.y * vertex.y + worldY.z * vertex.z + worldY.w;
                lowestY = Mathf.Min(lowestY, vertexY);
            }
        }

        danceHips.position += Vector3.up * (groundY - lowestY);
    }

    private void OnDestroy()
    {
        if (dancePoseMesh != null)
            Destroy(dancePoseMesh);
    }

    public void PlayDanceEmote(string stateName, AnimationClip overrideClip = null, bool loop = true)
    {
        if (animator == null || (stats != null && stats.IsIncapacitated)) return;

        string baseLayer = animator.GetLayerName(0);
        string[] candidates =
        {
            stateName,
            overrideClip != null ? overrideClip.name : null,
            stateName?.Replace(" ", ""),
            stateName?.Replace(" Dancing", "").Replace(" Dance", "")
        };

        foreach (string candidate in candidates)
        {
            if (string.IsNullOrEmpty(candidate)) continue;

            string statePath = candidate.StartsWith(baseLayer + ".", System.StringComparison.Ordinal)
                ? candidate
                : baseLayer + "." + candidate;
            int stateHash = Animator.StringToHash(statePath);
            if (!animator.HasState(0, stateHash)) continue;

            isDancing = true;
            danceEndTime = loop ? Time.time + 999f : Time.time + (overrideClip != null ? overrideClip.length : 3.5f);

            for (int i = 1; i < animator.layerCount; i++)
            {
                animator.SetLayerWeight(i, 0f);
            }

            animator.CrossFadeInFixedTime(stateHash, 0.12f, 0);
            return;
        }
    }

    public void StopDanceEmote(bool returnToLocomotion = true)
    {
        if (!isDancing) return;
        isDancing = false;

        if (animator != null)
        {
            if (initialLayerWeights != null)
            {
                for (int i = 1; i < initialLayerWeights.Length && i < animator.layerCount; i++)
                {
                    animator.SetLayerWeight(i, initialLayerWeights[i]);
                }
            }

            if (!returnToLocomotion) return;

            string baseLayer = animator.GetLayerName(0);
            int locomotionHash = hasCapturedSoldierBlendTree
                ? soldierGroundedStatePathHash
                : Animator.StringToHash(baseLayer + ".Locomotion");
            if (!animator.HasState(0, locomotionHash))
                locomotionHash = Animator.StringToHash(baseLayer + ".Blend Tree");

            if (animator.HasState(0, locomotionHash))
                animator.Play(locomotionHash, 0, 0f);
        }
    }
}