#if UNITY_EDITOR
using UnityEditor;
#endif
using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
public class MountainWallGenerator : MonoBehaviour
{
    [Header("Karo tipi")]
    [Tooltip("Sadece Tile_Corner prefabinde bu kutuyu iþaretle")]
    [SerializeField] private bool isCornerTile = false;

    [Header("Dað Ölçüleri")]
    [SerializeField] private float tileSize = 40f;
    [Tooltip("Daðýn eteklerinin karo içinde nereden baþlayacaðý")]
    [SerializeField] private float mountainStartOffset = -2f;
    [SerializeField] private float minPeakHeight = 32f;
    [SerializeField] private float maxPeakHeight = 46f;

    [Header("Ön Yamaç (Küçültülmüþ Eðimli Etek)")]
    [Tooltip("Yan çýkýntýnýn öne doðru kaç metre eðimli dað yamacý olarak uzanacaðý")]
    [SerializeField] private float frontSlopeLength = 3.5f;

    [Header("Kar ve kayalýk ayarlarý")]
    [Tooltip("Dünya yüksekliðine göre kar baþlangýç sýnýrý")]
    [SerializeField] private float snowStartHeight = 19f;
    [Tooltip("Kar sarkýtlarýnýn maksimum inip-çýkma boyutu (metre)")]
    [SerializeField] private float snowWaveAmplitude = 9.5f;
    [Range(0f, 1f)]
    [Tooltip("Oval kar sarkýtlarýnýn çýkma yüzdesi (Örn: 0.45 = %45 alanda çýkar, kalan yerler sakin/düz geçer)")]
    [SerializeField] private float snowLobeChance = 0.45f;
    [SerializeField] private Material rockMaterial;
    [SerializeField] private Material snowMaterial;

    [Header("Kaya ve zirve detaylarý")]
    [Range(8, 40)]
    [SerializeField] private int resolution = 24;
    [SerializeField] private float noiseScale = 0.03f;

    [Header("Harita dýþý kaçýþ engelleyici (sýnýr duvarý)")]
    [SerializeField] private float barrierHeight = 500f;
    [SerializeField] private float barrierPushBack = 6f;

    private float leftNeighborWorldY = -1f;
    private float rightNeighborWorldY = -1f;

    private static Material fallbackRockMat;
    private static Material fallbackSnowMat;

    private void OnValidate()
    {
        EnsureValidMaterials();
        GenerateMountain();
    }

    private void Awake()
    {
        EnsureValidMaterials();
    }

    private void Start()
    {
        EnsureValidMaterials();
        GenerateMountain();
        SetupInvisibleBarrier();
    }

    public void SetMaterialsExplicitly(Material rockMat, Material snowMat)
    {
        if (rockMat != null) rockMaterial = rockMat;
        if (snowMat != null) snowMaterial = snowMat;
        EnsureValidMaterials();
        GenerateMountain();
    }

    // Daðlarýn asla pembe/mor (Missing Shader/Material) görünmemesi için projedeki gerçek materyalleri bulur veya URP materyali üretir
    private void EnsureValidMaterials()
    {
#if UNITY_EDITOR
        if (rockMaterial == null || rockMaterial.shader == null || !rockMaterial.shader.isSupported)
        {
            rockMaterial = FindProjectMaterialByKeywords("rock", "ground", "terrain", "cliff", "stone");
        }
        if (snowMaterial == null || snowMaterial.shader == null || !snowMaterial.shader.isSupported)
        {
            snowMaterial = FindProjectMaterialByKeywords("snow", "kar", "ice", "white", "high");
        }
#endif

        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null) urpLit = Shader.Find("Standard");
        if (urpLit == null) urpLit = Shader.Find("Sprites/Default");

        if (rockMaterial == null || rockMaterial.shader == null || !rockMaterial.shader.isSupported || rockMaterial.shader.name.Contains("InternalError"))
        {
            if (fallbackRockMat == null && urpLit != null)
            {
                fallbackRockMat = new Material(urpLit);
                fallbackRockMat.name = "Runtime_MountainRock_URP";
                Color rockCol = new Color(0.24f, 0.23f, 0.21f, 1f);
                fallbackRockMat.color = rockCol;
                if (fallbackRockMat.HasProperty("_BaseColor")) fallbackRockMat.SetColor("_BaseColor", rockCol);
                if (fallbackRockMat.HasProperty("_Smoothness")) fallbackRockMat.SetFloat("_Smoothness", 0.12f);
            }
            rockMaterial = fallbackRockMat;
        }

        if (snowMaterial == null || snowMaterial.shader == null || !snowMaterial.shader.isSupported || snowMaterial.shader.name.Contains("InternalError"))
        {
            if (fallbackSnowMat == null && urpLit != null)
            {
                fallbackSnowMat = new Material(urpLit);
                fallbackSnowMat.name = "Runtime_MountainSnow_URP";
                Color snowCol = new Color(0.90f, 0.93f, 0.96f, 1f);
                fallbackSnowMat.color = snowCol;
                if (fallbackSnowMat.HasProperty("_BaseColor")) fallbackSnowMat.SetColor("_BaseColor", snowCol);
                if (fallbackSnowMat.HasProperty("_Smoothness")) fallbackSnowMat.SetFloat("_Smoothness", 0.35f);
            }
            snowMaterial = fallbackSnowMat;
        }
    }

#if UNITY_EDITOR
    private static Material FindProjectMaterialByKeywords(params string[] keywords)
    {
        string[] guids = AssetDatabase.FindAssets("t:Material");
        foreach (string kw in keywords)
        {
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                string fileName = System.IO.Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                if (fileName.Contains(kw.ToLowerInvariant()))
                {
                    Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (m != null && m.shader != null && m.shader.isSupported && !m.shader.name.Contains("InternalError"))
                    {
                        return m;
                    }
                }
            }
        }
        return null;
    }
#endif

    public void SetNeighborBaseHeights(float leftY, float rightY)
    {
        leftNeighborWorldY = leftY;
        rightNeighborWorldY = rightY;
        GenerateMountain();
    }

    public void GenerateMountain()
    {
        EnsureValidMaterials();

        if (transform.parent != null && transform.parent.GetComponent<ArenaGenerator>() == null)
        {
            if (transform.localPosition != Vector3.zero) transform.localPosition = Vector3.zero;
            if (transform.localRotation != Quaternion.identity) transform.localRotation = Quaternion.identity;
        }

        Mesh mesh = new Mesh();
        mesh.name = isCornerTile ? "ProceduralCornerMountain" : "ProceduralEdgeMountain";

        int gridSteps = 36;
        float halfSize = tileSize * 0.5f;
        float tileWorldY = transform.position.y;

        float leftY = (leftNeighborWorldY < 0f) ? tileWorldY : leftNeighborWorldY;
        float rightY = (rightNeighborWorldY < 0f) ? tileWorldY : rightNeighborWorldY;

        Vector3[,] gridVerts = new Vector3[gridSteps + 1, gridSteps + 1];
        float[,] snowDeltaGrid = new float[gridSteps + 1, gridSteps + 1];

        for (int zIndex = 0; zIndex <= gridSteps; zIndex++)
        {
            float localZ = GetUnifiedGridCoord(zIndex, halfSize);

            for (int xIndex = 0; xIndex <= gridSteps; xIndex++)
            {
                float localX = GetUnifiedGridCoord(xIndex, halfSize);
                float localHeight = CalculateMountainHeight(localX, localZ, halfSize, tileWorldY, leftY, rightY);
                Vector3 localPt = new Vector3(localX, localHeight, localZ);
                gridVerts[xIndex, zIndex] = localPt;

                Vector3 wPos = transform.TransformPoint(localPt);
                float snowLineY = GetSmoothOvalSnowHeight(wPos);
                snowDeltaGrid[xIndex, zIndex] = wPos.y - snowLineY;
            }
        }

        List<Vector3> verts = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> rockTris = new List<int>();
        List<int> snowTris = new List<int>();

        for (int z = 0; z < gridSteps; z++)
        {
            for (int x = 0; x < gridSteps; x++)
            {
                Vector3 v00 = gridVerts[x, z];
                Vector3 v10 = gridVerts[x + 1, z];
                Vector3 v01 = gridVerts[x, z + 1];
                Vector3 v11 = gridVerts[x + 1, z + 1];

                if (v00.y <= 0.02f && v10.y <= 0.02f && v01.y <= 0.02f && v11.y <= 0.02f)
                    continue;

                float d00 = snowDeltaGrid[x, z];
                float d10 = snowDeltaGrid[x + 1, z];
                float d01 = snowDeltaGrid[x, z + 1];
                float d11 = snowDeltaGrid[x + 1, z + 1];

                AddClippedSnowRockTriangle(verts, uvs, rockTris, snowTris, v00, v01, v10, d00, d01, d10);
                AddClippedSnowRockTriangle(verts, uvs, rockTris, snowTris, v10, v01, v11, d10, d01, d11);
            }
        }

        float skirtBottomY = -tileWorldY - 2f;
        for (int i = 0; i < gridSteps; i++)
        {
            Vector3 n0 = gridVerts[i, gridSteps];
            Vector3 n1 = gridVerts[i + 1, gridSteps];
            AddFlatQuad(verts, uvs, rockTris,
                new Vector3(n1.x, skirtBottomY, n1.z), n1, n0, new Vector3(n0.x, skirtBottomY, n0.z));

            if (isCornerTile)
            {
                Vector3 e0 = gridVerts[gridSteps, i];
                Vector3 e1 = gridVerts[gridSteps, i + 1];
                AddFlatQuad(verts, uvs, rockTris,
                    new Vector3(e0.x, skirtBottomY, e0.z), e0, e1, new Vector3(e1.x, skirtBottomY, e1.z));
            }
        }

        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);

        MeshRenderer mr = GetComponent<MeshRenderer>();
        if (rockMaterial != null && snowMaterial != null)
        {
            mesh.subMeshCount = 2;
            mesh.SetTriangles(rockTris, 0);
            mesh.SetTriangles(snowTris, 1);
            mr.sharedMaterials = new Material[] { rockMaterial, snowMaterial };
        }
        else
        {
            rockTris.AddRange(snowTris);
            mesh.subMeshCount = 1;
            mesh.SetTriangles(rockTris, 0);
            if (rockMaterial != null) mr.sharedMaterial = rockMaterial;
            else if (snowMaterial != null) mr.sharedMaterial = snowMaterial;
        }

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = mesh;
        GetComponent<MeshCollider>().sharedMesh = mesh;
    }

    private float GetSmoothOvalSnowHeight(Vector3 worldPos)
    {
        float along = worldPos.x + worldPos.z;
        float warp = (Mathf.PerlinNoise((worldPos.x + 300f) * 0.03f, (worldPos.z + 300f) * 0.03f) - 0.5f) * 14f;
        float pos = along + warp;

        float segmentSize = 22f;
        float segPos = pos / segmentSize;
        int segIndex = Mathf.FloorToInt(segPos);
        float localT = segPos - segIndex;

        float maskCurr = GetSegmentSpawnWeight(segIndex, snowLobeChance);
        float maskNext = GetSegmentSpawnWeight(segIndex + 1, snowLobeChance);
        float spawnMask = Mathf.Lerp(maskCurr, maskNext, Mathf.SmoothStep(0f, 1f, localT));

        float n1 = Mathf.PerlinNoise(pos * 0.055f + 113.7f, 42.1f);
        float n2 = Mathf.PerlinNoise(pos * 0.11f + 541.2f, 89.3f);

        float centered1 = Mathf.Clamp((n1 - 0.48f) * 2.8f, -1f, 1f);
        float centered2 = Mathf.Clamp((n2 - 0.48f) * 2.5f, -1f, 1f);

        float oval1 = Mathf.Sign(centered1) * Mathf.SmoothStep(0f, 1f, Mathf.Abs(centered1));
        float oval2 = Mathf.Sign(centered2) * Mathf.SmoothStep(0f, 1f, Mathf.Abs(centered2));

        float amp = (snowWaveAmplitude > 1f) ? snowWaveAmplitude : 7.5f;
        float combinedOval = (oval1 * 0.75f + oval2 * 0.25f) * amp * spawnMask;

        float gentleBase = (Mathf.PerlinNoise(pos * 0.018f + 900f, 15.5f) - 0.5f) * 2.2f;

        return snowStartHeight + gentleBase + combinedOval;
    }

    private float GetSegmentSpawnWeight(int index, float chance)
    {
        float hash = Mathf.Sin(index * 127.1f + 311.7f) * 43758.5453f;
        float rand01 = hash - Mathf.Floor(hash);
        return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((chance - rand01 + 0.1f) / 0.2f));
    }

    private void AddClippedSnowRockTriangle(
        List<Vector3> verts, List<Vector2> uvs, List<int> rockTris, List<int> snowTris,
        Vector3 a, Vector3 b, Vector3 c, float dA, float dB, float dC)
    {
        bool sA = dA >= 0f;
        bool sB = dB >= 0f;
        bool sC = dC >= 0f;

        if (sA && sB && sC)
        {
            AddFlatTriangle(verts, uvs, snowTris, a, b, c);
            return;
        }

        if (!sA && !sB && !sC)
        {
            AddFlatTriangle(verts, uvs, rockTris, a, b, c);
            return;
        }

        if (sA != sB && sA != sC)
        {
            SplitTriangleAtSnowLine(verts, uvs, rockTris, snowTris, a, b, c, dA, dB, dC, sA);
        }
        else if (sB != sA && sB != sC)
        {
            SplitTriangleAtSnowLine(verts, uvs, rockTris, snowTris, b, c, a, dB, dC, dA, sB);
        }
        else
        {
            SplitTriangleAtSnowLine(verts, uvs, rockTris, snowTris, c, a, b, dC, dA, dB, sC);
        }
    }

    private void SplitTriangleAtSnowLine(
        List<Vector3> verts, List<Vector2> uvs, List<int> rockTris, List<int> snowTris,
        Vector3 alone, Vector3 other1, Vector3 other2,
        float dAlone, float dOther1, float dOther2, bool aloneIsSnow)
    {
        float t1 = Mathf.Clamp01(dAlone / (dAlone - dOther1));
        float t2 = Mathf.Clamp01(dAlone / (dAlone - dOther2));

        Vector3 cut1 = Vector3.Lerp(alone, other1, t1);
        Vector3 cut2 = Vector3.Lerp(alone, other2, t2);

        List<int> aloneList = aloneIsSnow ? snowTris : rockTris;
        List<int> otherList = aloneIsSnow ? rockTris : snowTris;

        AddFlatTriangle(verts, uvs, aloneList, alone, cut1, cut2);
        AddFlatTriangle(verts, uvs, otherList, cut1, other1, other2);
        AddFlatTriangle(verts, uvs, otherList, cut1, other2, cut2);
    }

    private float GetUnifiedGridCoord(int index, float halfSize)
    {
        float actualSlopeLen = Mathf.Min(frontSlopeLength, 3.5f);
        float frontZ = mountainStartOffset - actualSlopeLen;

        if (index <= 4)
        {
            return Mathf.Lerp(-halfSize, frontZ, index / 4f);
        }
        else if (index <= 8)
        {
            return Mathf.Lerp(frontZ, mountainStartOffset, (index - 4) / 4f);
        }
        else
        {
            return Mathf.Lerp(mountainStartOffset, halfSize, (index - 8) / 16f);
        }
    }

    private float CalculateMountainHeight(float localX, float localZ, float halfSize, float tileWorldY, float leftY, float rightY)
    {
        float actualSlopeLen = Mathf.Min(frontSlopeLength, 3.5f);
        float frontZ = mountainStartOffset - actualSlopeLen;
        float sideBlendWidth = 7.5f;

        float tNorth = Mathf.Clamp01((localZ - mountainStartOffset) / (halfSize - mountainStartOffset));
        float tProfile = tNorth;

        float tApron = Mathf.Clamp01(Mathf.InverseLerp(frontZ, mountainStartOffset, localZ));

        if (isCornerTile)
        {
            float tEast = Mathf.Clamp01((localX - mountainStartOffset) / (halfSize - mountainStartOffset));
            tProfile = 1f - (1f - tNorth) * (1f - tEast);

            float tApronEast = Mathf.Clamp01(Mathf.InverseLerp(frontZ, mountainStartOffset, localX));
            tApron = 1f - (1f - tApron) * (1f - tApronEast);
        }

        float sharedBaseWorldY = tileWorldY;

        if (!isCornerTile)
        {
            if (localX < -halfSize + sideBlendWidth)
            {
                float seamWorldY = Mathf.Max(tileWorldY, leftY);
                float tSide = Mathf.InverseLerp(-halfSize, -halfSize + sideBlendWidth, localX);
                sharedBaseWorldY = Mathf.Lerp(seamWorldY, tileWorldY, Mathf.SmoothStep(0f, 1f, tSide));
            }
            else if (localX > halfSize - sideBlendWidth)
            {
                float seamWorldY = Mathf.Max(tileWorldY, rightY);
                float tSide = Mathf.InverseLerp(halfSize, halfSize - sideBlendWidth, localX);
                sharedBaseWorldY = Mathf.Lerp(seamWorldY, tileWorldY, Mathf.SmoothStep(0f, 1f, tSide));
            }
        }
        else
        {
            float leftBlend = tileWorldY;
            if (localX < -halfSize + sideBlendWidth)
            {
                float seamLeft = Mathf.Max(tileWorldY, leftY);
                float tSideL = Mathf.InverseLerp(-halfSize, -halfSize + sideBlendWidth, localX);
                leftBlend = Mathf.Lerp(seamLeft, tileWorldY, Mathf.SmoothStep(0f, 1f, tSideL));
            }

            float rightBlend = tileWorldY;
            if (localZ < -halfSize + sideBlendWidth)
            {
                float seamRight = Mathf.Max(tileWorldY, rightY);
                float tSideR = Mathf.InverseLerp(-halfSize, -halfSize + sideBlendWidth, localZ);
                rightBlend = Mathf.Lerp(seamRight, tileWorldY, Mathf.SmoothStep(0f, 1f, tSideR));
            }

            sharedBaseWorldY = Mathf.Max(leftBlend, rightBlend);
        }

        Vector3 worldPos = transform.TransformPoint(new Vector3(localX, 0f, localZ));
        float wx = Mathf.Round(worldPos.x * 20f) * 0.05f;
        float wz = Mathf.Round(worldPos.z * 20f) * 0.05f;

        float nx = (wx + 500f) * noiseScale;
        float nz = (wz + 500f) * noiseScale;

        float n1 = Mathf.PerlinNoise(nx, nz);
        float ridge1 = 1f - Mathf.Abs(n1 * 2f - 1f);
        ridge1 = Mathf.Lerp(0.4f, 1f, ridge1);

        float n2 = Mathf.PerlinNoise(nx * 2.2f + 31.7f, nz * 2.2f + 19.3f);
        float ridge2 = 1f - Mathf.Abs(n2 * 2f - 1f);

        float combinedNoise = Mathf.Clamp01(ridge1 * 0.75f + ridge2 * 0.25f);
        float targetWorldPeak = Mathf.Lerp(minPeakHeight, maxPeakHeight, combinedNoise);

        float smoothApron = Mathf.SmoothStep(0f, 1f, tApron);
        float apronWorldY = Mathf.Lerp(tileWorldY - 0.2f, sharedBaseWorldY - 0.05f, smoothApron);

        if (tProfile <= 0.0001f)
        {
            return apronWorldY - tileWorldY;
        }

        float slopeCurve = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tProfile / 0.75f));
        float outerTaper = (tProfile > 0.92f) ? Mathf.Lerp(1f, 0.85f, (tProfile - 0.92f) / 0.08f) : 1f;

        float worldHeightAtPoint = Mathf.Lerp(apronWorldY, targetWorldPeak, slopeCurve * outerTaper);
        return worldHeightAtPoint - tileWorldY;
    }

    private void SetupInvisibleBarrier()
    {
        if (!Application.isPlaying || !gameObject.scene.IsValid()) return;

        Transform oldBarrier = transform.Find("BoundaryBarrier");
        if (oldBarrier != null) Destroy(oldBarrier.gameObject);

        GameObject barrierRoot = new GameObject("BoundaryBarrier");
        barrierRoot.transform.SetParent(transform, false);

        float halfsize = tileSize * 0.5f;
        float wallZ = Mathf.Min(halfsize - 1f, mountainStartOffset + barrierPushBack);

        BoxCollider northWall = barrierRoot.AddComponent<BoxCollider>();
        northWall.center = new Vector3(0f, barrierHeight * 0.5f, wallZ);
        northWall.size = new Vector3(tileSize, barrierHeight, 2f);

        if (isCornerTile)
        {
            BoxCollider eastWall = barrierRoot.AddComponent<BoxCollider>();
            eastWall.center = new Vector3(wallZ, barrierHeight * 0.5f, 0f);
            eastWall.size = new Vector3(2f, barrierHeight, tileSize);
        }
    }

    private void AddFlatTriangle(List<Vector3> verts, List<Vector2> uvs, List<int> tris, Vector3 a, Vector3 b, Vector3 c)
    {
        int s = verts.Count;
        verts.Add(a); verts.Add(b); verts.Add(c);

        Vector3 wA = transform.TransformPoint(a);
        Vector3 wB = transform.TransformPoint(b);
        Vector3 wC = transform.TransformPoint(c);

        float uvScale = 0.025f;
        uvs.Add(new Vector2((wA.x + wA.z) * uvScale, wA.y * uvScale));
        uvs.Add(new Vector2((wB.x + wB.z) * uvScale, wB.y * uvScale));
        uvs.Add(new Vector2((wC.x + wC.z) * uvScale, wC.y * uvScale));

        tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
    }

    private void AddFlatQuad(List<Vector3> verts, List<Vector2> uvs, List<int> tris, Vector3 bl, Vector3 tl, Vector3 tr, Vector3 br)
    {
        AddFlatTriangle(verts, uvs, tris, bl, tl, tr);
        AddFlatTriangle(verts, uvs, tris, bl, tr, br);
    }
}