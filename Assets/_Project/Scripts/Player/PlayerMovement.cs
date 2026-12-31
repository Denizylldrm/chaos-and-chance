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
    private const float HeadSpinEntryBlendDuration = 0.32f;
    private const float HeadSpinExitBlendDuration = 0.32f;
    private bool isDancing = false;
    private float danceEndTime = 0f;
    private Transform danceHips;
    private Transform danceHead;
    private bool[] danceRendererOffscreenStates;
    private AnimatorCullingMode previousDanceCullingMode;
    private bool dancePresentationActive;
    private bool isHeadSpin;
    private float danceVerticalOffset;
    private float danceOffsetVelocity;
    private float danceExitOffset;
    private float danceExitTime;
    private float danceExitDuration;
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
    private struct ContactLimb
    {
        public Transform upper, joint, end, toes;
    }

    private ContactLimb leftLeg, rightLeg, leftArm, rightArm;
    private readonly RaycastHit[] contactHits = new RaycastHit[12];
    private bool downPoseActive;
    private Coroutine standUp;
    private float contactBlend;
    private Vector3 contactHeights;
    private AnimatorCullingMode previousDownCulling;
    private static readonly int KnockdownState = Animator.StringToHash("Knockdown");
    private static readonly int StandUpState = Animator.StringToHash("StandUp");

    private ContactLimb GetLimb(HumanBodyBones upper, HumanBodyBones joint, HumanBodyBones end, HumanBodyBones toes = HumanBodyBones.LastBone)
    {
        return new ContactLimb
        {
            upper = animator.GetBoneTransform(upper),
            joint = animator.GetBoneTransform(joint),
            end = animator.GetBoneTransform(end),
            toes = toes == HumanBodyBones.LastBone ? null : animator.GetBoneTransform(toes)
        };
    }

    private float ContactHeight(Vector3 position, float ground, out Vector3 normal)
    {
        normal = Vector3.up;
        Vector3 start = new Vector3(position.x, ground + 0.9f, position.z);
        int count = Physics.RaycastNonAlloc(start, Vector3.down, contactHits, 1.9f, ~0, QueryTriggerInteraction.Ignore);
        float best = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            var hit = contactHits[i];
            if (hit.distance >= best || hit.normal.y < 0.55f) continue;
            var col = hit.collider;
            if (col.GetComponentInParent<PlayerStats>() || col.GetComponentInParent<Enemy>() ||
                col.GetComponentInParent<Projectile>() || col.GetComponentInParent<GoldPickup>()) continue;
            best = hit.distance;
            normal = hit.normal;
        }
        return float.IsInfinity(best) ? ground : start.y - best;
    }

    // Pelvis, ankle and wrist heights above the support plane, measured on
    // each retargeted mesh in the resting pose. Boots and gloves vary by rig.
    private Vector3 GetContactHeights()
    {
        switch (stats && stats.assignedCharacterData ? stats.assignedCharacterData.name : "")
        {
            case "Char_Alien": return new Vector3(0.27f, 0.31f, 0.14f);
            case "Char_Arcaeolog": return new Vector3(0.30f, 0.24f, 0.16f);
            case "Char_Archer": return new Vector3(0.36f, 0.24f, 0.15f);
            case "Char_Chimpanzee": return new Vector3(0.39f, 0.32f, 0.19f);
            case "Char_Diver": return new Vector3(0.32f, 0.35f, 0.15f);
            case "Char_Knight": return new Vector3(0.34f, 0.29f, 0.22f);
            case "Char_Magician": return new Vector3(0.28f, 0.25f, 0.14f);
            case "Char_MagmaMage": return new Vector3(0.29f, 0.27f, 0.17f);
            case "Char_Soldier": return new Vector3(0.32f, 0.41f, 0.24f);
            default: return new Vector3(0.3f, 0.25f, 0.15f);
        }
    }

    private void SettlePose(bool down)
    {
        if (!danceHips || !danceHead || !leftLeg.upper || !rightLeg.upper) return;
        var state = animator.GetCurrentAnimatorStateInfo(0);
        if (animator.IsInTransition(0)) state = animator.GetNextAnimatorStateInfo(0);
        float target = 0f;
        if (down && state.shortNameHash == KnockdownState)
            target = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.32f, 0.56f, state.normalizedTime));
        else if (!down && state.shortNameHash == StandUpState)
            target = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.4f, state.normalizedTime));

        contactBlend = Mathf.MoveTowards(contactBlend, target, 8f * Time.deltaTime);
        if (contactBlend <= 0f) return;

        float baseY = controller && controller.enabled ? controller.bounds.min.y : transform.position.y;
        float ground = ContactHeight(danceHips.position, baseY, out var normal);
        float lift = ground + contactHeights.x - danceHips.position.y;
        danceHips.position += Vector3.up * (lift * contactBlend);
        Quaternion tilt = Quaternion.FromToRotation(Vector3.up, normal);
        danceHips.rotation = Quaternion.Slerp(Quaternion.identity, tilt, contactBlend) * danceHips.rotation;
        SettleLimb(leftLeg, ground, true);
        SettleLimb(rightLeg, ground, true);
        SettleLimb(leftArm, ground, false);
        SettleLimb(rightArm, ground, false);
    }

    private void SettleLimb(ContactLimb limb, float ground, bool foot)
    {
        if (!limb.upper || !limb.joint || !limb.end) return;
        Vector3 start = limb.upper.position;
        Vector3 bend = limb.joint.position;
        Vector3 end = limb.end.position;
        float first = Vector3.Distance(start, bend);
        float second = Vector3.Distance(bend, end);
        if (first < 0.01f || second < 0.01f) return;

        float floor = ContactHeight(end, ground, out var normal);
        float clearance = foot ? contactHeights.y : contactHeights.z;
        Vector3 target = end;
        target.y = floor + clearance;
        Vector3 direction = target - start;
        float length = Mathf.Clamp(direction.magnitude, Mathf.Abs(first - second) + 0.001f, first + second - 0.001f);
        direction.Normalize();
        Vector3 pole = Vector3.ProjectOnPlane(bend - start, direction).normalized;
        if (pole.sqrMagnitude < 0.01f) return;
        float along = (first * first - second * second + length * length) / (2f * length);
        Vector3 newJoint = start + direction * along + pole * Mathf.Sqrt(Mathf.Max(0f, first * first - along * along));
        Quaternion upper = Quaternion.FromToRotation(bend - start, newJoint - start);
        Quaternion lower = Quaternion.FromToRotation(end - bend, start + direction * length - newJoint);
        Quaternion originalJoint = limb.joint.rotation;
        Quaternion originalEnd = limb.end.rotation;
        limb.upper.rotation = Quaternion.Slerp(Quaternion.identity, upper, contactBlend) * limb.upper.rotation;
        limb.joint.rotation = Quaternion.Slerp(Quaternion.identity, lower, contactBlend) * originalJoint;
        limb.end.rotation = originalEnd;

        if (limb.toes)
        {
            Vector3 toe = limb.toes.position - limb.end.position;
            Vector3 alongGround = Vector3.ProjectOnPlane(toe, normal);
            if (alongGround.sqrMagnitude > 0.001f)
                limb.end.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(toe, alongGround), contactBlend) * originalEnd;
        }
    }



    private CharacterController controller;
    private PlayerStats stats;
    private Vector3 velocity;
    private Vector3 jumpForwardMomentum;
    private bool resyncHorizontal;
    private bool resyncVertical;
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
                danceHead = animator.GetBoneTransform(HumanBodyBones.Head);
                leftLeg = GetLimb(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes);
                rightLeg = GetLimb(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes);
                leftArm = GetLimb(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
                rightArm = GetLimb(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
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
        if (animator == null || downPoseActive) return;
        if (standUp != null)
        {
            StopCoroutine(standUp);
            standUp = null;
        }
        if (stats != null) stats.isStandingUp = false;
        StopDanceEmote(returnToLocomotion: false);
        downPoseActive = true;
        contactHeights = GetContactHeights();
        previousDownCulling = animator.cullingMode;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        jumpForwardMomentum = Vector3.zero;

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
        if (gameObject.activeInHierarchy && standUp == null && downPoseActive)
        {
            downPoseActive = false;
            standUp = StartCoroutine(StandUpRoutine());
        }
    }

    private System.Collections.IEnumerator StandUpRoutine()
    {
        if (stats != null) stats.isStandingUp = true;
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
        if (animator) animator.cullingMode = previousDownCulling;
        contactBlend = 0f;
        standUp = null;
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
        if (UIManager.IsGamePausedOrModalOpen && Time.timeScale == 0f) return;

        if (!controller || !controller.enabled || !controller.gameObject.activeInHierarchy)
        {
            velocity = jumpForwardMomentum = Vector3.zero;
            return;
        }
        bool isGrounded = controller.isGrounded;
        if (stats && stats.isDead && isGrounded) return;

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
        if (UIManager.IsOnlinePauseMenuOpen || UIManager.IsOnlineResumeFrame)
            resyncHorizontal = resyncVertical = true;

        if (!UIManager.IsGamePausedOrModalOpen)
        {
            horizontal = ReadMovementAxis("Horizontal", ref resyncHorizontal);
            vertical = ReadMovementAxis("Vertical", ref resyncVertical);
            jumpPressed = !UIManager.GameplayInputBlocked && Input.GetButtonDown("Jump");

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

        if (faceCameraDirection && cameraTransform != null && !UIManager.GameplayInputBlocked)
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

        Vector3 finalMovement = (moveDir.normalized * (inputDir.magnitude >= 0.1f ? stats.EffectiveMoveSpeed : 0f)) + jumpForwardMomentum + new Vector3(0f, velocity.y, 0f);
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

    private static float ReadMovementAxis(string axis, ref bool resync)
    {
        float value = Input.GetAxis(axis);
        if (!resync) return value;

        // Use live input until the smoothed axis catches up with changes made in the menu.
        float raw = Input.GetAxisRaw(axis);
        resync = !Mathf.Approximately(value, raw);
        return raw;
    }

    private void LateUpdate()
    {
        if (faceCameraDirection && !UIManager.GameplayInputBlocked &&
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
        if (!isDown && downPoseActive && stats && !stats.isStandingUp) PlayStandUpAnimation();

        if (isDown && !downPoseActive) PlayKnockdownAnimation();
        if (isDown || (stats && stats.isStandingUp))
        {
            SettlePose(isDown);
            return;
        }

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

        if (dancePresentationActive)
            UpdateDancePresentation();

        if (isDancing) return;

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

    private void BeginDancePresentation()
    {
        if (dancePresentationActive) return;
        if (dancePoseMesh == null)
        {
            dancePoseMesh = new Mesh();
            danceRenderers = animator.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            danceRendererOffscreenStates = new bool[danceRenderers.Length];
        }

        dancePresentationActive = true;
        previousDanceCullingMode = animator.cullingMode;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        for (int i = 0; i < danceRenderers.Length; i++)
        {
            SkinnedMeshRenderer skin = danceRenderers[i];
            if (skin == null) continue;

            danceRendererOffscreenStates[i] = skin.updateWhenOffscreen;
            skin.updateWhenOffscreen = true;
        }
    }

    private void UpdateDancePresentation()
    {
        if (isDancing)
        {
            float targetOffset = GetDanceContactOffset(out float contactWeight);
            float smoothedOffset = Mathf.SmoothDamp(danceVerticalOffset, targetOffset, ref danceOffsetVelocity, 0.045f);
            danceVerticalOffset = Mathf.Lerp(smoothedOffset, targetOffset, contactWeight);
            danceOffsetVelocity *= 1f - contactWeight;
        }
        else
        {
            float elapsed = Time.time - danceExitTime;
            if (elapsed >= danceExitDuration)
            {
                EndDancePresentation();
                return;
            }

            danceVerticalOffset = Mathf.SmoothStep(danceExitOffset, 0f, elapsed / danceExitDuration);
        }

        // LateUpdate restores the model's starting local position before measuring a pose.
        if (animator.transform != transform)
            animator.transform.position += Vector3.up * danceVerticalOffset;
    }

    private float GetDanceContactOffset(out float contactWeight)
    {
        contactWeight = 0f;
        if (animator.transform == transform) return 0f;

        float lowestY = float.PositiveInfinity;
        foreach (SkinnedMeshRenderer skin in danceRenderers)
        {
            if (skin == null || !skin.enabled || !skin.gameObject.activeInHierarchy || skin.sharedMesh == null) continue;

            skin.BakeMesh(dancePoseMesh, useScale: false);
            dancePoseMesh.GetVertices(dancePoseVertices);
            // The baked vertices already include renderer scale. Applying localToWorldMatrix
            // would scale the Archaeologist's baked body a second time.
            Vector3 localUp = Quaternion.Inverse(skin.transform.rotation) * Vector3.up;
            float originY = skin.transform.position.y;
            foreach (Vector3 vertex in dancePoseVertices)
                lowestY = Mathf.Min(lowestY, Vector3.Dot(vertex, localUp) + originY);
        }

        if (float.IsInfinity(lowestY)) return 0f;

        if (isHeadSpin && danceHips != null && danceHead != null)
        {
            // Fade into full contact while tipping over, then follow the pose without smoothing lag.
            Vector3 torso = (danceHead.position - danceHips.position).normalized;
            contactWeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.10f, -0.75f, torso.y));
        }

        float offset = controller.bounds.min.y - lowestY;
        return offset >= 0f ? offset : offset * contactWeight;
    }

    private void EndDancePresentation()
    {
        if (!dancePresentationActive) return;

        dancePresentationActive = false;
        danceVerticalOffset = 0f;
        danceOffsetVelocity = 0f;
        if (animator != null)
        {
            animator.cullingMode = previousDanceCullingMode;
            if (animator.transform != transform)
                animator.transform.localPosition = initialModelLocalPos;
        }

        for (int i = 0; i < danceRenderers.Length; i++)
        {
            if (danceRenderers[i] != null)
                danceRenderers[i].updateWhenOffscreen = danceRendererOffscreenStates[i];
        }
    }

    private void OnDisable()
    {
        if (standUp != null)
        {
            StopCoroutine(standUp);
            standUp = null;
            if (stats) stats.isStandingUp = false;
        }
        if (downPoseActive && animator)
            animator.cullingMode = previousDownCulling;
        downPoseActive = false;
        contactBlend = 0f;
        StopDanceEmote(returnToLocomotion: false);
    }

    private void OnDestroy()
    {
        if (dancePoseMesh != null)
            Destroy(dancePoseMesh);
    }

    public bool IsDancing => isDancing;

    public bool PlayDanceEmote(string stateName, AnimationClip overrideClip = null, bool loop = true)
    {
        if (animator == null || !animator.isActiveAndEnabled || animator.layerCount == 0 ||
            (stats != null && stats.IsIncapacitated)) return false;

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

            isHeadSpin = stateHash == Animator.StringToHash(baseLayer + ".HeadSpin");
            BeginDancePresentation();
            danceOffsetVelocity = 0f;
            isDancing = true;
            float danceDuration = overrideClip != null ? overrideClip.length : 3.5f;
            // Blend out over the clip's final poses instead of waiting on its last frame.
            if (isHeadSpin && overrideClip != null && !loop)
                danceDuration = Mathf.Max(0f, danceDuration - HeadSpinExitBlendDuration);
            danceEndTime = Time.time + (loop ? 999f : danceDuration);

            for (int i = 1; i < animator.layerCount; i++)
            {
                animator.SetLayerWeight(i, 0f);
            }

            animator.CrossFadeInFixedTime(stateHash, isHeadSpin ? HeadSpinEntryBlendDuration : 0.12f, 0);
            return true;
        }

        return false;
    }

    public void StopDanceEmote(bool returnToLocomotion = true)
    {
        if (!isDancing)
        {
            if (!returnToLocomotion) EndDancePresentation();
            return;
        }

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

            if (!returnToLocomotion)
            {
                EndDancePresentation();
                return;
            }

            string baseLayer = animator.GetLayerName(0);
            int locomotionHash = hasCapturedSoldierBlendTree
                ? soldierGroundedStatePathHash
                : Animator.StringToHash(baseLayer + ".Locomotion");
            if (!animator.HasState(0, locomotionHash))
                locomotionHash = Animator.StringToHash(baseLayer + ".Blend Tree");

            if (animator.HasState(0, locomotionHash))
            {
                danceExitTime = Time.time;
                danceExitOffset = danceVerticalOffset;
                danceExitDuration = isHeadSpin ? HeadSpinExitBlendDuration : 0.16f;
                animator.CrossFadeInFixedTime(locomotionHash, danceExitDuration, 0);
                return;
            }
        }

        EndDancePresentation();
    }
}