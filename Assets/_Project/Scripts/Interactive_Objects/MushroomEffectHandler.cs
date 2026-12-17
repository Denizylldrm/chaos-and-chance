using UnityEngine;

public class MushroomEffectHandler : MonoBehaviour
{
    private PlayerStats stats;

    private float poisonTimer = 0f;
    private float poisonDps = 0f;

    private float damageDebuffTimer = 0f;
    private float activeDamagePenalty = 0f;

    private float totalJumpBonus = 0f;

    private string feedbackText = "";
    private Color feedbackColor = Color.white;
    private float feedbackExpireTime = 0f;

    public bool IsPoisoned => poisonTimer > 0f;
    public float RemainingPoisonTime => Mathf.Max(0f, poisonTimer);
    public float RemainingDamageDebuffTime => Mathf.Max(0f, damageDebuffTimer);

    private float poisonTickTimer = 0f;
    private float poisonDamagePerTick = 0f;
    private const float POISON_TICK_INTERVAL = 1f;
    private void Awake()
    {
        stats = GetComponent<PlayerStats>();
    }

    private void Update()
    {
        if (stats == null) return;

        // 10 saniyelik zehir (MaxHealth'in %40'ýný düþürür)
        if (poisonTimer > 0f)
        {
            if (stats.IsIncapacitated)
            {
                poisonTimer = 0f;
                if (stats.isLocalPlayer) UIManager.SetLocalPlayerPoisoned(false);
            }
            else
            {
                poisonTimer -= Time.deltaTime;
                poisonTickTimer -= Time.deltaTime;

                if (poisonTickTimer <= 0f)
                {
                    poisonTickTimer += POISON_TICK_INTERVAL;
                    stats.TakeSafeZonePenaltyDamage(poisonDamagePerTick);
                }

                if (poisonTimer <= 0f)
                {
                    poisonTimer = 0f;
                    if (stats.isLocalPlayer) UIManager.SetLocalPlayerPoisoned(false);
                }
            }
        }
        // 60 saniyelik hasar azaltma (süre bitince maðaza yükseltmelerini bozmadan eski hasarý geri verir)
        if (damageDebuffTimer > 0f)
        {
            damageDebuffTimer -= Time.deltaTime;
            if (damageDebuffTimer <= 0f)
            {
                damageDebuffTimer = 0f;
                stats.damageMultiplier += activeDamagePenalty;
                activeDamagePenalty = 0f;
            }
        }
    }

    public void ApplyPoison(float totalMaxHealthPercent, float duration)
    {
        if (stats == null || stats.IsIncapacitated || duration <= 0f) return;

        float totalDamage = stats.maxHealth * Mathf.Clamp01(totalMaxHealthPercent);
        int totalTicks = Mathf.Max(1, Mathf.RoundToInt(duration / POISON_TICK_INTERVAL));

        poisonDamagePerTick = totalDamage / totalTicks;
        poisonTimer = duration;
        poisonTickTimer = 0.05f; // Ýlk yeþil zehir darbesi hemen görünsün

        if (stats.isLocalPlayer)
        {
            UIManager.SetLocalPlayerPoisoned(true);
            ShowFeedback($"ZEHÝRLÝ MANTAR BULUTU! ({duration:F0} sn zehir)", new Color(0.35f, 0.95f, 0.25f));
        }
    }

    public void ApplyDamageReduction(float reductionRatio, float duration)
    {
        if (stats == null || stats.IsIncapacitated || duration <= 0f) return;

        if (damageDebuffTimer > 0f)
        {
            damageDebuffTimer += duration; // Kalan sürenin üstüne ekle (örn. 20 + 30 = 50 sn)
        }
        else
        {
            float penalty = stats.damageMultiplier * Mathf.Clamp(reductionRatio, 0.05f, 0.75f);
            activeDamagePenalty = penalty;
            stats.damageMultiplier = Mathf.Max(0.2f, stats.damageMultiplier - penalty);
            damageDebuffTimer = duration;
        }

        if (stats.isLocalPlayer)
        {
            ShowFeedback($"LANETLÝ MANTAR! (-%{Mathf.RoundToInt(reductionRatio * 100f)} Hasar / {Mathf.CeilToInt(damageDebuffTimer)} sn)", new Color(0.95f, 0.45f, 0.12f));
        }
    }

    public void ApplyPermanentJumpBoost(float boostAmount, float maxTotalBonus)
    {
        if (stats == null || stats.IsIncapacitated) return;

        float remainingCap = Mathf.Max(0f, maxTotalBonus - totalJumpBonus);
        float actualGain = Mathf.Min(boostAmount, remainingCap);

        if (actualGain > 0f)
        {
            stats.jumpForce += actualGain;
            totalJumpBonus += actualGain;

            if (stats.isLocalPlayer)
                ShowFeedback($"ÞANSLI MANTAR! Kalýcý Zýplama Arttý (+{actualGain:F2})", new Color(0.25f, 0.75f, 1f));
        }
        else if (stats.isLocalPlayer)
        {
            ShowFeedback("MANTAR: Zýplama Maksimum Seviyede!", new Color(0.45f, 0.85f, 1f));
        }
    }

    private void ShowFeedback(string message, Color color)
    {
        feedbackText = message;
        feedbackColor = color;
        feedbackExpireTime = Time.time + 3.2f;
    }

    private void OnGUI()
    {
        if (stats == null || !stats.isLocalPlayer) return;
        if (Time.time >= feedbackExpireTime || string.IsNullOrEmpty(feedbackText)) return;

        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            fontSize = 20,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        style.normal.textColor = feedbackColor;

        float w = 560f;
        float h = 38f;
        GUI.Label(new Rect((Screen.width - w) * 0.5f, Screen.height * 0.22f, w, h), feedbackText, style);
    }
}
