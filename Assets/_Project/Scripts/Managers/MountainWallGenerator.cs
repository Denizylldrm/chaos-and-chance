using Mono.Cecil.Cil;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using Unity.VisualScripting;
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
    [SerializeField] private float minPeakHeight = 16f;
    [SerializeField] private float maxPeakHeight = 34f;

    [Header("kar ve kayalýk ayarlarý")]
    [Tooltip("Bu yükseliðin üzerinde otomatik olarak 2.materyal (kar) oluþur")]
    [SerializeField] private float snowStartHeight = 12f;
    [SerializeField] private Material rockMaterial;
    [SerializeField] private Material snowMaterial;

    [Header("Kaya ve zirve detaylarý")]
    [Range(8, 40)]
    [SerializeField] private int resolution = 20;
    [SerializeField] private float noiseScale = 0.035f;
    [Tooltip("Açýk olduðunda kayalýk/ köþeli dað görünümü verir, kapalýysa yumuþak tepe yapar")]
    [SerializeField] private bool rockyFacetedLook = true;

    [Header("harita dýþý kaçýþ engelleyici(sýnýr duvarý")]
    [Tooltip("oyuncu kaç kez zýpalarsa zýplasýn daðýn arkasýna geçmesini önleyen görünmez duvar yüksekliði")]
    [SerializeField] private float barrierHeight = 500f;
    [Tooltip("duvarýn eteðinden kaç metre içeride duracaðý( oyuncu eteðe deðip kayabilsin diye hafif içeride")]
    [SerializeField] private float barrierPushBack = 6f;


    private void OnValidate()
    {
        GenerateMountain();

    }

    private void Start()
    {
        GenerateMountain();
        SetupInvisibleBarrier();
    }

    public void GenerateMountain()
    {
        // eski duvar küpünden kalan scale varsa sýfýrla
        if (transform.localPosition != Vector3.zero) transform.localPosition = Vector3.zero;
        if (transform.localScale != Vector3.one) transform.localScale = Vector3.one;

        Mesh mesh = new Mesh();
        mesh.name = isCornerTile ? "ProceduralCornerMountain" : "ProceduralEdgeMountain";

        int res = Mathf.Max(4, resolution);
        float halfSize = tileSize * 0.5f;
        //1. zirve noktalarýný hesaplama
        Vector3[,] gridVerts = new Vector3[res + 1, res + 1];

        for(int zIndex = 0; zIndex <= res; zIndex++)
        {
            float tz = (float)zIndex / res;
            //köþe karosuysa tüm alaný kapla, kenar karosuysa sadece daðýn olduðu þeridi üret
            float localZ = isCornerTile
                ? Mathf.Lerp(-halfSize, halfSize, tz)
                : Mathf.Lerp(mountainStartOffset, halfSize, tz);
            for(int xIndex = 0; xIndex <= res; xIndex++)
            {
                float tx = (float)xIndex / res;
                float localX = Mathf.Lerp(-halfSize, halfSize, tx);

                float height = CalculateMountainHeight(localX, localZ, halfSize);
                gridVerts[xIndex, zIndex] = new Vector3(localX, height, localZ);
            }
        }

        List<Vector3> verts = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> rockTris = new List<int>(); //alt materyal 0: kaya
        List<int> snowTris = new List<int>(); //alt materyal 1; kar
        //2. üst dað yüzeyini oluþtur
        for(int z = 0; z< res; z++)
        {
            for(int x = 0; x < res; x++)
            {
                Vector3 v00 = gridVerts[x, z];
                Vector3 v10 = gridVerts[x + 1, z];
                Vector3 v01 = gridVerts[x, z + 1];
                Vector3 v11 = gridVerts[x + 1, z + 1];
                //düz zemin kýsmýna gereksiz üçgen üretmesin
                if (v00.y <= 0.01f && v10.y <= 0.01f && v01.y <= 0.01f && v11.y <= 0.01f)
                    continue;
                //üçgenlerin ortalama yüksekliðini bul ( kar sýnýrýný geçtiyse kar listesine ekle)
                float avgHeight1 = (v00.y + v01.y + v10.y) / 3f;
                float avgHeight2 = (v10.y + v01.y + v11.y) / 3f;
                //kar sýnýrý geçiþini doðal yapmak için hafif perlin dalgalanmalarý eklendi
                float snowLineVariation = (Mathf.PerlinNoise(v00.x * 0.15f, v00.z * 0.15f) - 0.5f) * 3.5f;
                float effectiveSnowHeight = snowStartHeight + snowLineVariation;

                List<int> targetList1 = (avgHeight1 >= effectiveSnowHeight) ? snowTris : rockTris;
                List<int> targetList2 = (avgHeight2 >= effectiveSnowHeight) ? snowTris : rockTris;
                
                    AddFlatTriangle(verts, uvs, targetList1, v00, v01, v10);
                    AddFlatTriangle(verts, uvs, targetList2, v10, v01, v11);
                
                
            }
        }
        //3. arka ve yan dýþ kapaklar. Dýþarýdan bakýldýðýnda daðýn arkasý boþ kalmasýn
        for(int i = 0; i< res; i++)
        {
            //kuzey arka duvar kapaðý
            Vector3 n0 = gridVerts[i, res];
            Vector3 n1 = gridVerts[i + 1, res];
            AddFlatQuad(verts, uvs, rockTris,
                new Vector3(n1.x, 0f, n1.z), n1, n0, new Vector3(n0.x, 0f, n0.z));
            // köþe karoysa doðu arka duvar kapaðýný kapa
            if(isCornerTile)
            {
                Vector3 e0 = gridVerts[res, i];
                Vector3 e1 = gridVerts[res, i + 1];
                AddFlatQuad(verts, uvs, rockTris,
                    new Vector3(e0.x, 0f, e0.z), e0, e1, new Vector3(e1.x, 0f, e1.z));
            }
        }

        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        //eðer kar materyali atanmþsa 2 submesh(kaya+kar) yap, atanmamýþsa tek parça birleþtir
        MeshRenderer mr = GetComponent<MeshRenderer>();
        if(rockMaterial != null && snowMaterial != null)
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

    private void SetupInvisibleBarrier()
    {
        if (!Application.isPlaying) return;

        Transform oldBarrier = transform.Find("BoundaryBarrier");
        if (oldBarrier != null) Destroy(oldBarrier.gameObject);

        GameObject barrierRoot = new GameObject("BoundaryBarrier");
        barrierRoot.transform.SetParent(transform, false);

        float halfsize = tileSize * 0.5f;
        float wallZ = Mathf.Min(halfsize - 1f, mountainStartOffset + barrierPushBack);
        //kuzey sýnýr duvarý
        BoxCollider northWall = barrierRoot.AddComponent<BoxCollider>();
        northWall.center = new Vector3(0f, barrierHeight * 0.5f, wallZ);
        northWall.size = new Vector3(tileSize, barrierHeight, 2f);
        if(isCornerTile)
        {
            BoxCollider eastWall = barrierRoot.AddComponent<BoxCollider>();
            eastWall.center = new Vector3(wallZ, barrierHeight * 0.5f, 0f);
            eastWall.size = new Vector3(2f, barrierHeight, tileSize);
        }
    }
    private float CalculateMountainHeight(float localX, float localZ, float halfSize)
    {
        // kuzey kenarýna yakýnlýk oraný(0 = dað eteði, 1= harita dýþ sýnýrý)
        float tNorth = Mathf.Clamp01((localZ - mountainStartOffset) / (halfSize - mountainStartOffset));

        float tProfile = tNorth;
        // köþeyse doðu kenarýyla L þeklinde kesintisiz birleþtir
        if(isCornerTile)
        {
            float tEast = Mathf.Clamp01((localX - mountainStartOffset) / (halfSize - mountainStartOffset));
            tProfile = 1f - (1f - tNorth) * (1f - tEast);
        }

        if (tProfile <= 0.001f) return 0f;
        // dünya koordinatýný al yan yana gelenlerin zirveleri milimetrik örtüþsün
        Vector3 worldPos = transform.TransformPoint(new Vector3(localX, 0f, localZ));
        float wx = (worldPos.x + 500f) * noiseScale;
        float wz = (worldPos.z + 500f) * noiseScale;
        //1. katman keskin dað sýrtlarý
        float n1 = Mathf.PerlinNoise(wx, wz);
        float ridge1 = 1f - Mathf.Abs(n1 * 2f - 1f);
        ridge1 *= ridge1;
        //2.katman ikincil kaya detaylarý
        float n2 = Mathf.PerlinNoise(wx * 2.4f + 31.7f, wz * 2.4f + 19.3f);
        float ridge2 = 1f - Mathf.Abs(n2 * 2f - 1f);

        float combinedNoise = Mathf.Clamp01(ridge1 * 0.7f + ridge2 * 0.3f);
        //eteklerden zirveye doðru yumuþak yükseliþ en dýþ sýnýrda hafif alçalýþ
        float slopeCurve = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tProfile / 0.85f));
        float outerTaper = (tProfile > 0.92f) ? Mathf.Lerp(1f, 0.75f, (tProfile - 0.92f) / 0.08f) : 1f;

        float targetPeak = Mathf.Lerp(minPeakHeight, maxPeakHeight, combinedNoise);
        return slopeCurve * outerTaper * targetPeak;
    }

     private void AddFlatTriangle(List<Vector3> verts, List<Vector2> uvs, List<int> tris, Vector3 a, Vector3 b, Vector3 c)
    {
        int s = verts.Count;
        verts.Add(a); verts.Add(b); verts.Add(c);
        uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(0, 1)); uvs.Add(new Vector2(1, 0));
        tris.Add(s); tris.Add(s+1); tris.Add(s+2);
    }

    private void AddFlatQuad(List<Vector3> verts, List<Vector2> uvs, List<int> tris, Vector3 bl, Vector3 tl, Vector3 tr, Vector3 br)
    {
        AddFlatTriangle(verts, uvs, tris, bl, tl, tr);
        AddFlatTriangle(verts, uvs, tris, bl, tr, br);

    }

}
