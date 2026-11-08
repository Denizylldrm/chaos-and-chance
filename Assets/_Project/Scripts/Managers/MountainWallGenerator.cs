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
    [SerializeField] private float snowStartHeight = 18f;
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

    private void OnValidate()
    {
        GenerateMountain();
    }

    private void Start()
    {
        GenerateMountain();
        SetupInvisibleBarrier();
    }

    public void SetNeighborBaseHeights(float leftY, float rightY)
    {
        leftNeighborWorldY = leftY;
        rightNeighborWorldY = rightY;
        GenerateMountain();
    }

    public void GenerateMountain()
    {
        if (transform.localPosition != Vector3.zero) transform.localPosition = Vector3.zero;
        if (transform.localRotation != Quaternion.identity) transform.localRotation = Quaternion.identity;
        if (transform.localScale != Vector3.one) transform.localScale = Vector3.one;

        Mesh mesh = new Mesh();
        mesh.name = isCornerTile ? "ProceduralCornerMountain" : "ProceduralEdgeMountain";

        // Hem Köþe hem Kenar karolarýnda BÝREBÝR AYNI 24x24 simetrik ýzgara kullanýlýr!
        // Böylece köþe ve kenar birleþtiðinde her bir üçgen köþesi (vertex) milimetrik olarak üst üste oturur.
        int gridSteps = 24;
        float halfSize = tileSize * 0.5f;
        float tileWorldY = transform.position.y;

        float leftY = (leftNeighborWorldY < 0f) ? tileWorldY : leftNeighborWorldY;
        float rightY = (rightNeighborWorldY < 0f) ? tileWorldY : rightNeighborWorldY;

        Vector3[,] gridVerts = new Vector3[gridSteps + 1, gridSteps + 1];

        for (int zIndex = 0; zIndex <= gridSteps; zIndex++)
        {
            float localZ = GetUnifiedGridCoord(zIndex, halfSize);

            for (int xIndex = 0; xIndex <= gridSteps; xIndex++)
            {
                float localX = GetUnifiedGridCoord(xIndex, halfSize);
                float localHeight = CalculateMountainHeight(localX, localZ, halfSize, tileWorldY, leftY, rightY);
                gridVerts[xIndex, zIndex] = new Vector3(localX, localHeight, localZ);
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

                // Düz zeminin altýnda kalan üçgenleri çizme
                if (v00.y <= 0.02f && v10.y <= 0.02f && v01.y <= 0.02f && v11.y <= 0.02f)
                    continue;

                float worldAvgHeight1 = tileWorldY + ((v00.y + v01.y + v10.y) / 3f);
                float worldAvgHeight2 = tileWorldY + ((v10.y + v01.y + v11.y) / 3f);

                Vector3 wPos = transform.TransformPoint(v00);
                float snowLineVariation = (Mathf.PerlinNoise((wPos.x + 500f) * 0.12f, (wPos.z + 500f) * 0.12f) - 0.5f) * 3f;
                float effectiveSnowHeight = snowStartHeight + snowLineVariation;

                List<int> targetList1 = (worldAvgHeight1 >= effectiveSnowHeight) ? snowTris : rockTris;
                List<int> targetList2 = (worldAvgHeight2 >= effectiveSnowHeight) ? snowTris : rockTris;

                AddFlatTriangle(verts, uvs, targetList1, v00, v01, v10);
                AddFlatTriangle(verts, uvs, targetList2, v10, v01, v11);
            }
        }

        // Arka Dýþ Kapaklar ve Yan Birleþim Etekleri (Yarým milimetre bile ýþýk sýzmasýný önleyen iç etek)
        float skirtBottomY = -tileWorldY - 2f;
        for (int i = 0; i < gridSteps; i++)
        {
            // Kuzey (+Z) Arka Duvar
            Vector3 n0 = gridVerts[i, gridSteps];
            Vector3 n1 = gridVerts[i + 1, gridSteps];
            AddFlatQuad(verts, uvs, rockTris,
                new Vector3(n1.x, skirtBottomY, n1.z), n1, n0, new Vector3(n0.x, skirtBottomY, n0.z));

            if (isCornerTile)
            {
                // Doðu (+X) Arka Duvar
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
        }

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = mesh;
        GetComponent<MeshCollider>().sharedMesh = mesh;
    }

    // HEM X HEM Z EKSENÝNDE, HEM KENAR HEM KÖÞE KAROLARINDA %100 AYNI NOKTALARI ÜRETÝR!
    // 0..4   -> -20m ile -5.5m arasý (Düz zemin)
    // 4..8   -> -5.5m ile -2m arasý (3.5m'lik Eðimli Ön Yamaç)
    // 8..24  -> -2m ile +20m arasý (16 dilimlik Ana Dað Gövdesi)
    private float GetUnifiedGridCoord(int index, float halfSize)
    {
        float actualSlopeLen = Mathf.Min(frontSlopeLength, 3.5f);
        float frontZ = mountainStartOffset - actualSlopeLen; // -5.5m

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
        float frontZ = mountainStartOffset - actualSlopeLen; // -5.5m
        float sideBlendWidth = 7.5f;

        // 1. Ana Dað Profili:
        // Köþe karosu Sol sýnýrda (localX == -20) tEast = 0 olduðu için tProfile = tNorth olur (Kenar karosuyla %100 EÞÝT!)
        // Köþe karosu Güney sýnýrda (localZ == -20) tNorth = 0 olduðu için tProfile = tEast olur (Diðer Kenar karosuyla %100 EÞÝT!)
        float tNorth = Mathf.Clamp01((localZ - mountainStartOffset) / (halfSize - mountainStartOffset));
        float tProfile = tNorth;

        // 2. Ön Yamaç (Apron) Profili:
        float tApron = Mathf.Clamp01(Mathf.InverseLerp(frontZ, mountainStartOffset, localZ));

        if (isCornerTile)
        {
            float tEast = Mathf.Clamp01((localX - mountainStartOffset) / (halfSize - mountainStartOffset));
            tProfile = 1f - (1f - tNorth) * (1f - tEast);

            float tApronEast = Mathf.Clamp01(Mathf.InverseLerp(frontZ, mountainStartOffset, localX));
            tApron = 1f - (1f - tApron) * (1f - tApronEast);
        }

        // 3. Komþu Karolarla Ortak Yamaç Yüksekliði (sharedBaseWorldY)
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

        // Dünya Koordinatlý Perlin Gürültüsü (Sýnýr çizgisinde iki karonun ayný deðeri okumasý için yuvarlatýlmýþ)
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

        // Tek Birleþik Yükseklik Denklemi:
        // Ön Yamaç (tApron: 0 -> 1) zeminden (-0.2m) sharedBaseWorldY yüksekliðine çýkar.
        // Ana Dað (tProfile: 0 -> 1) sharedBaseWorldY yüksekliðinden targetWorldPeak zirvesine çýkar!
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
        uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(0, 1)); uvs.Add(new Vector2(1, 0));
        tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
    }

    private void AddFlatQuad(List<Vector3> verts, List<Vector2> uvs, List<int> tris, Vector3 bl, Vector3 tl, Vector3 tr, Vector3 br)
    {
        AddFlatTriangle(verts, uvs, tris, bl, tl, tr);
        AddFlatTriangle(verts, uvs, tris, bl, tr, br);
    }
}