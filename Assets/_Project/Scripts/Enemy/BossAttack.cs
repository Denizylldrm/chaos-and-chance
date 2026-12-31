using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

internal sealed class BossAttack : IDisposable
{
    internal enum Kind { None, Slam, Sweep, Energy }
    internal enum Event { Start, Launch, Impact, Hit, Melee }

    private readonly Enemy boss;
    private readonly Kind kind;
    private readonly Animator animator;
    private readonly AnimationClip clip;
    private readonly float contact;
    private readonly GameObject orbPrefab;
    private readonly RaycastHit[] obstacles = new RaycastHit[16];
    private readonly Dictionary<Collider, bool> terrain = new Dictionary<Collider, bool>();
    private readonly LineRenderer outline;
    private readonly Material lineMaterial;
    private readonly Vector3[] points = new Vector3[65];
    private readonly Vector3[] waveStart = new Vector3[64];
    private readonly Vector3[] waveEnd = new Vector3[64];
    private float waveStartRadius, waveEndRadius;
    private const float WaveSampleSpacing = 0.6f;
    private readonly Transform leftHand, rightHand;
    private readonly float radius;
    private readonly float cooldown;
    private readonly float damageScale;
    private readonly float duration;
    private readonly float windup;
    private const float WaveSpeed = 10f;
    private const float OrbSpeed = 13f;
    private const float OrbRadius = 0.65f;
    private const float HalfSweep = 65f;
    private const float Blend = 0.2f;

    private PlayableGraph graph;
    private RuntimeAnimatorController controller;
    private AnimationMixerPlayable mixer;
    private AnimationClipPlayable motion;
    private GameObject orb;
    private TrailRenderer trail;
    private Vector3 target, origin, direction, launch;
    private float start, launchTime, nextCast, previousRadius;
    private int sequence, hitSlots, meleeSequence;
    private bool active, released, finished, hasOutline;
    internal bool IsActive => active;
    private bool rootMotion;
    private readonly AnimatorCullingMode cullingMode;
    private Color tint;

    private static bool Online => NetworkManager.Instance != null && NetworkManager.Instance.isNetworkActive;
    private static bool Authority => !Online || NetworkManager.Instance.isRoomHost;
    private static float Clock => Online ? NetworkManager.Instance.BossClock : Time.time;

    internal static BossAttack Create(Enemy boss, Kind kind, Animator animator, AnimationClip clip,
        int contactFrame, GameObject orbPrefab)
    {
        // No combat or animation override until the retargeted contact frame has been calibrated.
        if (kind == Kind.None || !clip || !clip.humanMotion || clip.isLooping || !animator || !animator.isHuman ||
            !animator.runtimeAnimatorController || contactFrame <= 0 || clip.frameRate <= 0f ||
            contactFrame / clip.frameRate >= clip.length - 0.1f || (kind == Kind.Energy && !orbPrefab))
            return null;

        return new BossAttack(boss, kind, animator, clip, contactFrame / clip.frameRate, orbPrefab);
    }

    private BossAttack(Enemy boss, Kind kind, Animator animator, AnimationClip clip, float contact, GameObject orbPrefab)
    {
        this.boss = boss;
        this.kind = kind;
        this.animator = animator;
        cullingMode = animator.cullingMode;
        this.clip = clip;
        this.contact = contact;
        this.orbPrefab = orbPrefab;
        leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        radius = kind == Kind.Slam ? 9f : kind == Kind.Sweep ? 7f : 22f;
        cooldown = kind == Kind.Slam ? 8f : kind == Kind.Sweep ? 6f : 7f;
        damageScale = kind == Kind.Slam ? 1.55f : kind == Kind.Sweep ? 1.35f : 1.25f;
        windup = Mathf.Max(contact, kind == Kind.Slam ? 1.3f : 1f);
        duration = windup + Mathf.Max(0.65f, clip.length - contact);
        nextCast = Clock + 2f;

        lineMaterial = new Material(Shader.Find("Sprites/Default"));
        outline = new GameObject("Attack outline").AddComponent<LineRenderer>();
        outline.transform.SetParent(boss.transform, false);
        outline.sharedMaterial = lineMaterial;
        outline.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        outline.receiveShadows = false;
        outline.alignment = LineAlignment.TransformZ;
        outline.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        outline.useWorldSpace = true;
        outline.enabled = false;
        tint = kind == Kind.Sweep ? new Color(0.2f, 0.94f, 0.84f) : new Color(1f, 0.34f, 0.12f);
    }

    internal bool Step(PlayerStats player, Rigidbody body)
    {
        float now = Clock;
        bool showBody = boss.BodyInView();
        var mode = !showBody ? AnimatorCullingMode.CullCompletely :
            active ? AnimatorCullingMode.AlwaysAnimate : cullingMode;
        if (animator.cullingMode != mode) animator.cullingMode = mode;
        if (!active && Authority && now >= nextCast && CanTarget(player))
        {
            Vector3 delta = player.transform.position - boss.transform.position;
            float height = Mathf.Abs(delta.y);
            delta.y = 0f;
            float reach = kind == Kind.Energy ? 18f : radius - 1.5f;
            if (delta.sqrMagnitude <= reach * reach && height < 2f && Mathf.Abs(body.linearVelocity.y) < 1f &&
                (!Online || NetworkManager.GetEnemyNetId(boss) > 0) &&
                HasAttackPath(player))
            {
                Begin(sequence + 1, now, player.transform.position + Vector3.up * 1.5f, boss.transform.position);
                Send(Event.Start, target);
            }
        }

        if (!active)
        {
            if (showBody && graph.IsValid()) graph.Evaluate(Time.fixedDeltaTime);
            return false;
        }
        float elapsed = Mathf.Max(0f, now - start);
        bool locked = elapsed < duration;
        if (locked)
        {
            body.linearVelocity = Vector3.up * body.linearVelocity.y;
            boss.transform.rotation = Quaternion.RotateTowards(boss.transform.rotation,
                Quaternion.LookRotation(direction), 360f * Time.fixedDeltaTime);
            // The authoritative launch still needs the exact hand pose, even off camera.
            if (showBody || (!released && kind == Kind.Energy && Authority && elapsed >= windup))
            {
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                Animate(elapsed);
            }
        }
        else if (graph.IsValid())
        {
            mixer.SetInputWeight(0, 1f);
            mixer.SetInputWeight(1, 0f);
            if (showBody) graph.Evaluate(Time.fixedDeltaTime);
        }

        if (!released && elapsed >= windup && (kind != Kind.Energy || Authority))
            Release(now, kind == Kind.Energy ? Hands() : origin);
        if (released && !finished) Advance(now);
        if (!released) Warn(elapsed / windup, showBody);
        if (!locked && finished)
        {
            active = false;
            animator.cullingMode = showBody ? cullingMode : AnimatorCullingMode.CullCompletely;
        }
        return locked;
    }

    internal bool HasAttackPath(PlayerStats player)
    {
        return !Blocked(boss.transform.position + Vector3.up * 2f,
            player.transform.position + Vector3.up * 1.5f, 0f, out _);
    }

    private void Begin(int id, float time, Vector3 aim, Vector3 position)
    {
        sequence = id;
        start = time;
        target = aim;
        origin = position;
        direction = Vector3.ProjectOnPlane(aim - origin, Vector3.up).normalized;
        if (direction.sqrMagnitude < 0.01f) direction = boss.transform.forward;
        if (kind == Kind.Slam)
        {
            origin += direction * 3.2f + Vector3.Cross(Vector3.up, direction) * 0.7f;
            origin = Ground(origin) - Vector3.up * 0.09f;
        }
        nextCast = start + duration + cooldown;
        active = true;
        hasOutline = false;
        released = finished = false;
        previousRadius = 0f;
        hitSlots = 0;
        if (kind == Kind.Energy && boss.BodyInView()) ShowOrb(Hands());
    }

    private void Animate(float elapsed)
    {
        if (!graph.IsValid())
        {
            rootMotion = animator.applyRootMotion;
            animator.applyRootMotion = false;
            // The Animator's own controller would otherwise overwrite the manual graph between physics ticks.
            controller = animator.runtimeAnimatorController;
            animator.runtimeAnimatorController = null;
            graph = PlayableGraph.Create("Boss attack");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(graph, "Boss", animator);
            var locomotion = AnimatorControllerPlayable.Create(graph, controller);
            motion = AnimationClipPlayable.Create(graph, clip);
            motion.SetApplyFootIK(true);
            motion.SetSpeed(0);
            mixer = AnimationMixerPlayable.Create(graph, 2);
            graph.Connect(locomotion, 0, mixer, 0);
            graph.Connect(motion, 0, mixer, 1);
            output.SetSourcePlayable(mixer);
            graph.Play();
        }
        float t = elapsed < windup ? contact * elapsed / windup : contact + elapsed - windup;
        motion.SetTime(Mathf.Min(clip.length, t));
        float weight = Mathf.SmoothStep(0f, 1f, Mathf.Min(elapsed, duration - elapsed) / Blend);
        mixer.SetInputWeight(0, 1f - weight);
        mixer.SetInputWeight(1, weight);
        graph.Evaluate(Time.fixedDeltaTime);
    }

    private Vector3 Hands()
    {
        return leftHand && rightHand ? (leftHand.position + rightHand.position) * 0.5f : boss.ProjectileAimPoint(1f);
    }

    private void Warn(float progress, bool showBody)
    {
        if (kind == Kind.Energy)
        {
            if (!showBody)
            {
                if (orb) orb.SetActive(false);
                return;
            }
            if (!orb || !orb.activeSelf) ShowOrb(Hands());
            Vector3 hands = Hands();
            Vector3 offset = hands - boss.transform.position;
            float depth = Vector3.Dot(offset, direction);
            // Keep the charge visible above the antlers while both hands are drawn back.
            float lift = Mathf.Clamp01((1f - depth) * 0.35f);
            orb.transform.position = hands + Vector3.up * (lift * 2.8f);
            orb.transform.localScale = Vector3.one * Mathf.Lerp(0.18f, 0.94f, progress);
            return;
        }
        outline.enabled = Enemy.InView(origin, radius + 1f);
        if (!outline.enabled) return;
        if (!hasOutline) DrawArea(radius, kind == Kind.Sweep, 0.12f);
        outline.widthMultiplier = Mathf.Lerp(0.09f, 0.24f, progress);
        outline.startColor = outline.endColor = Color.Lerp(tint * 0.65f, tint, progress);
    }

    private void DrawArea(float distance, bool sector, float width)
    {
        hasOutline = true;
        outline.enabled = true;
        outline.loop = true;
        outline.widthMultiplier = width;
        outline.startColor = outline.endColor = tint;
        int count = sector ? 32 : 64;
        float angle = sector ? HalfSweep : 180f;
        for (int i = 0; i < count; i++)
        {
            float a = Mathf.Lerp(-angle, angle, i / (float)(sector ? count - 1 : count));
            points[i] = Ground(origin + Quaternion.AngleAxis(a, Vector3.up) * direction * distance);
        }
        if (sector)
        {
            for (int i = 1; i <= 8; i++) points[count++] = Ground(Vector3.Lerp(points[31], origin, i / 8f));
            for (int i = 1; i < 8; i++) points[count++] = Ground(Vector3.Lerp(origin, points[0], i / 8f));
        }
        outline.positionCount = count;
        for (int i = 0; i < count; i++) outline.SetPosition(i, points[i]);
    }

    private void DrawWave(float distance)
    {
        if (distance > waveEndRadius)
        {
            waveStartRadius = waveEndRadius;
            waveEndRadius = Mathf.Min(radius, distance + WaveSampleSpacing);
            for (int i = 0; i < waveEnd.Length; i++)
            {
                waveStart[i] = waveStartRadius == 0f ? origin + Vector3.up * 0.09f : waveEnd[i];
                Vector3 radial = Quaternion.AngleAxis(i * (360f / waveEnd.Length) - 180f, Vector3.up) * direction;
                waveEnd[i] = Ground(origin + radial * waveEndRadius);
            }
        }
        float fraction = Mathf.InverseLerp(waveStartRadius, waveEndRadius, distance);
        for (int i = 0; i < waveEnd.Length; i++)
            outline.SetPosition(i, Vector3.Lerp(waveStart[i], waveEnd[i], fraction));
    }

    private Vector3 Ground(Vector3 point)
    {
        int count = Physics.RaycastNonAlloc(point + Vector3.up * 13f, Vector3.down, obstacles, 26f,
            ~0, QueryTriggerInteraction.Ignore);
        float nearest = 26f;
        float floor = 26f;
        for (int i = 0; i < count; i++)
        {
            var hit = obstacles[i];
            if (hit.normal.y < 0.78f || hit.distance >= floor) continue;
            if (!terrain.TryGetValue(hit.collider, out bool isTile))
            {
                string name = hit.collider.name;
                isTile = name == "Floor" || name == "SmoothSlope";
                terrain.Add(hit.collider, isTile);
            }
            if (isTile)
            {
                floor = hit.distance;
                point.y = hit.point.y;
            }
            else if (floor == 26f && hit.distance < nearest && !Ignore(hit.collider))
            {
                nearest = hit.distance;
                point.y = hit.point.y;
            }
        }
        return point + Vector3.up * 0.09f;
    }

    private static bool Ignore(Collider c)
    {
        return c.GetComponentInParent<Enemy>() || c.GetComponentInParent<PlayerStats>() ||
            c.GetComponentInParent<Projectile>() || c.GetComponentInParent<GoldPickup>();
    }

    private bool Blocked(Vector3 from, Vector3 to, float thickness, out Vector3 hit)
    {
        Vector3 delta = to - from;
        float distance = delta.magnitude;
        hit = to;
        if (distance < 0.001f) return false;
        int count = thickness > 0f
            ? Physics.SphereCastNonAlloc(from, thickness, delta / distance, obstacles, distance, ~0, QueryTriggerInteraction.Ignore)
            : Physics.RaycastNonAlloc(from, delta / distance, obstacles, distance, ~0, QueryTriggerInteraction.Ignore);
        bool found = false;
        for (int i = 0; i < count; i++)
        {
            if (obstacles[i].distance > distance || Ignore(obstacles[i].collider)) continue;
            distance = obstacles[i].distance;
            hit = from + delta.normalized * distance;
            found = true;
        }
        return found;
    }

    private void ShowOrb(Vector3 position)
    {
        if (!orb)
        {
            orb = new GameObject("MAW energy");
            orb.transform.SetParent(boss.transform, true);
            var visual = UnityEngine.Object.Instantiate(orbPrefab, orb.transform);
            var mesh = visual.GetComponent<MeshFilter>().sharedMesh;
            visual.transform.localPosition = -(visual.transform.localRotation * Vector3.Scale(mesh.bounds.center, visual.transform.localScale));
            trail = orb.AddComponent<TrailRenderer>();
            trail.sharedMaterial = lineMaterial;
            trail.time = 0.22f;
            trail.startWidth = 0.68f;
            trail.endWidth = 0.03f;
            trail.startColor = tint;
            trail.endColor = Color.clear;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        orb.transform.position = position;
        orb.SetActive(true);
        trail.Clear();
        trail.emitting = false;
    }

    private void Release(float now, Vector3 point)
    {
        released = true;
        launchTime = now;
        launch = point;
        if (kind == Kind.Energy)
        {
            ShowOrb(point);
            trail.emitting = true;
            if (Enemy.NearCamera(point)) AudioManager.PlayWeaponAttack(WeaponCharacterPreset.Magma, false);
            Send(Event.Launch, point);
        }
        else if (kind == Kind.Slam)
        {
            waveStartRadius = waveEndRadius = 0f;
            outline.loop = true;
            outline.positionCount = waveEnd.Length;
            outline.widthMultiplier = 0.35f;
            outline.startColor = outline.endColor = tint;
            if (Enemy.NearCamera(origin))
            {
                AudioManager.PlayLand();
                AudioManager.PlayAreaExplosion(true);
            }
            if (Enemy.InView(origin, 3f))
                Projectile.SpawnZeroGCBlueExplosionVFX(origin + Vector3.up * 0.3f, 2f, tint);
        }
        else
        {
            if (Enemy.NearCamera(origin)) AudioManager.PlayWeaponAttack(WeaponCharacterPreset.Knight, true);
            HitArea(radius);
        }
    }

    private void Advance(float now)
    {
        float elapsed = Mathf.Max(0f, now - launchTime);
        if (kind == Kind.Sweep)
        {
            outline.enabled = Enemy.InView(origin, radius + 3f);
            if (outline.enabled && (!hasOutline || outline.loop))
            {
                if (!hasOutline) DrawArea(radius, true, 0.42f);
                outline.loop = false;
                outline.positionCount = 32;
                outline.widthMultiplier = 0.42f;
                for (int i = 0; i < 32; i++)
                    outline.SetPosition(i, points[i] + Vector3.up * 2.8f);
            }
            outline.startColor = outline.endColor = Color.Lerp(tint, Color.clear, elapsed / 0.23f);
            if (elapsed >= 0.23f) Finish();
            return;
        }
        if (kind == Kind.Slam)
        {
            float distance = Mathf.Min(radius, elapsed * WaveSpeed);
            if (distance <= previousRadius) return;
            outline.enabled = Enemy.InView(origin, distance + 1f);
            if (outline.enabled) DrawWave(distance);
            HitArea(distance);
            previousRadius = distance;
            if (distance >= radius) Finish();
            return;
        }

        Vector3 from = orb.transform.position;
        Vector3 to = launch + (target - launch).normalized * Mathf.Min(radius, elapsed * OrbSpeed);
        if (!Authority)
        {
            MoveOrb(to);
            if (elapsed > radius / OrbSpeed + 0.5f) Finish();
            return;
        }
        bool impact = Blocked(from, to, OrbRadius, out Vector3 end);
        Vector3 path = end - from;
        float nearest = float.PositiveInfinity;
        PlayerStats victim = null;
        foreach (var player in PlayerStats.ActivePlayers)
        {
            if (!CanTarget(player)) continue;
            Vector3 center = player.transform.position + Vector3.up * 1.5f;
            float fraction = Mathf.Clamp01(Vector3.Dot(center - from, path) / Mathf.Max(0.0001f, path.sqrMagnitude));
            if (fraction >= nearest || (center - from - path * fraction).sqrMagnitude > 1.45f * 1.45f) continue;
            nearest = fraction;
            victim = player;
        }
        if (victim)
        {
            end = from + path * nearest;
            Hit(victim);
        }
        MoveOrb(end);
        if (victim || impact || elapsed * OrbSpeed >= radius)
        {
            Send(Event.Impact, end);
            Impact(end);
        }
    }

    private void MoveOrb(Vector3 point)
    {
        orb.transform.position = point;
        bool show = Enemy.InView(point, 3f);
        if (orb.activeSelf == show) return;
        orb.SetActive(show);
        trail.Clear();
        trail.emitting = show;
    }

    private void HitArea(float distance)
    {
        if (!Authority) return;
        foreach (var player in PlayerStats.ActivePlayers)
        {
            if (!CanTarget(player)) continue;
            Vector3 delta = player.transform.position - origin;
            if (Mathf.Abs(delta.y) > 2f) continue;
            delta.y = 0f;
            float range = delta.magnitude;
            if (range > distance || range < previousRadius - 0.35f) continue;
            if (kind == Kind.Sweep && Vector3.Angle(direction, delta) > HalfSweep) continue;
            if (Blocked(origin + Vector3.up, player.transform.position + Vector3.up, 0f, out _)) continue;
            Hit(player);
        }
    }

    private static bool CanTarget(PlayerStats p)
    {
        return p && !p.IsIncapacitated && !p.isInSafeZone && !MarketSafeZone.IsPositionInAnySafeZone(p.transform.position);
    }

    private void Hit(PlayerStats player)
    {
        int slot = player.playerSlotIndex;
        if (slot < 0 || slot >= 4 || (hitSlots & (1 << slot)) != 0) return;
        hitSlots |= 1 << slot;
        if (!Online || player.isLocalPlayer)
            player.TakeDamage(boss.attackDamage * damageScale * PlayerStats.GetGlobalEnemyDamageMultiplier());
        else
            Send(Event.Hit, new Vector3(slot, 0f, 0f));
    }

    private void Send(Event phase, Vector3 point)
    {
        if (Online && Authority) NetworkManager.Instance.BroadcastBossAttack(boss, sequence, phase, Clock, point);
    }

    internal void SendMelee(PlayerStats player)
    {
        if (Online && Authority)
            NetworkManager.Instance.BroadcastBossAttack(boss, ++meleeSequence, Event.Melee, Clock,
                new Vector3(player.playerSlotIndex, 0f, 0f));
    }

    internal void Receive(int id, Event phase, float time, Vector3 point, Vector3 position)
    {
        if (Authority) return;
        if (phase == Event.Melee)
        {
            if (id <= meleeSequence) return;
            meleeSequence = id;
            foreach (var player in PlayerStats.ActivePlayers)
                if (CanTarget(player) && player.isLocalPlayer && player.playerSlotIndex == point.x)
                    player.TakeDamage(boss.attackDamage * PlayerStats.GetGlobalEnemyDamageMultiplier());
            return;
        }
        if (id < sequence) return;
        if (phase == Event.Start)
        {
            if (id > sequence) Begin(id, time, point, position);
            return;
        }
        if (id != sequence) return;
        if (phase == Event.Hit)
        {
            foreach (var player in PlayerStats.ActivePlayers)
                if (CanTarget(player) && player.isLocalPlayer && player.playerSlotIndex == point.x) Hit(player);
        }
        else if (kind == Kind.Energy && active)
        {
            if (phase == Event.Launch && !released) Release(time, point);
            if (phase == Event.Impact && released && !finished) Impact(point);
        }
    }

    private void Impact(Vector3 point)
    {
        if (Enemy.InView(point, 3f)) Projectile.SpawnZeroGCBlueExplosionVFX(point, 1.5f, tint);
        if (Enemy.NearCamera(point)) AudioManager.PlayAreaExplosion(true);
        Finish();
    }

    private void Finish()
    {
        finished = true;
        outline.enabled = false;
        if (orb) orb.SetActive(false);
    }

    public void Dispose()
    {
        if (animator) animator.cullingMode = cullingMode;
        if (graph.IsValid())
        {
            graph.Destroy();
            if (animator)
            {
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = rootMotion;
            }
        }
        if (orb) UnityEngine.Object.Destroy(orb);
        if (outline) UnityEngine.Object.Destroy(outline.gameObject);
        UnityEngine.Object.Destroy(lineMaterial);
    }
}
