using System.Collections;
using UnityEngine;

public class EdibleMushroom : MonoBehaviour
{
    private enum MushroomOutcome
    {
        Poison,
        DamageReduction,
        JumpBoost
    }

    [Header("Etkileþim ve Bulut Alaný")]
    public float interactRange = 2.6f;
    [Tooltip("Patlayan bulutun etki yarýçapý (içinde kalan tüm oyuncular etkilenir)")]
    public float cloudRadius = 3.5f;
    public KeyCode interactKey = KeyCode.E;

    [Header("Olasýlýk ve Etki Deðerleri")]
    [Range(0f, 1f)] public float goodEffectChance = 0.20f; // %20 Zýplama, %80 Kötü (%40 Zehir / %40 Hasar Azaltma)

    public float poisonTotalMaxHealthPercent = 0.40f; // Full candan %60'a indirir
    public float poisonDuration = 10f;

    public float damageReductionRatio = 0.25f;
    public float damageReductionDuration = 30f;

    public float permanentJumpBoost = 0.45f;
    public float maxTotalJumpBoost = 2.5f;

    [Header("Bulut Renkleri")]
    public Color poisonCloudColor = new Color(0.22f, 0.82f, 0.18f, 0.85f);         // Yeþil
    public Color damageDebuffCloudColor = new Color(0.80f, 0.30f, 0.05f, 0.85f);   // Koyu Turuncu
    public Color jumpBoostCloudColor = new Color(0.18f, 0.65f, 1.0f, 0.85f);       // Mavi

    private bool isConsumed = false;

    private static EdibleMushroom activePromptMushroom;
    private static float activePromptDistSqr = float.MaxValue;
    private static int lastFrameUpdated = -1;

    private static Material sharedCloudMaterial;

    private void Update()
    {
        if (isConsumed) return;

        if (Time.frameCount != lastFrameUpdated)
        {
            lastFrameUpdated = Time.frameCount;
            activePromptMushroom = null;
            activePromptDistSqr = float.MaxValue;
        }

        PlayerStats localPlayer = GetLocalLivingPlayer();
        if (localPlayer == null) return;

        float distSqr = (localPlayer.transform.position - transform.position).sqrMagnitude;
        float rangeSqr = interactRange * interactRange;

        if (distSqr <= rangeSqr && distSqr < activePromptDistSqr)
        {
            activePromptDistSqr = distSqr;
            activePromptMushroom = this;
        }
    }

    private void LateUpdate()
    {
        if (isConsumed || activePromptMushroom != this) return;

        if (!UIManager.GameplayInputBlocked && Input.GetKeyDown(interactKey))
        {
            StartCoroutine(ConsumeRoutine());
        }
    }

    private IEnumerator ConsumeRoutine()
    {
        isConsumed = true;
        if (activePromptMushroom == this) activePromptMushroom = null;

        // 1. Etkiyi ve bulut rengini belirle
        MushroomOutcome outcome;
        Color cloudColor;

        if (Random.value < goodEffectChance)
        {
            outcome = MushroomOutcome.JumpBoost;
            cloudColor = jumpBoostCloudColor;
        }
        else if (Random.value < 0.5f)
        {
            outcome = MushroomOutcome.Poison;
            cloudColor = poisonCloudColor;
        }
        else
        {
            outcome = MushroomOutcome.DamageReduction;
            cloudColor = damageDebuffCloudColor;
        }

        // 2. Bulutu patlat (baðýmsýz obje olduðu için mantar yok olsa da bulut daðýlmaya devam eder)
        SpawnCloudBurst(transform.position + Vector3.up * 0.45f, cloudColor);

        // 3. Bulut yarýçapý içindeki tüm yaþayan oyuncularý etkile
        float radiusSqr = cloudRadius * cloudRadius;
        for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
        {
            PlayerStats player = PlayerStats.ActivePlayers[i];
            if (player == null || player.IsIncapacitated) continue;

            float distSqr = (player.transform.position - transform.position).sqrMagnitude;
            if (distSqr > radiusSqr) continue;

            MushroomEffectHandler handler = player.GetComponent<MushroomEffectHandler>();
            if (handler == null)
                handler = player.gameObject.AddComponent<MushroomEffectHandler>();

            switch (outcome)
            {
                case MushroomOutcome.Poison:
                    handler.ApplyPoison(poisonTotalMaxHealthPercent, poisonDuration);
                    break;
                case MushroomOutcome.DamageReduction:
                    handler.ApplyDamageReduction(damageReductionRatio, damageReductionDuration);
                    break;
                case MushroomOutcome.JumpBoost:
                    handler.ApplyPermanentJumpBoost(permanentJumpBoost, maxTotalJumpBoost);
                    break;
            }
        }

        // 4. Bulut mantarý tam perdelediðinde (0.08 sn sonra) mantarý yok et
        yield return new WaitForSeconds(0.08f);
        Destroy(gameObject);
    }

    private void SpawnCloudBurst(Vector3 pos, Color baseColor)
    {
        GameObject vfxObj = new GameObject("MushroomCloud_VFX");
        vfxObj.transform.position = pos;

        ParticleSystem ps = vfxObj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 1.6f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 4.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(1.1f, 2.2f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = -0.08f; // Hafifçe yukarý süzülsün
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 60;

        Color darkerTone = new Color(baseColor.r * 0.65f, baseColor.g * 0.65f, baseColor.b * 0.65f, baseColor.a);
        main.startColor = new ParticleSystem.MinMaxGradient(baseColor, darkerTone);

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 38) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.45f;

        var limitVelocity = ps.limitVelocityOverLifetime;
        limitVelocity.enabled = true;
        limitVelocity.dampen = 0.18f;
        limitVelocity.limit = 0.5f;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.45f),
            new Keyframe(0.25f, 1.25f),
            new Keyframe(1f, 1.65f)
        ));

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient fadeGrad = new Gradient();
        fadeGrad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.8f, 0.35f), new GradientAlphaKey(0f, 1f) }
        );
        colorOverLifetime.color = fadeGrad;

        var renderer = vfxObj.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = GetOrCreateCloudMaterial();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        ps.Play();
        Destroy(vfxObj, 2.6f);
    }

    private static Material GetOrCreateCloudMaterial()
    {
        if (sharedCloudMaterial != null) return sharedCloudMaterial;

        // Yumuþak bulut görünümü için bellek içi 64x64 dairesel doku üret
        const int size = 64;
        Texture2D softTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        softTex.wrapMode = TextureWrapMode.Clamp;

        float center = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - center) / center;
                float dy = (y - center) / center;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(1f - dist);
                alpha = alpha * alpha * (3f - 2f * alpha); // Smoothstep
                softTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        softTex.Apply();

        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");

        sharedCloudMaterial = new Material(sh) { mainTexture = softTex };
        return sharedCloudMaterial;
    }

    private static PlayerStats GetLocalLivingPlayer()
    {
        for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
        {
            PlayerStats p = PlayerStats.ActivePlayers[i];
            if (p != null && p.isLocalPlayer && !p.IsIncapacitated)
                return p;
        }
        return null;
    }

    private void OnGUI()
    {
        if (activePromptMushroom != this || isConsumed) return;

        GUIStyle promptStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 18,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        promptStyle.normal.textColor = Color.white;

        float w = 210f;
        float h = 36f;
        GUI.Box(new Rect((Screen.width - w) * 0.5f, Screen.height * 0.68f, w, h), $"[{interactKey}] Mantarý Ye", promptStyle);
    }
}
