using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using TMPro;

[RequireComponent(typeof(BoxCollider))]
public class MarketSafeZone : MonoBehaviour
{
    public static readonly List<MarketSafeZone> ActiveZones = new List<MarketSafeZone>();

    [Header("Güvenli Alan (Çit Sýnýrý) Ayarlarý")]
    public Vector3 zoneSize = new Vector3(17.5f, 7.5f, 22f);
    public Vector3 zoneCenterOffset = new Vector3(0.2f, 3f, -0.5f);

    [Header("Kabin Ýç Odasý (Kamera & Hologram Hapsi)")]
    [Tooltip("Oyun baþladýðýnda iç oda masalarýndan ve iç duvarlardan otomatik ölçülür (Verandayý dahil etmez)")]
    public Bounds cabinInteriorWorldBounds;
    public bool hasCabinInteriorBounds = false;
    [Tooltip("Kameranýn kabin iç duvarlarýna yaklaþabileceði en yakýn mesafe (Metre)")]
    public float cameraWallPadding = 0.28f;

    [Header("Hologram Güvenli Sýnýrý (Buton Hizalarýndan Otomatik Ölçülür)")]
    public Bounds hologramSafeBounds;
    public bool hasHologramSafeBounds = false;

    [Header("Süre Sýnýrý ve Ceza Hasarý (2 Dakika)")]
    public float maxStayDuration = 120f;
    public float overtimeDamagePerTick = 30f;
    public float overtimeTickInterval = 1f;

    [Header("Otomatik Duvar & Çit Fizik/Gölge Kurulumu")]
    public bool autoSetupCollidersAndShadows = true;

    [Header("Düþman Uzaklaþtýrma")]
    public float enemyRepelMargin = 1.5f;

    [Header("Ekran Sayacý UI")]
    public TextMeshProUGUI safeZoneTimerText;

    private BoxCollider zoneCollider;
    private int lastDisplayedSecond = -1;
    private bool lastDisplayedOvertime = false;

    private readonly Dictionary<Material, Material> exteriorMaterials = new Dictionary<Material, Material>();

    private readonly Dictionary<Material, Material> interiorMaterials = new Dictionary<Material, Material>();
    internal Renderer CameraDoor { get; private set; }

    private void TintInterior()
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        if (!lit) return;
        foreach (var renderer in GetComponentsInChildren<MeshRenderer>(true))
        {
            string part = renderer.name.Split('_')[0];
            Color tint;
            switch (part)
            {
                case "cabinWallsInterior": tint = new Color(0.78f, 0.91f, 1f); break;
                case "cabinFloor": tint = new Color(0.85f, 0.89f, 0.91f); break;
                case "door": tint = new Color(0.76f, 0.85f, 0.91f); break;
                case "cabinInteriorFireplace": tint = new Color(0.68f, 0.69f, 0.7f); break;
                default:
                    if (!part.StartsWith("table", System.StringComparison.OrdinalIgnoreCase)) continue;
                    tint = new Color(0.87f, 0.87f, 0.85f);
                    break;
            }

            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                var source = materials[i];
                if (!source || !source.mainTexture) continue;
                if (!interiorMaterials.TryGetValue(source, out var variant))
                {
                    variant = source.shader == lit ? new Material(source) : new Material(lit)
                    {
                        mainTexture = source.mainTexture,
                        mainTextureScale = source.mainTextureScale,
                        mainTextureOffset = source.mainTextureOffset
                    };
                    variant.color = tint;
                    variant.SetFloat("_Smoothness", 0.16f);
                    if (source.shader != lit)
                    {
                        // Keep the grain visible in the shaded room without lighting the scene.
                        variant.EnableKeyword("_EMISSION");
                        variant.SetTexture("_EmissionMap", source.mainTexture);
                        variant.SetColor("_EmissionColor", tint * 0.10f);
                    }
                    interiorMaterials.Add(source, variant);
                }
                materials[i] = variant;
            }
            renderer.sharedMaterials = materials;
        }
    }

    private void TintExterior()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) return;
        foreach (var renderer in GetComponentsInChildren<MeshRenderer>(true))
        {
            string part = renderer.name.Split('_')[0];
            Color tint;
            switch (part)
            {
                case "cabinRoof": case "cabinTopRoof": case "supportStones": case "cabinExteriorFireplace":
                    tint = new Color(0.64f, 0.65f, 0.66f);
                    break;
                case "cabinWallsExterior": case "cabinBase": case "cabinUpperWalls": case "porchFloor":
                case "porchPole": case "woodPillar": case "wallTimberJoint": case "porchFloorSupportTimber":
                case "porchTimbersSupport": case "cabinWoodWork": case "window": case "doorFrame":
                case "doorAttachFrame": case "doorThreshold":
                    tint = new Color(0.76f, 0.76f, 0.75f);
                    break;
                default: continue;
            }
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                var source = materials[i];
                if (!source || !source.mainTexture) continue;
                if (!exteriorMaterials.TryGetValue(source, out var variant))
                {
                    variant = new Material(shader) { mainTexture = source.mainTexture, color = tint };
                    variant.SetFloat("_Smoothness", 0.12f);
                    variant.mainTextureScale = source.mainTextureScale;
                    variant.mainTextureOffset = source.mainTextureOffset;
                    exteriorMaterials.Add(source, variant);
                }
                materials[i] = variant;
            }
            renderer.sharedMaterials = materials;
        }
    }

    private void OnDestroy()
    {
        foreach (var material in interiorMaterials.Values)
            if (material) Destroy(material);
        foreach (var material in exteriorMaterials.Values)
            if (material) Destroy(material);
    }

    private void Awake()
    {
        // Fanlarýn aþýrý çalýþmasýný önlemek için masaüstünde saðlýklý FPS üst sýnýrý (144 FPS)
        if (Application.targetFrameRate <= 0 || Application.targetFrameRate > 240)
        {
            Application.targetFrameRate = 144;
        }

        TintExterior();
        TintInterior();
        zoneCollider = GetComponent<BoxCollider>();
        zoneCollider.isTrigger = true;
        SyncColliderBounds();

        if (autoSetupCollidersAndShadows)
            SetupCabinAndFenceColliders();

        CalculateCabinInteriorBounds();
    }

    private void Start()
    {
        CalculateCabinInteriorBounds();
    }

    private void OnValidate()
    {
        zoneCollider = GetComponent<BoxCollider>();
        if (zoneCollider != null)
        {
            zoneCollider.isTrigger = true;
            SyncColliderBounds();
        }
    }

    [ContextMenu("Kabin Ýç Oda Sýnýrlarýný Þimdi Hesapla")]
    public void CalculateCabinInteriorBounds()
    {
        InGameStore[] stores = GetComponentsInChildren<InGameStore>(true);
        MeshRenderer[] allRenderers = GetComponentsInChildren<MeshRenderer>(true);

        if (stores != null && stores.Length > 0)
        {
            Bounds btnBounds = new Bounds();
            bool foundBtn = false;

            foreach (InGameStore s in stores)
            {
                if (s == null) continue;
                if (!foundBtn)
                {
                    btnBounds = new Bounds(s.transform.position, Vector3.zero);
                    foundBtn = true;
                }
                else
                {
                    btnBounds.Encapsulate(s.transform.position);
                }
            }

            if (foundBtn)
            {
                Vector3 hMin = new Vector3(btnBounds.min.x - 0.04f, btnBounds.min.y, btnBounds.min.z - 0.04f);
                Vector3 hMax = new Vector3(btnBounds.max.x + 0.04f, btnBounds.max.y + 4.2f, btnBounds.max.z + 0.04f);
                hologramSafeBounds.SetMinMax(hMin, hMax);
                hasHologramSafeBounds = true;
            }
        }

        Bounds innerFurnishingsBounds = new Bounds();
        bool foundFurnishings = false;

        foreach (MeshRenderer mr in allRenderers)
        {
            if (mr == null) continue;
            string n = mr.gameObject.name.ToLowerInvariant();
            string parentName = mr.transform.parent != null ? mr.transform.parent.name.ToLowerInvariant() : "";

            if (n.Contains("table") || parentName.Contains("table"))
            {
                if (!foundFurnishings) { innerFurnishingsBounds = mr.bounds; foundFurnishings = true; }
                else innerFurnishingsBounds.Encapsulate(mr.bounds);
            }
        }

        if (stores != null && stores.Length > 0)
        {
            foreach (InGameStore s in stores)
            {
                if (s == null) continue;
                Bounds btnB = new Bounds(s.transform.position, new Vector3(0.4f, 0.2f, 0.4f));
                if (!foundFurnishings) { innerFurnishingsBounds = btnB; foundFurnishings = true; }
                else innerFurnishingsBounds.Encapsulate(btnB);
            }
        }

        if (foundFurnishings)
        {
            float floorY = innerFurnishingsBounds.min.y;
            float tableTopY = innerFurnishingsBounds.max.y;

            float minX = innerFurnishingsBounds.min.x - 0.05f;
            float maxX = innerFurnishingsBounds.max.x + 0.05f;
            float minZ = innerFurnishingsBounds.min.z - 0.05f;
            float maxZ = innerFurnishingsBounds.max.z + 0.05f;

            if (stores != null && stores.Length > 0)
            {
                Vector3 avgBtn = Vector3.zero;
                int cnt = 0;
                foreach (var s in stores)
                {
                    if (s != null) { avgBtn += s.transform.position; cnt++; }
                }
                if (cnt > 0)
                {
                    avgBtn /= cnt;
                    float distToMinZ = Mathf.Abs(avgBtn.z - innerFurnishingsBounds.min.z);
                    float distToMaxZ = Mathf.Abs(innerFurnishingsBounds.max.z - avgBtn.z);

                    if (distToMaxZ < distToMinZ)
                    {
                        maxZ = innerFurnishingsBounds.max.z - 0.02f;
                        minZ = DetectDoorWallCoordinate(innerFurnishingsBounds, false, minZ - 0.55f);
                    }
                    else
                    {
                        minZ = innerFurnishingsBounds.min.z + 0.02f;
                        maxZ = DetectDoorWallCoordinate(innerFurnishingsBounds, true, maxZ + 0.55f);
                    }
                }
            }

            float ceilingY = floorY + 4.4f;
            Vector3 roomCenter = new Vector3((minX + maxX) * 0.5f, tableTopY + 0.5f, (minZ + maxZ) * 0.5f);
            if (Physics.Raycast(roomCenter, Vector3.up, out RaycastHit roofHit, 8f, ~0, QueryTriggerInteraction.Ignore))
            {
                ceilingY = Mathf.Clamp(roofHit.point.y, floorY + 3.4f, floorY + 5.5f);
            }

            Vector3 finalMin = new Vector3(minX, floorY, minZ);
            Vector3 finalMax = new Vector3(maxX, ceilingY, maxZ);
            cabinInteriorWorldBounds.SetMinMax(finalMin, finalMax);
            hasCabinInteriorBounds = true;
            return;
        }

        Bounds fallbackBounds = new Bounds();
        bool foundAny = false;
        foreach (MeshRenderer mr in allRenderers)
        {
            if (mr == null) continue;
            string n = mr.gameObject.name.ToLowerInvariant();
            if (n.Contains("fence") || n.Contains("cit")) continue;

            if (n.Contains("cabinwallsinterior") || n.Contains("wooden_store") || n.Contains("cabin"))
            {
                if (!foundAny) { fallbackBounds = mr.bounds; foundAny = true; }
                else fallbackBounds.Encapsulate(mr.bounds);
            }
        }

        if (foundAny)
        {
            cabinInteriorWorldBounds = fallbackBounds;
            hasCabinInteriorBounds = true;
        }
    }

    private float DetectDoorWallCoordinate(Bounds tableBounds, bool doorIsPositiveZ, float defaultVal)
    {
        Vector3 dir = doorIsPositiveZ ? Vector3.forward : Vector3.back;
        float startZ = tableBounds.center.z;
        float testY = tableBounds.max.y + 0.35f;

        float[] testXOffsets = { tableBounds.min.x + 0.65f, tableBounds.max.x - 0.65f };

        foreach (float tx in testXOffsets)
        {
            Vector3 origin = new Vector3(tx, testY, startZ);
            RaycastHit[] hits = Physics.RaycastAll(origin, dir, tableBounds.extents.z + 2.0f, ~0, QueryTriggerInteraction.Ignore);
            float closestWallZ = float.MaxValue;
            bool found = false;

            foreach (var h in hits)
            {
                if (h.collider == null) continue;
                string cn = h.collider.gameObject.name.ToLowerInvariant();
                if (cn.Contains("table") || cn.Contains("fence") || cn.Contains("cit") || cn.Contains("door") ||
                    h.collider.GetComponentInParent<InGameStore>() != null ||
                    h.collider.GetComponentInParent<PlayerStats>() != null)
                    continue;

                if (h.distance > 0.2f && h.distance < closestWallZ)
                {
                    closestWallZ = h.distance;
                    defaultVal = h.point.z;
                    found = true;
                }
            }
            if (found) return defaultVal;
        }
        return defaultVal;
    }

    public bool IsPlayerInsideCabinRoom(Vector3 worldPos)
    {
        if (!hasCabinInteriorBounds) CalculateCabinInteriorBounds();
        if (!hasCabinInteriorBounds) return false;

        Bounds b = cabinInteriorWorldBounds;
        return worldPos.x >= b.min.x + 0.05f && worldPos.x <= b.max.x - 0.05f &&
               worldPos.z >= b.min.z + 0.05f && worldPos.z <= b.max.z - 0.05f &&
               worldPos.y >= b.min.y - 0.5f && worldPos.y <= b.max.y + 0.5f;
    }

    public float GetMaxCameraDistanceInsideCabin(Vector3 rayOrigin, Vector3 rayDir, float desiredDist)
    {
        if (!hasCabinInteriorBounds) return desiredDist;

        Bounds b = cabinInteriorWorldBounds;
        float pad = cameraWallPadding;

        float minX = Mathf.Min(b.min.x + pad, rayOrigin.x - 0.12f);
        float maxX = Mathf.Max(b.max.x - pad, rayOrigin.x + 0.12f);
        float minZ = Mathf.Min(b.min.z + pad, rayOrigin.z - 0.12f);
        float maxZ = Mathf.Max(b.max.z - pad, rayOrigin.z + 0.12f);
        float minY = Mathf.Min(b.min.y + 1.35f, rayOrigin.y - 0.05f);
        float maxY = Mathf.Max(b.max.y - 0.30f, rayOrigin.y + 0.20f);

        float maxAllowed = desiredDist;

        if (rayDir.x > 0.0001f)
            maxAllowed = Mathf.Min(maxAllowed, (maxX - rayOrigin.x) / rayDir.x);
        else if (rayDir.x < -0.0001f)
            maxAllowed = Mathf.Min(maxAllowed, (minX - rayOrigin.x) / rayDir.x);

        if (rayDir.z > 0.0001f)
            maxAllowed = Mathf.Min(maxAllowed, (maxZ - rayOrigin.z) / rayDir.z);
        else if (rayDir.z < -0.0001f)
            maxAllowed = Mathf.Min(maxAllowed, (minZ - rayOrigin.z) / rayDir.z);

        if (rayDir.y > 0.0001f)
            maxAllowed = Mathf.Min(maxAllowed, (maxY - rayOrigin.y) / rayDir.y);
        else if (rayDir.y < -0.0001f)
            maxAllowed = Mathf.Min(maxAllowed, (minY - rayOrigin.y) / rayDir.y);

        return Mathf.Clamp(maxAllowed, 0.35f, desiredDist);
    }

    public Vector3 ClampCameraPositionInsideCabin(Vector3 camPos)
    {
        if (!hasCabinInteriorBounds) return camPos;

        Bounds b = cabinInteriorWorldBounds;
        float pad = cameraWallPadding;

        camPos.x = Mathf.Clamp(camPos.x, b.min.x + pad, b.max.x - pad);
        camPos.z = Mathf.Clamp(camPos.z, b.min.z + pad, b.max.z - pad);
        camPos.y = Mathf.Clamp(camPos.y, b.min.y + 1.35f, b.max.y - 0.30f);
        return camPos;
    }

    public Vector3 ClampHologramInsideCabin(Vector3 holoPos, float halfWidth)
    {
        return ClampHologramInsideCabin(holoPos, Vector3.right, halfWidth);
    }

    public Vector3 ClampHologramInsideCabin(Vector3 holoPos, Vector3 cardRight, float halfWidth)
    {
        if (!hasHologramSafeBounds && !hasCabinInteriorBounds)
            CalculateCabinInteriorBounds();

        Bounds b = hasHologramSafeBounds ? hologramSafeBounds : cabinInteriorWorldBounds;
        if (b.size.sqrMagnitude < 0.01f) return holoPos;

        Vector3 toCenter = new Vector3(b.center.x - holoPos.x, 0f, b.center.z - holoPos.z);
        if (toCenter.sqrMagnitude > 0.001f)
        {
            holoPos += toCenter.normalized * 0.22f;
        }

        float extentX = Mathf.Abs(cardRight.x) * halfWidth + 0.08f;
        float extentZ = Mathf.Abs(cardRight.z) * halfWidth + 0.08f;

        if (b.size.x > extentX * 2f)
            holoPos.x = Mathf.Clamp(holoPos.x, b.min.x + extentX, b.max.x - extentX);
        else
            holoPos.x = b.center.x;

        if (b.size.z > extentZ * 2f)
            holoPos.z = Mathf.Clamp(holoPos.z, b.min.z + extentZ, b.max.z - extentZ);
        else
            holoPos.z = b.center.z;

        // Hologramýn karakterin kaskýnýn üstüne (1.80m+) rahatça çýkabilmesi için yüksek tavan sýnýrý
        if (hasHologramSafeBounds)
        {
            holoPos.y = Mathf.Clamp(holoPos.y, hologramSafeBounds.min.y + 1.55f, hologramSafeBounds.max.y - 0.2f);
        }
        else if (hasCabinInteriorBounds)
        {
            holoPos.y = Mathf.Clamp(holoPos.y, cabinInteriorWorldBounds.min.y + 1.8f, cabinInteriorWorldBounds.max.y - 0.25f);
        }

        return holoPos;
    }

    [ContextMenu("Kabin ve Çitlere Otomatik Collider + Gölge Düzeltmesi Uygula")]
    public void SetupCabinAndFenceColliders()
    {
        MeshRenderer[] renderers = GetComponentsInChildren<MeshRenderer>(true);
        foreach (MeshRenderer mr in renderers)
        {
            if (mr == null) continue;
            mr.shadowCastingMode = ShadowCastingMode.TwoSided;
            string objName = mr.gameObject.name.ToLowerInvariant();

            if (objName.Contains("lod1") || objName.Contains("lod2") || objName.Contains("lod3")) continue;
            if (objName.Contains("door_01"))
            {
                CameraDoor = mr;
                Collider existingDoorCol = mr.GetComponent<Collider>();
                if (existingDoorCol != null) DestroyImmediate(existingDoorCol);
                continue;
            }
            if (mr.GetComponent<InGameStore>() != null || mr.GetComponent<MarketSafeZone>() != null) continue;

            MeshFilter mf = mr.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                Collider existingCol = mr.GetComponent<Collider>();
                if (existingCol == null)
                {
                    MeshCollider meshCol = mr.gameObject.AddComponent<MeshCollider>();
                    meshCol.sharedMesh = mf.sharedMesh;
                    meshCol.convex = false;
                }
            }
        }
    }

    private void SyncColliderBounds()
    {
        if (zoneCollider == null) return;
        zoneCollider.size = zoneSize;
        zoneCollider.center = zoneCenterOffset;
    }

    private void OnEnable()
    {
        if (!ActiveZones.Contains(this)) ActiveZones.Add(this);
    }

    private void OnDisable()
    {
        ActiveZones.Remove(this);
        for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
        {
            PlayerStats p = PlayerStats.ActivePlayers[i];
            if (p != null)
            {
                p.isInSafeZone = false;
                SetPlayerWeaponsEnabled(p, true);
            }
        }
    }

    private void Update()
    {
        if (ActiveZones.Count > 0 && ActiveZones[0] == this)
            HandleAllPlayersAcrossZones();

        RepelEnemiesFromZone();
    }

    // OPTÝMÝZASYON: FindObjectsByType yerine doðrudan PlayerStats.ActivePlayers listesini kullanýr!

    // Sýnýrda veya fizik güncellemesinde tek karelik kopmalarý önleyen çýkýþ toleransý
    private readonly Dictionary<PlayerStats, float> exitGraceTimers = new Dictionary<PlayerStats, float>();

    private void HandleAllPlayersAcrossZones()
    {
        PlayerStats activeLocalPlayerInZone = null;
        float dt = Time.deltaTime;

        for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
        {
            PlayerStats player = PlayerStats.ActivePlayers[i];
            if (player == null) continue;

            if (player.isDead)
            {
                if (player.isInSafeZone)
                {
                    player.isInSafeZone = false;
                    SetPlayerWeaponsEnabled(player, false);
                }
                player.remainingSafeZoneTime = maxStayDuration;
                exitGraceTimers.Remove(player);
                continue;
            }

            if (!player.safeZoneTimerInitialized)
            {
                player.remainingSafeZoneTime = maxStayDuration;
                player.safeZoneTimerInitialized = true;
            }

            // Ýçerideyken 0.6m ekstra tolerans taný ki sýnýrda yürürken titreme yapmasýn
            float checkMargin = player.isInSafeZone ? 0.6f : 0f;
            bool insideAnyZone = IsPlayerInsideAnyActiveZone(player.transform.position, checkMargin);

            if (insideAnyZone)
            {
                exitGraceTimers[player] = 0.25f; // Ýçeride olduðu sürece çýkýþ toleransýný dolu tut

                if (!player.isInSafeZone)
                {
                    player.remainingSafeZoneTime = maxStayDuration;
                    player.isInSafeZone = true;
                    SetPlayerWeaponsEnabled(player, false);
                }

                if (player.remainingSafeZoneTime > 0f)
                {
                    player.remainingSafeZoneTime -= dt;
                    if (player.remainingSafeZoneTime <= 0f)
                    {
                        player.remainingSafeZoneTime = 0f;
                        player.nextSafeZonePenaltyTime = Time.time + overtimeTickInterval;
                    }
                }
                else
                {
                    if (Time.time >= player.nextSafeZonePenaltyTime)
                    {
                        player.TakeSafeZonePenaltyDamage(overtimeDamagePerTick);
                        player.nextSafeZonePenaltyTime = Time.time + overtimeTickInterval;
                    }
                }

                if (player.isLocalPlayer) activeLocalPlayerInZone = player;
            }
            else
            {
                // Tek karelik fizik/transform kaymalarýnda sayacý hemen sýfýrlama, 0.25 sn bekle!
                if (player.isInSafeZone)
                {
                    float grace = exitGraceTimers.TryGetValue(player, out float g) ? g : 0f;
                    grace -= dt;
                    exitGraceTimers[player] = grace;

                    if (grace > 0f)
                    {
                        player.remainingSafeZoneTime = Mathf.Max(0f, player.remainingSafeZoneTime - dt);
                        if (player.isLocalPlayer) activeLocalPlayerInZone = player;
                        continue;
                    }

                    player.isInSafeZone = false;
                    SetPlayerWeaponsEnabled(player, true);
                }
                player.remainingSafeZoneTime = maxStayDuration;
            }
        }
        UpdateSafeZoneUI(activeLocalPlayerInZone);
    }

    private static void SetPlayerWeaponsEnabled(PlayerStats player, bool shouldEnable)
    {
        if (player == null) return;

        Weapon[] weapons = player.GetComponentsInChildren<Weapon>(true);
        for (int i = 0; i < weapons.Length; i++)
        {
            if (weapons[i] != null && weapons[i].enabled != shouldEnable)
            {
                if (!shouldEnable) weapons[i].StopAllCoroutines();
                weapons[i].enabled = shouldEnable;
            }
        }

        OrbitSkill[] orbitSkills = player.GetComponentsInChildren<OrbitSkill>(true);
        for (int i = 0; i < orbitSkills.Length; i++)
        {
            if (orbitSkills[i] != null && orbitSkills[i].enabled != shouldEnable)
            {
                orbitSkills[i].enabled = shouldEnable;
            }
        }
    }

    public static bool IsPositionInAnySafeZone(Vector3 worldPos, float margin = 0f)
    {
        for (int i = 0; i < ActiveZones.Count; i++)
        {
            MarketSafeZone zone = ActiveZones[i];
            if (zone != null && zone.IsPointInsideZone(worldPos, margin))
                return true;
        }
        return false;
    }

    private bool IsPlayerInsideAnyActiveZone(Vector3 playerWorldPos, float margin)
    {
        return IsPositionInAnySafeZone(playerWorldPos, margin);
    }

    private void RepelEnemiesFromZone()
    {
        for (int i = 0; i < Enemy.ActiveEnemies.Count; i++)
        {
            Enemy enemy = Enemy.ActiveEnemies[i];
            if (enemy == null) continue;

            if (IsPointInsideZone(enemy.transform.position, enemyRepelMargin))
            {
                Vector3 pushPos = GetClosestOutsidePoint(enemy.transform.position, enemyRepelMargin + 0.5f);
                enemy.transform.position = pushPos;
            }
        }
    }

    public bool IsPointInsideZone(Vector3 worldPos, float extraWorldMargin = 0f)
    {
        // Karakterin pivotu ayak tabanýnda olduðu için gövde hizasýný (+0.8m) baz al
        Vector3 samplePos = worldPos + Vector3.up * 0.8f;
        Vector3 localPos = transform.InverseTransformPoint(samplePos) - zoneCenterOffset;

        Vector3 scale = transform.lossyScale;
        float marginX = extraWorldMargin / Mathf.Max(0.01f, Mathf.Abs(scale.x));
        float marginY = (extraWorldMargin + 6f) / Mathf.Max(0.01f, Mathf.Abs(scale.y));
        float marginZ = extraWorldMargin / Mathf.Max(0.01f, Mathf.Abs(scale.z));

        Vector3 halfExtents = (zoneSize * 0.5f) + new Vector3(marginX, marginY, marginZ);

        return Mathf.Abs(localPos.x) <= halfExtents.x &&
               Mathf.Abs(localPos.y) <= halfExtents.y &&
               Mathf.Abs(localPos.z) <= halfExtents.z;
    }

    public Vector3 GetClosestOutsidePoint(Vector3 worldPos, float extraWorldMargin = 1f)
    {
        Vector3 localPos = transform.InverseTransformPoint(worldPos) - zoneCenterOffset;
        Vector3 scale = transform.lossyScale;
        float marginX = extraWorldMargin / Mathf.Max(0.01f, Mathf.Abs(scale.x));
        float marginZ = extraWorldMargin / Mathf.Max(0.01f, Mathf.Abs(scale.z));
        float halfX = (zoneSize.x * 0.5f) + marginX;
        float halfZ = (zoneSize.z * 0.5f) + marginZ;

        float distToX = halfX - Mathf.Abs(localPos.x);
        float distToZ = halfZ - Mathf.Abs(localPos.z);

        if (distToX < distToZ) localPos.x = (localPos.x >= 0f ? 1f : -1f) * halfX;
        else localPos.z = (localPos.z >= 0f ? 1f : -1f) * halfZ;

        Vector3 pushedWorld = transform.TransformPoint(localPos + zoneCenterOffset);
        pushedWorld.y = worldPos.y;
        return pushedWorld;
    }

    private void UpdateSafeZoneUI(PlayerStats localPlayer)
    {
        if (localPlayer == null)
        {
            if (safeZoneTimerText != null && safeZoneTimerText.gameObject.activeSelf)
            {
                safeZoneTimerText.gameObject.SetActive(false);
                lastDisplayedSecond = -1;
            }
            return;
        }

        if (safeZoneTimerText == null) CreateDefaultSafeZoneUI();

        if (safeZoneTimerText != null)
        {
            LocalizationManager.EnsureFontSupportForText(safeZoneTimerText);

            if (!safeZoneTimerText.gameObject.activeSelf)
            {
                safeZoneTimerText.gameObject.SetActive(true);
                lastDisplayedSecond = -1;
            }

            if (localPlayer.remainingSafeZoneTime > 0f)
            {
                int totalSecs = Mathf.FloorToInt(localPlayer.remainingSafeZoneTime);
                if (totalSecs != lastDisplayedSecond || lastDisplayedOvertime)
                {
                    lastDisplayedSecond = totalSecs;
                    lastDisplayedOvertime = false;
                    int mins = totalSecs / 60;
                    int secs = totalSecs % 60;

                    string timeStr = string.Format("{0:00}:{1:00}", mins, secs);
                    safeZoneTimerText.color = new Color(0.3f, 1f, 0.5f, 1f);
                    safeZoneTimerText.text = LocalizationManager.Get("UI_SAFEZONE_TIMER", timeStr);
                }
            }
            else if (!lastDisplayedOvertime)
            {
                lastDisplayedOvertime = true;
                safeZoneTimerText.color = new Color(1f, 0.25f, 0.25f, 1f);
                safeZoneTimerText.text = LocalizationManager.Get("UI_SAFEZONE_OVERTIME", Mathf.RoundToInt(overtimeDamagePerTick));
            }
        }
    }

    private void CreateDefaultSafeZoneUI()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        Transform existing = canvas.transform.Find("SafeZoneTimer_Text");
        if (existing != null)
        {
            safeZoneTimerText = existing.GetComponent<TextMeshProUGUI>();
            return;
        }

        GameObject textObj = new GameObject("SafeZoneTimer_Text");
        textObj.transform.SetParent(canvas.transform, false);

        RectTransform rt = textObj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -105f);
        rt.sizeDelta = new Vector2(650f, 50f);

        safeZoneTimerText = textObj.AddComponent<TextMeshProUGUI>();
        safeZoneTimerText.fontSize = 26f;
        safeZoneTimerText.alignment = TextAlignmentOptions.Center;
        safeZoneTimerText.color = new Color(0.3f, 1f, 0.5f, 1f);
    }

    private void OnDrawGizmos()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0.1f, 0.95f, 0.3f, 0.2f);
        Gizmos.DrawCube(zoneCenterOffset, zoneSize);
        Gizmos.color = new Color(0.1f, 0.95f, 0.3f, 1f);
        Gizmos.DrawWireCube(zoneCenterOffset, zoneSize);
        Gizmos.matrix = Matrix4x4.identity;

        if (hasCabinInteriorBounds)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(cabinInteriorWorldBounds.center, cabinInteriorWorldBounds.size);
        }

        if (hasHologramSafeBounds)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(hologramSafeBounds.center, hologramSafeBounds.size);
        }
    }
}