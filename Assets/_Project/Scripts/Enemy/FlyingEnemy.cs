using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

[RequireComponent(typeof(Enemy), typeof(Rigidbody), typeof(CapsuleCollider))]
public sealed class FlyingEnemy : MonoBehaviour
{
    public enum Species { Bat, Wyvern, Gargoyle, AntlerWraith }
    internal enum Signal { Windup, Cast, Impact, PlayerHit }
    [SerializeField] private Species species;
    [SerializeField] private Animator rig;
    [SerializeField] private AnimationClip flight, attack, death;
    [SerializeField] private Transform body;
    [SerializeField] private Mesh spellMesh;
    [SerializeField] private Material spellMaterial;

    internal Species Type => species;
    internal bool IsDead => dead;
    internal float FloorHeight => ground;
    internal int DamageSequence { get; set; }
    internal int Life { get; private set; }
    internal readonly int[] LastRequests = new int[4];
    private bool Wraith => species == Species.AntlerWraith;
    private bool Bat => species == Species.Bat;
    private bool Wyvern => species == Species.Wyvern;
    private float Windup => Bat ? 0.55f : Wyvern ? 0.85f : Wraith ? 1.15f : 0.95f;
    private float Reach => Bat ? 1.55f : Wyvern ? 4.6f : Wraith ? 13f : 2.4f;
    private float Recovery => Bat ? 0.62f : Wyvern ? 0.9f : 1.1f;
    private float Height => Bat ? 1.42f : Wraith ? 1.5f : 1.4f;
    private static bool Online => NetworkManager.Instance && NetworkManager.Instance.isNetworkActive;
    private static bool Authority => !Online || NetworkManager.Instance.isRoomHost;
    private static float Clock => Online ? NetworkManager.Instance.BossClock : Time.time;

    private readonly RaycastHit[] hits = new RaycastHit[12];
    private Enemy enemy;
    private CapsuleCollider capsule;
    private Renderer[] renderers;
    private Transform head, jaw, chest, hips, leftHand, rightHand, leftWing, rightWing, leftTip, rightTip;
    private Transform leftThigh, rightThigh, leftShin, rightShin, leftArm, rightArm, leftForearm, rightForearm;
    private float gargoyleGlide;
    private PlayableGraph graph;
    private AnimationMixerPlayable mixer;
    private AnimationClipPlayable idleMotion, actionMotion, deathMotion;
    private GameObject orb;
    private TrailRenderer trail;
    private TrailRenderer clawTrail;
    private MaterialPropertyBlock flash;
    private Vector3 origin, aim, forward, shotStart, lastShot, velocity, remotePosition, remoteDirection;
    private float ground, start, nextAttack, lastHit, releasedAt, deathStart, phase;
    private Collider lastFloor;
    private float turn, avoidanceUntil, avoidanceSide, nextGroundCheck, deathHeight;
    private bool active, released, dead, fired, remoteReady;
    private bool visible = true;
    private LineRenderer warning;
    private Material warningMaterial;
    private static readonly int Emission = Shader.PropertyToID("emissiveFactor");
    private static readonly int BaseColor = Shader.PropertyToID("baseColorFactor");
    private int sequence, hitSlots;
    private float baseHp, baseDamage, baseArmor, baseSpeed;

    private void Awake()
    {
        enemy = GetComponent<Enemy>();
        capsule = GetComponent<CapsuleCollider>();
        renderers = rig.GetComponentsInChildren<Renderer>(true);
        flash = new MaterialPropertyBlock();
        if (Bat)
        {
            flash.SetColor(BaseColor, new Color(1.18f, 1.14f, 1.10f));
            foreach (var part in renderers) part.SetPropertyBlock(flash);
        }
        baseHp = enemy.maxHealth;
        baseDamage = enemy.attackDamage;
        baseArmor = enemy.armor;
        baseSpeed = enemy.MoveSpeed;
        var bones = rig.GetComponentInChildren<SkinnedMeshRenderer>().bones;
        foreach (var bone in bones)
        {
            switch (bone.name)
            {
                case "head": case "Head": head = bone; break;
                case "Jaw": jaw = bone; break;
                case "Chest": chest = bone; break;
                case "Hips": hips = bone; break;
                case "Hand_L": leftHand = bone; break;
                case "Hand_R": rightHand = bone; break;
                case "Wing_Arm_L": leftWing = bone; break;
                case "Wing_Arm_R": rightWing = bone; break;
                case "Wing_Fore_L": leftTip = bone; break;
                case "Wing_Fore_R": rightTip = bone; break;
                case "Thigh_L": case "Hind_Thigh_L": leftThigh = bone; break;
                case "Thigh_R": case "Hind_Thigh_R": rightThigh = bone; break;
                case "Shin_L": case "Hind_Shin_L": leftShin = bone; break;
                case "Shin_R": case "Hind_Shin_R": rightShin = bone; break;
                case "Arm_L": leftArm = bone; break;
                case "Arm_R": rightArm = bone; break;
                case "Forearm_L": leftForearm = bone; break;
                case "Forearm_R": rightForearm = bone; break;
            }
        }
        rig.runtimeAnimatorController = null;
        rig.applyRootMotion = false;
        graph = PlayableGraph.Create("Flying enemy");
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        var output = AnimationPlayableOutput.Create(graph, "Flight", rig);
        mixer = AnimationMixerPlayable.Create(graph, 3);
        idleMotion = Connect(flight, 0);
        if (attack) actionMotion = Connect(attack, 1);
        if (death) deathMotion = Connect(death, 2);
        output.SetSourcePlayable(mixer);
        graph.Play();
        if (Wraith) CreateSpell();
        else
        {
            if (species == Species.Gargoyle)
            {
                clawTrail = rightHand.gameObject.AddComponent<TrailRenderer>();
                clawTrail.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
                clawTrail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                clawTrail.time = 0.13f;
                clawTrail.startWidth = 0.12f;
                clawTrail.endWidth = 0f;
                clawTrail.startColor = new Color(0.85f, 0.78f, 0.64f, 0.48f);
                clawTrail.endColor = Color.clear;
                clawTrail.emitting = false;
            }
            warning = new GameObject("Attack direction").AddComponent<LineRenderer>();
            warning.transform.SetParent(transform, false);
            warningMaterial = new Material(Shader.Find("Sprites/Default"));
            warning.sharedMaterial = warningMaterial;
            warning.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            warning.positionCount = 3;
            warning.alignment = LineAlignment.TransformZ;
            warning.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            warning.enabled = false;
        }
    }

    private AnimationClipPlayable Connect(AnimationClip clip, int index)
    {
        var node = AnimationClipPlayable.Create(graph, clip);
        node.SetSpeed(0);
        graph.Connect(node, 0, mixer, index);
        return node;
    }

    private void OnEnable()
    {
        Life++;
        enemy.maxHealth = enemy.currentHealth = baseHp;
        enemy.attackDamage = baseDamage;
        enemy.armor = baseArmor;
        enemy.MoveSpeed = baseSpeed;
        capsule.enabled = true;
        dead = active = fired = remoteReady = released = false;
        sequence = hitSlots = 0;
        DamageSequence = 0;
        System.Array.Clear(LastRequests, 0, LastRequests.Length);
        velocity = origin = aim = forward = shotStart = lastShot = Vector3.zero;
        remotePosition = remoteDirection = Vector3.zero;
        start = releasedAt = deathStart = avoidanceSide = 0f;
        lastHit = -10f;
        nextAttack = Clock + Windup;
        avoidanceUntil = nextGroundCheck = 0f;
        lastFloor = null;
        phase = Random.value * flight.length;
        turn = 0f;
        gargoyleGlide = 0f;
        if (trail)
        {
            trail.emitting = false;
            trail.Clear();
            orb.SetActive(false);
        }
        if (warning) warning.enabled = false;
        if (clawTrail)
        {
            clawTrail.emitting = false;
            clawTrail.Clear();
        }
        ground = Ground(transform.position, transform.position.y);
        transform.position = new Vector3(transform.position.x, ground + Height, transform.position.z);
        SetVisible(enemy.BodyInView());
        if (visible) Pose(Clock);
        else if (lastIntensity > 0f)
        {
            lastIntensity = 0f;
            if (Bat) flash.SetColor(Emission, new Color(0.8f, 0.55f, 0.3f));
            foreach (var part in renderers) part.SetPropertyBlock(Bat ? flash : null);
        }
    }

    internal void Reposition(Vector3 position)
    {
        active = false;
        if (warning) warning.enabled = false;
        StopShot();
        velocity = Vector3.zero;
        ground = Ground(position, position.y);
        transform.position = new Vector3(position.x, ground + Height, position.z);
        nextAttack = Clock + Windup;
    }

    private void OnDestroy()
    {
        if (graph.IsValid()) graph.Destroy();
        if (trail) Destroy(trail.sharedMaterial);
        if (clawTrail) Destroy(clawTrail.sharedMaterial);
        if (warningMaterial) Destroy(warningMaterial);
    }

    private void SetVisible(bool value)
    {
        if (visible == value) return;
        visible = value;
        foreach (var part in renderers) part.enabled = value;
        if (clawTrail)
        {
            clawTrail.enabled = value;
            clawTrail.emitting = false;
            clawTrail.Clear();
        }
        if (orb && !fired) orb.SetActive(value && !dead && active && !released);
    }

    private void LateUpdate()
    {
        SetVisible(enemy.BodyInView());
        if (warning && active && !dead && !released)
        {
            bool show = Enemy.InView(aim, 2f);
            if (show && !warning.enabled) DrawWarning();
            warning.enabled = show;
        }
        if (!visible) return;
        Pose(Clock);
        if (Wraith && !dead && active && !released)
        {
            orb.transform.position = HandCenter();
            orb.transform.localScale = Vector3.one * Mathf.Lerp(0.11f, 0.34f, (Clock - start) / Windup);
        }
    }

    private void Pose(float now)
    {
        float elapsed = Mathf.Max(0f, (dead ? deathStart : now) - start);
        float wind = Mathf.Clamp01(elapsed / Windup);
        float recover = Mathf.Clamp01((elapsed - Windup) / Recovery);
        float dying = dead ? Mathf.Clamp01((now - deathStart) / 0.85f) : 0f;
        float blend = 1f - Mathf.SmoothStep(0f, 1f, dying);
        float power = active ? Mathf.SmoothStep(0f, 1f, wind) * (1f - Mathf.SmoothStep(0f, 1f, recover)) * blend : 0f;
        float hit = Mathf.Sin(Mathf.Clamp01((now - lastHit) / 0.28f) * Mathf.PI) * blend;
        float wingRate = Bat ? 0.86f : 1f;
        float motion = Mathf.Repeat(now * wingRate + phase, flight.length);
        if (dead && !death)
        {
            float fold = Mathf.SmoothStep(0f, 1f, dying);
            float rest = flight.length * 0.5f;
            float from = Mathf.Repeat(deathStart * wingRate + phase, flight.length);
            motion = Mathf.Lerp(from + (now - deathStart) * wingRate, rest, fold);
        }
        idleMotion.SetTime(motion);
        float attackWeight = attack && !Wyvern ? power : 0f;
        float deathWeight = death ? Mathf.SmoothStep(0f, 1f, dying) : 0f;
        // The gargoyle's right claw reaches full extension at 52% of Attack.
        float contact = species == Species.Gargoyle ? 0.52f : 0.42f;
        if (attack) actionMotion.SetTime(attack.length * Mathf.Lerp(contact * wind, 1f, recover));
        // Imported clips wrap at their exact duration.
        if (death) deathMotion.SetTime(death.length * Mathf.Min(dying, 0.985f));
        mixer.SetInputWeight(0, 1f - attackWeight - deathWeight);
        mixer.SetInputWeight(1, attackWeight);
        mixer.SetInputWeight(2, deathWeight);
        graph.Evaluate(0f);

        float strike = active ? Mathf.Sin(Mathf.Clamp01((elapsed - Windup + 0.19f) / 0.38f) * Mathf.PI) * blend : 0f;
        if (clawTrail) clawTrail.emitting = !dead && active && elapsed >= Windup - 0.15f && elapsed < Windup + 0.08f;
        float tilt = turn * (Bat ? 23f : 13f) + hit * 12f;
        if (Bat)
        {
            head.localRotation *= Quaternion.Euler(-18f * power + 36f * strike + 18f * hit, 0f, 0f);
            body.localRotation *= Quaternion.Euler(-13f * power + 22f * strike, 0f, tilt * blend);
        }
        else if (species == Species.Gargoyle)
        {
            PoseGargoyle(now, power, strike, tilt, deathWeight);
        }
        else
        {
            chest.localRotation *= Quaternion.Euler(7f * power - 13f * strike + 14f * hit, 0f, tilt);
            head.localRotation *= Quaternion.Euler(-9f * power + 14f * strike, 0f, -tilt * 0.55f);
            if (jaw) jaw.localRotation *= Quaternion.Euler(25f * strike, 0f, 0f);
            if (Wyvern)
            {
                leftWing.localRotation *= Quaternion.Euler(0f, -18f * power, 30f * dying);
                rightWing.localRotation *= Quaternion.Euler(0f, 18f * power, -30f * dying);
                float glide = Mathf.Clamp01(velocity.magnitude / baseSpeed);
                hips.localRotation *= Quaternion.Euler(6f * glide - 12f * power + 20f * strike, 0f, tilt * 0.45f * blend);
            }
            else
            {
                float hover = 1f - deathWeight;
                float fold = hover * 0.65f;
                leftThigh.localRotation *= Quaternion.Euler(-23f * fold, 0f, -6f * fold);
                rightThigh.localRotation *= Quaternion.Euler(-29f * fold, 0f, 6f * fold);
                leftShin.localRotation *= Quaternion.Euler(43f * fold, 0f, 0f);
                rightShin.localRotation *= Quaternion.Euler(48f * fold, 0f, 0f);
                float cast = power * 0.6f;
                float drift = Mathf.Sin((now + phase) * 1.8f) * hover;
                chest.localRotation *= Quaternion.Euler(3f * drift, 0f, 2f * drift);
                leftArm.localRotation *= Quaternion.Euler(4f * drift, 0f, 0f);
                rightArm.localRotation *= Quaternion.Euler(4f * drift, 0f, 0f);
                leftArm.localRotation *= Quaternion.Euler(-36f * cast, 0f, -12f * hover);
                rightArm.localRotation *= Quaternion.Euler(-36f * cast, 0f, 12f * hover);
                leftForearm.localRotation *= Quaternion.Euler(-35f * cast, 0f, 0f);
                rightForearm.localRotation *= Quaternion.Euler(-35f * cast, 0f, 0f);
            }
        }
        if (dead && !death)
            rig.transform.localRotation = Quaternion.Euler(18f * dying, 0f, 0f);
        else if (species != Species.Gargoyle)
            rig.transform.localRotation = Quaternion.identity;
        var offset = body.position - transform.position;
        rig.transform.position -= offset;
        if (dead && death) rig.transform.position += Vector3.down * (dying * (Wraith ? 0.42f : 0.28f));
        float intensity = Mathf.Max(hit, power * 0.72f);
        if (intensity > 0f || lastIntensity > 0f)
        {
            flash.SetColor(Emission, Bat ? new Color(0.8f, 0.55f, 0.3f) * (1f + intensity * 0.4f) :
                Wraith ? new Color(0.1f, 0.7f, 1f) * intensity : new Color(1f, 0.32f, 0.09f) * intensity);
            foreach (var part in renderers) part.SetPropertyBlock(Bat || intensity > 0f ? flash : null);
        }
        lastIntensity = intensity;
    }
    private float lastIntensity;

    private void PoseGargoyle(float now, float power, float strike, float tilt, float deathWeight)
    {
        float airborne = 1f - deathWeight;
        float travelSpeed = velocity.magnitude;
        if (remoteReady)
            travelSpeed = Vector3.ProjectOnPlane(remotePosition - transform.position, Vector3.up).magnitude * 12f;
        float speed = active ? 0f : Mathf.Clamp01(travelSpeed / Mathf.Max(0.01f, baseSpeed));
        gargoyleGlide = Mathf.MoveTowards(gargoyleGlide, speed, Time.deltaTime * 3f);
        float cycle = (now + phase) * 5.2f;
        float flap = Mathf.Sin(cycle);
        float pitch = (12f + 22f * gargoyleGlide - 10f * power + 9f * strike) * airborne;
        rig.transform.localRotation = Quaternion.Euler(pitch, 0f, tilt * airborne);
        head.localRotation *= Quaternion.Euler(-pitch * 0.8f, 0f, -tilt * 0.6f * airborne);
        if (jaw) jaw.localRotation *= Quaternion.Euler(25f * strike, 0f, 0f);

        // The bind pose already raises the wings. Drive the stroke from that pose
        // so the grounded attack clip cannot fold them across the body.
        float stroke = 24f - (23f - 6f * power) * flap;
        float tip = 12f - 12f * Mathf.Sin(cycle - 0.65f);
        leftWing.localRotation = Quaternion.Slerp(Quaternion.Euler(0f, -8f, stroke), leftWing.localRotation, deathWeight);
        rightWing.localRotation = Quaternion.Slerp(Quaternion.Euler(0f, 8f, -stroke), rightWing.localRotation, deathWeight);
        leftTip.localRotation = Quaternion.Slerp(Quaternion.Euler(0f, 0f, tip), leftTip.localRotation, deathWeight);
        rightTip.localRotation = Quaternion.Slerp(Quaternion.Euler(0f, 0f, -tip), rightTip.localRotation, deathWeight);

        float tuck = airborne * (1f - power);
        leftArm.localRotation *= Quaternion.Euler(12f * tuck, 0f, 8f * tuck);
        rightArm.localRotation *= Quaternion.Euler(12f * tuck, 0f, -8f * tuck);
        leftForearm.localRotation *= Quaternion.Euler(-32f * tuck, 0f, 0f);
        rightForearm.localRotation *= Quaternion.Euler(-32f * tuck, 0f, 0f);

        float thigh = -14f + 9f * gargoyleGlide + 3f * flap;
        float shin = 35f + 6f * gargoyleGlide - 4f * flap;
        leftThigh.localRotation = Quaternion.Slerp(Quaternion.Euler(thigh, 0f, -5f), leftThigh.localRotation, deathWeight);
        rightThigh.localRotation = Quaternion.Slerp(Quaternion.Euler(thigh - 5f, 0f, 5f), rightThigh.localRotation, deathWeight);
        leftShin.localRotation = Quaternion.Slerp(Quaternion.Euler(shin, 0f, 0f), leftShin.localRotation, deathWeight);
        rightShin.localRotation = Quaternion.Slerp(Quaternion.Euler(shin + 5f, 0f, 0f), rightShin.localRotation, deathWeight);
    }

    internal void Step(PlayerStats target)
    {
        if (dead) return;
        float now = Clock;
        if (!Authority)
        {
            if (remoteReady)
            {
                transform.position = Vector3.Lerp(transform.position, remotePosition, Time.fixedDeltaTime * 12f);
                ground = transform.position.y - Height;
                if (!active && remoteDirection.sqrMagnitude > 0.1f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(remoteDirection), 360f * Time.fixedDeltaTime);
            }
            if (active && !released && !Wraith && now >= start + Windup)
            {
                released = true;
                if (warning) warning.enabled = false;
                if (Enemy.NearCamera(transform.position)) AudioManager.PlayWeaponAttack(WeaponCharacterPreset.Knight, true);
            }
            if (active && now > start + Windup + Recovery) active = false;
            if (fired) AdvanceShot(now);
            return;
        }

        if (fired) AdvanceShot(now);
        if (active)
        {
            float elapsed = now - start;
            if ((Wyvern || Bat) && !released && elapsed >= Windup - (Wyvern ? 0.32f : 0.12f))
            {
                float duration = Wyvern ? 0.32f : 0.12f;
                float t = Mathf.SmoothStep(0f, 1f, (elapsed - Windup + duration) / duration);
                float travel = Mathf.Clamp(Vector3.Distance(origin, aim) - 0.65f, 0f, Wyvern ? 3.3f : 0.42f);
                Vector3 step = origin + forward * travel * t;
                Move(step - transform.position);
            }
            if (!released && elapsed >= Windup) Release(now);
            if (elapsed >= Windup + Recovery) active = false;
            return;
        }

        if (!CanTarget(target)) return;
        Vector3 delta = target.transform.position - transform.position;
        float dy = Mathf.Abs(delta.y);
        delta.y = 0f;
        float distance = delta.magnitude;
        Vector3 dir = distance > 0.01f ? delta / distance : transform.forward;
        float angle = Vector3.SignedAngle(transform.forward, dir, Vector3.up);
        turn = Mathf.Lerp(turn, Mathf.Clamp(-angle / 65f, -1f, 1f), 0.17f);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir),
            (Bat ? 320f : Wyvern ? 225f : 150f) * Time.fixedDeltaTime);
        Vector3 targetBody = target.transform.position + Vector3.up * 1.25f;
        bool inReach = distance < Reach && dy < 2.6f && !Blocked(transform.position, targetBody, 0.1f, out _);
        if (inReach && Mathf.Abs(angle) <= 20f && now >= nextAttack && !fired)
        {
            Begin(++sequence, now, targetBody);
            Send(Signal.Windup, aim);
            return;
        }
        Vector3 desired = inReach ? Vector3.zero : dir * (enemy.MoveSpeed * enemy.JackpotSpeed);
        if (now < avoidanceUntil) desired = Vector3.Cross(Vector3.up, desired) * avoidanceSide;
        velocity = Vector3.MoveTowards(velocity, desired, Time.fixedDeltaTime * (Bat ? 22f : 12f));
        Move(velocity * Time.fixedDeltaTime);
    }

    private static bool CanTarget(PlayerStats player)
    {
        return player && !player.IsIncapacitated && !player.isInSafeZone &&
            !MarketSafeZone.IsPositionInAnySafeZone(player.transform.position);
    }

    private void Move(Vector3 step)
    {
        step.y = 0f;
        Vector3 point = transform.position;
        if (step.sqrMagnitude > 0.00001f && Blocked(point, point + step + step.normalized * 0.18f, capsule.radius, out _))
        {
            if (Clock >= avoidanceUntil)
            {
                avoidanceSide = Blocked(point, point + transform.right * 1.5f, capsule.radius, out _) ? -1f : 1f;
                avoidanceUntil = Clock + 0.65f;
            }
            velocity = Vector3.zero;
            step = Vector3.zero;
        }
        point += step;
        if (MarketSafeZone.IsPositionInAnySafeZone(point)) return;
        if (step.sqrMagnitude < 0.0001f && Clock < nextGroundCheck) return;
        nextGroundCheck = Clock + 0.12f;
        float nextGround = Ground(point, ground);
        if (Mathf.Abs(nextGround - ground) > 1.35f)
        {
            avoidanceUntil = Clock + 0.7f;
            avoidanceSide = 1f;
            return;
        }
        ground = nextGround;
        float bob = Mathf.Sin((Clock + phase) * (Bat ? 6f : Wraith ? 1.8f : 3f)) * (Wraith ? 0.11f : 0.07f);
        point.y = Mathf.MoveTowards(transform.position.y, ground + Height + bob, 4f * Time.fixedDeltaTime);
        if (Wyvern) point.y = Mathf.Max(point.y, ground + 1.14f);
        transform.position = point;
    }

    private float Ground(Vector3 position, float previous)
    {
        int count = Physics.RaycastNonAlloc(position + Vector3.up * 5f, Vector3.down, hits, 12f, ~0, QueryTriggerInteraction.Ignore);
        float best = float.NegativeInfinity;
        for (int i = 0; i < count; i++)
        {
            var hit = hits[i];
            if (hit.normal.y < 0.78f || hit.point.y <= best) continue;
            var floor = hit.collider;
            if (floor != lastFloor && Ignore(floor)) continue;
            lastFloor = floor;
            best = hit.point.y;
        }
        return float.IsNegativeInfinity(best) ? previous : best;
    }

    private static bool Ignore(Collider c)
    {
        return c.GetComponentInParent<Enemy>() || c.GetComponentInParent<PlayerStats>() ||
            c.GetComponentInParent<Projectile>() || c.GetComponentInParent<GoldPickup>();
    }

    private bool Blocked(Vector3 from, Vector3 to, float radius, out Vector3 end)
    {
        end = to;
        Vector3 delta = to - from;
        float dist = delta.magnitude;
        if (dist < 0.001f) return false;
        int count = Physics.SphereCastNonAlloc(from, radius, delta / dist, hits, dist, ~0, QueryTriggerInteraction.Ignore);
        bool blocked = false;
        for (int i = 0; i < count; i++)
        {
            if (hits[i].distance > dist || Ignore(hits[i].collider)) continue;
            dist = hits[i].distance;
            end = from + delta.normalized * dist;
            blocked = true;
        }
        return blocked;
    }

    private void Begin(int id, float time, Vector3 point)
    {
        sequence = id;
        start = time;
        aim = point;
        origin = transform.position;
        forward = Vector3.ProjectOnPlane(aim - origin, Vector3.up).normalized;
        if (forward.sqrMagnitude < 0.1f) forward = transform.forward;
        transform.rotation = Quaternion.LookRotation(forward);
        active = true;
        released = false;
        hitSlots = 0;
        velocity = Vector3.zero;
        nextAttack = start + Windup + Recovery + (Bat ? 0.75f : Wraith ? 1.8f : 1.4f);
        if (warning) warning.enabled = false;
        if (Wraith)
        {
            orb.SetActive(visible);
            trail.emitting = false;
            trail.Clear();
        }
    }

    private void DrawWarning()
    {
        warning.startColor = warning.endColor = new Color(1f, 0.36f, 0.12f, 0.8f);
        warning.widthMultiplier = Bat ? 0.055f : 0.095f;
        var side = Vector3.Cross(Vector3.up, forward) * (Bat ? 0.45f : 0.9f);
        var end = origin + forward * Mathf.Min(Reach, Vector3.Distance(aim, origin));
        for (int i = 0; i < 3; i++)
        {
            var p = i == 1 ? end : end - forward * 0.65f + (i == 0 ? side : -side);
            p.y = Ground(p, ground) + 0.1f;
            warning.SetPosition(i, p);
        }
    }

    private Vector3 HandCenter()
    {
        Vector3 center = (leftHand.position + rightHand.position) * 0.5f;
        float clearance = Vector3.Dot(center - head.position, forward);
        return center + forward * Mathf.Max(0f, 0.48f - clearance);
    }

    private void CreateSpell()
    {
        orb = new GameObject("Wraith energy");
        orb.transform.SetParent(transform, false);
        var visual = new GameObject("Energy core");
        visual.transform.SetParent(orb.transform, false);
        visual.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        var surface = visual.AddComponent<MeshRenderer>();
        surface.sharedMaterial = spellMaterial;
        surface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var color = new MaterialPropertyBlock();
        color.SetTexture("_BaseMap", Texture2D.whiteTexture);
        color.SetColor("_BaseColor", new Color(0.19f, 0.55f, 0.66f));
        color.SetFloat("_Smoothness", 0.32f);
        surface.SetPropertyBlock(color);
        orb.transform.localScale = Vector3.one * 0.44f;
        trail = orb.AddComponent<TrailRenderer>();
        trail.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        trail.time = 0.22f;
        trail.startWidth = 0.22f;
        trail.endWidth = 0.02f;
        trail.startColor = new Color(0.37f, 0.76f, 0.82f, 0.74f);
        trail.endColor = Color.clear;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        orb.SetActive(false);
    }

    private void Release(float now)
    {
        released = true;
        if (warning) warning.enabled = false;
        if (Wraith)
        {
            Pose(now);
            Vector3 point = HandCenter();
            Launch(now, point);
            Send(Signal.Cast, point);
            return;
        }
        if (Enemy.NearCamera(transform.position)) AudioManager.PlayWeaponAttack(WeaponCharacterPreset.Knight, true);
        foreach (var player in PlayerStats.ActivePlayers)
        {
            if (!CanTarget(player)) continue;
            Vector3 delta = player.transform.position + Vector3.up * 1.25f - transform.position;
            if (Mathf.Abs(delta.y) > 1.25f) continue;
            float range = Wyvern ? 1.8f : Reach;
            if (delta.sqrMagnitude > range * range || Vector3.Angle(forward, delta) > (Bat ? 50f : 65f)) continue;
            if (!Blocked(transform.position, player.transform.position + Vector3.up, 0.1f, out _)) Hit(player);
        }
    }

    private void Launch(float time, Vector3 point)
    {
        released = fired = true;
        shotStart = lastShot = point;
        releasedAt = time;
        trail.Clear();
        ShowShot(point);
        if (Enemy.NearCamera(point)) AudioManager.PlayWeaponAttack(WeaponCharacterPreset.Alien, false);
    }

    private void ShowShot(Vector3 point)
    {
        orb.transform.position = point;
        bool show = Enemy.InView(point, 2.5f);
        if (orb.activeSelf != show)
        {
            orb.SetActive(show);
            trail.Clear();
        }
        trail.emitting = show;
    }

    private void AdvanceShot(float now)
    {
        float distance = Mathf.Min(18f, (now - releasedAt) * 9f);
        Vector3 to = shotStart + (aim - shotStart).normalized * distance;
        if (!Authority)
        {
            ShowShot(to);
            if (distance >= 18f) StopShot();
            return;
        }
        bool blocked = Blocked(lastShot, to, 0.3f, out Vector3 end);
        Vector3 path = end - lastShot;
        PlayerStats closest = null;
        float nearest = 2f;
        foreach (var player in PlayerStats.ActivePlayers)
        {
            if (!CanTarget(player)) continue;
            Vector3 delta = player.transform.position + Vector3.up * 1.25f - lastShot;
            float t = Mathf.Clamp01(Vector3.Dot(delta, path) / Mathf.Max(0.00001f, path.sqrMagnitude));
            if (t >= nearest || (delta - path * t).sqrMagnitude > 0.85f * 0.85f) continue;
            nearest = t;
            closest = player;
        }
        if (closest)
        {
            end = lastShot + path * nearest;
            Hit(closest);
        }
        lastShot = end;
        ShowShot(end);
        if (closest || blocked || distance >= 18f)
        {
            Send(Signal.Impact, end);
            Impact(end);
        }
    }

    private void StopShot()
    {
        fired = false;
        if (orb) orb.SetActive(false);
    }

    private void Impact(Vector3 point)
    {
        StopShot();
        if (Enemy.InView(point, 2f)) Projectile.SpawnZeroGCBlueExplosionVFX(point, 1f);
        if (Enemy.NearCamera(point)) AudioManager.PlayAreaExplosion(false);
    }

    private void Hit(PlayerStats player)
    {
        int slot = player.playerSlotIndex;
        if (slot < 0 || slot >= 4 || (hitSlots & (1 << slot)) != 0) return;
        hitSlots |= 1 << slot;
        if (!Online || player.isLocalPlayer)
            player.TakeDamage(enemy.attackDamage * PlayerStats.GetGlobalEnemyDamageMultiplier());
        else
            Send(Signal.PlayerHit, new Vector3(slot, 0f, 0f));
    }

    private void Send(Signal signal, Vector3 point)
    {
        if (Online && Authority) NetworkManager.Instance.BroadcastFlight(enemy, sequence, signal, Clock, point);
    }

    internal void Receive(int id, Signal signal, float time, Vector3 point)
    {
        if (Authority || dead || id < sequence) return;
        if (signal == Signal.Windup && id > sequence) Begin(id, time, point);
        else if (id == sequence)
        {
            if (signal == Signal.Cast && Wraith && !released) Launch(time, point);
            if (signal == Signal.Impact && fired) Impact(point);
            if (signal == Signal.PlayerHit)
            {
                foreach (var player in PlayerStats.ActivePlayers)
                    if (CanTarget(player) && player.isLocalPlayer && player.playerSlotIndex == point.x) Hit(player);
            }
        }
    }

    internal void Sync(Vector3 position, float yaw)
    {
        remotePosition = position;
        remoteDirection = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        remoteReady = true;
    }

    internal void React()
    {
        lastHit = Clock;
    }

    internal void Die()
    {
        if (dead) return;
        dead = true;
        if (clawTrail) clawTrail.emitting = false;
        capsule.enabled = false;
        if (warning) warning.enabled = false;
        StopShot();
        deathStart = Clock;
        deathHeight = transform.position.y;
        ground = Ground(transform.position, ground);
    }

    private void Update()
    {
        if (!dead) return;
        float elapsed = Clock - deathStart;
        var point = transform.position;
        float landing = Bat ? 0.12f : Wyvern ? 0.30f : Wraith ? 0.66f : 0.46f;
        float fall = Mathf.Clamp01(elapsed / 0.85f);
        point.y = Mathf.Lerp(deathHeight, ground + landing, fall * fall);
        transform.position = point;
        if (elapsed < 1f) return;
        if (visible) enemy.SpawnDeathExplosionVFX();
        if (ObjectPoolManager.Instance) ObjectPoolManager.Instance.Despawn(gameObject);
        else Destroy(gameObject);
    }
}
