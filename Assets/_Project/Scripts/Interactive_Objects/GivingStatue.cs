using System.Collections;
using UnityEngine;
using TMPro;

[RequireComponent(typeof(SphereCollider))]
public class GivingStatue : MonoBehaviour
{
    public enum BuffType
    {
        MaxHealthAndHeal,
        MoveSpeed,
        ArmorBonus,
        DamageBonus,
        AttackSpeedBonus
    }

    [Header("Güçlendirme Havuzu Deðerleri")]
    [SerializeField] private float bonusMaxHealth = 60f;        // +60 Maks Can ve Anýnda Þifa
    [SerializeField] private float bonusMoveSpeed = 1.25f;      // +1.25 Kalýcý Hareket Hýzý
    [SerializeField] private float bonusArmor = 15f;            // +15 Zýrh
    [SerializeField] private float bonusDamageMultiplier = 0.25f; // +%25 Hasar Artýþý
    [SerializeField] private float bonusAttackSpeed = 0.25f;    // +%25 Saldýrý Hýzý

    [Header("Zemin ve Yazý Hizalama")]
    [SerializeField] private float groundHeightOffset = 0.05f;
    [SerializeField] private float interactionRadius = 5.5f;
    [SerializeField] private float textForwardOffset = 2.2f;
    [SerializeField] private float textHeightOffset = 3.2f;

    [Header("Altýn Halka Efekti Ayarlarý")]
    [SerializeField] private int ringCount = 5;
    [SerializeField] private float ringSpawnInterval = 0.16f;
    [SerializeField] private float ringRiseDuration = 0.9f;
    [SerializeField] private float startHeight = 1.0f;
    [SerializeField] private float endHeight = 2.6f;
    [SerializeField] private float startRadius = 0.9f;
    [SerializeField] private float endRadius = 0.2f;

    // Bu deðiþken her oyuncunun kendi istemcisinde (Local) tutulur.
    // Ben kullandýðýmda sadece bende true olur; arkadaþýmýn ekranýnda false kalýr ve o da kullanabilir!
    private bool hasLocalPlayerUsed = false;
    private string grantedBuffAnnouncement = "";
    private float announcementTimer = 0f;

    private PlayerStats localPlayerInRange;
    private TextMeshPro statusText3D;
    private static Material cachedGoldRingMaterial;

    private void Awake()
    {
        SetupCollidersCorrectly();
        CreateFloatingStatusText();
    }

    private void SetupCollidersCorrectly()
    {
        SphereCollider[] spheres = GetComponents<SphereCollider>();
        foreach (SphereCollider sc in spheres)
        {
            sc.isTrigger = true;
            sc.center = new Vector3(0f, 1.5f, 0f);
            sc.radius = interactionRadius;
        }

        MeshFilter[] meshFilters = GetComponentsInChildren<MeshFilter>();
        foreach (MeshFilter mf in meshFilters)
        {
            if (mf.sharedMesh != null && mf.GetComponent<Collider>() == null)
            {
                MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
            }
        }
    }

    private void Start()
    {
        AlignToGroundSlope();
    }

    private void AlignToGroundSlope()
    {
        Collider[] ownColliders = GetComponentsInChildren<Collider>();
        foreach (Collider col in ownColliders) col.enabled = false;

        Vector3 rayOrigin = transform.position + Vector3.up * 8f;
        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 20f))
        {
            transform.position = hit.point + hit.normal * groundHeightOffset;
            Quaternion slopeRotation = Quaternion.FromToRotation(Vector3.up, hit.normal);
            transform.rotation = slopeRotation * Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        }

        foreach (Collider col in ownColliders) col.enabled = true;
    }

    private void Update()
    {
        if (announcementTimer > 0f)
        {
            announcementTimer -= Time.deltaTime;
        }

        CheckLocalPlayerDistanceFallback();
        UpdateFloatingStatusText();

        // Sadece bu oyuncu henüz kullanmadýysa E tuþuna basabilir
        if (!hasLocalPlayerUsed && localPlayerInRange != null && !localPlayerInRange.IsIncapacitated)
        {
            if (!UIManager.IsGamePausedOrModalOpen && Input.GetKeyDown(KeyCode.E))
            {
                UseStatueByLocalPlayer(localPlayerInRange);
            }
        }
    }

    private void CheckLocalPlayerDistanceFallback()
    {
        if (localPlayerInRange != null)
        {
            float dist = Vector3.Distance(transform.position, localPlayerInRange.transform.position);
            if (dist > interactionRadius + 1.5f)
            {
                localPlayerInRange = null;
            }
            return;
        }

        Collider[] hits = Physics.OverlapSphere(transform.position + Vector3.up * 1.5f, interactionRadius);
        foreach (Collider col in hits)
        {
            PlayerStats stats = col.GetComponentInParent<PlayerStats>();
            if (stats != null && stats.isLocalPlayer)
            {
                localPlayerInRange = stats;
                break;
            }
        }
    }

    private void UseStatueByLocalPlayer(PlayerStats player)
    {
        // Bu oyuncu için heykeli kilitle (Diðer oyuncular kendi ekranlarýnda kullanmaya devam edebilir)
        hasLocalPlayerUsed = true;

        // Havuzdan rastgele bir güçlendirme seç
        BuffType chosenBuff = (BuffType)Random.Range(0, 5);
        ApplyRandomBuffToPlayer(player, chosenBuff);

        // Karakterin üzerinde altýn sarýsý yükselen halkalar oynat
        player.StartCoroutine(PlayGoldRingsEffect(player.transform));
    }

    private void ApplyRandomBuffToPlayer(PlayerStats player, BuffType buff)
    {
        switch (buff)
        {
            case BuffType.MaxHealthAndHeal:
                player.maxHealth += bonusMaxHealth;
                player.HealMissingHealthOnly(bonusMaxHealth);
                grantedBuffAnnouncement = $"+{bonusMaxHealth} Maksimum Can!";
                break;

            case BuffType.MoveSpeed:
                player.moveSpeed += bonusMoveSpeed;
                grantedBuffAnnouncement = $"+{bonusMoveSpeed} Hareket Hýzý!";
                break;

            case BuffType.ArmorBonus:
                TryAddStatValue(player, new string[] { "armor", "defense", "zirh" }, bonusArmor, out bool armorApplied);
                if (!armorApplied) player.HealMissingHealthOnly(bonusMaxHealth);
                grantedBuffAnnouncement = armorApplied ? $"+{bonusArmor} Zýrh Güçlendirmesi!" : $"+{bonusMaxHealth} Kutsal Þifa!";
                break;

            case BuffType.DamageBonus:
                TryAddStatMultiplier(player, new string[] { "damageMultiplier", "attackDamage", "damage", "baseDamage" }, bonusDamageMultiplier, out bool dmgApplied);
                if (!dmgApplied) player.moveSpeed += bonusMoveSpeed;
                grantedBuffAnnouncement = dmgApplied ? $"+%{Mathf.RoundToInt(bonusDamageMultiplier * 100)} Saldýrý Gücü!" : $"+{bonusMoveSpeed} Çeviklik!";
                break;

            case BuffType.AttackSpeedBonus:
                TryAddStatMultiplier(player, new string[] { "attackSpeedMultiplier", "attackSpeed", "fireRate", "cooldownReduction" }, bonusAttackSpeed, out bool aspdApplied);
                if (!aspdApplied)
                {
                    player.maxHealth += bonusMaxHealth * 0.5f;
                    player.moveSpeed += bonusMoveSpeed * 0.5f;
                }
                grantedBuffAnnouncement = aspdApplied ? $"+%{Mathf.RoundToInt(bonusAttackSpeed * 100)} Saldýrý Hýzý!" : "Hibrit Güçlendirme (Can & Hýz)!";
                break;
        }

        announcementTimer = 4.0f; // 4 saniye boyunca hangi buff'ýn çýktýðýný parlak yazýyla göster
    }

    // PlayerStats içindeki deðiþken adlarý farklý olsa bile Reflection ile otomatik bulup artýrýr
    private void TryAddStatValue(PlayerStats player, string[] possibleFieldNames, float amountToAdd, out bool success)
    {
        success = false;
        var type = player.GetType();
        foreach (string fieldName in possibleFieldNames)
        {
            var field = type.GetField(fieldName, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null && field.FieldType == typeof(float))
            {
                float current = (float)field.GetValue(player);
                field.SetValue(player, current + amountToAdd);
                success = true;
                return;
            }
            var prop = type.GetProperty(fieldName, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (prop != null && prop.CanRead && prop.CanWrite && prop.PropertyType == typeof(float))
            {
                float current = (float)prop.GetValue(player);
                prop.SetValue(player, current + amountToAdd);
                success = true;
                return;
            }
        }
    }

    private void TryAddStatMultiplier(PlayerStats player, string[] possibleFieldNames, float percentBonus, out bool success)
    {
        success = false;
        var type = player.GetType();
        foreach (string fieldName in possibleFieldNames)
        {
            var field = type.GetField(fieldName, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null && field.FieldType == typeof(float))
            {
                float current = (float)field.GetValue(player);
                float added = Mathf.Max(1f, current) * percentBonus;
                field.SetValue(player, current + added);
                success = true;
                return;
            }
        }
    }

    private IEnumerator PlayGoldRingsEffect(Transform targetPlayer)
    {
        if (targetPlayer == null) yield break;

        GameObject effectRoot = new GameObject("GoldBuffRingsVFX");
        effectRoot.transform.position = targetPlayer.position;

        for (int i = 0; i < ringCount; i++)
        {
            if (targetPlayer == null) break;
            StartCoroutine(AnimateSingleGoldRing(effectRoot.transform, targetPlayer));
            yield return new WaitForSeconds(ringSpawnInterval);
        }

        yield return new WaitForSeconds(ringRiseDuration + 0.5f);
        if (effectRoot != null) Destroy(effectRoot);
    }

    private IEnumerator AnimateSingleGoldRing(Transform parent, Transform targetPlayer)
    {
        if (parent == null || targetPlayer == null) yield break;

        GameObject ringObj = new GameObject("GoldRing");
        ringObj.transform.SetParent(parent, false);

        LineRenderer lr = ringObj.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.loop = true;
        lr.positionCount = 40;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.material = GetOrCreateGoldRingMaterial();

        Renderer charRenderer = targetPlayer.GetComponentInChildren<Renderer>();

        float elapsed = 0f;
        while (elapsed < ringRiseDuration)
        {
            if (ringObj == null || targetPlayer == null) yield break;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / ringRiseDuration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            float basePosY = (charRenderer != null) ? charRenderer.bounds.min.y : targetPlayer.position.y;
            float currentWorldY = basePosY + Mathf.Lerp(startHeight, endHeight, smoothT);
            float currentRadius = Mathf.Lerp(startRadius, endRadius, Mathf.Pow(t, 1.15f));

            float alpha = Mathf.Sin(t * Mathf.PI);
            Color goldColor = new Color(1f, 0.82f, 0.2f, alpha * 0.95f); // Altýn sarýsý
            lr.startColor = goldColor;
            lr.endColor = goldColor;

            float width = Mathf.Lerp(0.085f, 0.025f, t);
            lr.startWidth = width;
            lr.endWidth = width;

            int segments = lr.positionCount;
            for (int i = 0; i < segments; i++)
            {
                float angle = (float)i / segments * Mathf.PI * 2f;
                float x = targetPlayer.position.x + Mathf.Cos(angle) * currentRadius;
                float z = targetPlayer.position.z + Mathf.Sin(angle) * currentRadius;
                lr.SetPosition(i, new Vector3(x, currentWorldY, z));
            }

            yield return null;
        }

        if (ringObj != null) Destroy(ringObj);
    }

    private static Material GetOrCreateGoldRingMaterial()
    {
        if (cachedGoldRingMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            cachedGoldRingMaterial = new Material(shader);
        }
        return cachedGoldRingMaterial;
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerStats stats = other.GetComponentInParent<PlayerStats>();
        if (stats != null && stats.isLocalPlayer) localPlayerInRange = stats;
    }

    private void OnTriggerExit(Collider other)
    {
        PlayerStats stats = other.GetComponentInParent<PlayerStats>();
        if (stats != null && stats == localPlayerInRange) localPlayerInRange = null;
    }

    private void CreateFloatingStatusText()
    {
        GameObject textObj = new GameObject("Statue_StatusText");
        textObj.transform.SetParent(transform, false);
        textObj.transform.localPosition = new Vector3(0f, textHeightOffset, 0f);

        statusText3D = textObj.AddComponent<TextMeshPro>();
        statusText3D.fontSize = 4.5f;
        statusText3D.alignment = TextAlignmentOptions.Center;
        statusText3D.textWrappingMode = TextWrappingModes.NoWrap;
        statusText3D.text = "";
    }

    private void UpdateFloatingStatusText()
    {
        if (statusText3D == null) return;

        if (Camera.main != null)
        {
            Vector3 toCam = Camera.main.transform.position - transform.position;
            Vector3 toCamFlat = new Vector3(toCam.x, 0f, toCam.z);

            if (toCamFlat.sqrMagnitude > 0.001f)
            {
                Vector3 dirToCam = toCamFlat.normalized;
                statusText3D.transform.position = transform.position + transform.up * textHeightOffset + dirToCam * textForwardOffset;
                statusText3D.transform.rotation = Quaternion.LookRotation(-dirToCam, Vector3.up);
            }
        }

        // Buff alýndýktan sonraki ilk 4 saniye hangi buff'ýn çýktýðýný altýn rengiyle göster
        if (announcementTimer > 0f)
        {
            statusText3D.color = new Color(1f, 0.85f, 0.2f, 1f);
            statusText3D.text = $"Kutsama: {grantedBuffAnnouncement}";
            return;
        }

        if (localPlayerInRange != null)
        {
            if (hasLocalPlayerUsed)
            {
                statusText3D.color = new Color(0.65f, 0.65f, 0.65f, 1f);
                statusText3D.text = "Kutsama Alýndý";
            }
            else
            {
                statusText3D.color = new Color(1f, 0.85f, 0.25f, 1f);
                statusText3D.text = "[E] Kutsama Al";
            }
        }
        else
        {
            statusText3D.text = "";
        }
    }
}
