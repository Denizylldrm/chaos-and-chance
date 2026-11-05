using UnityEngine;
using System.Collections.Generic;
using System.CodeDom.Compiler;
using Mono.Cecil.Cil;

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

    [Header("Kaya ve zirve detaylarý")]
    [Range(8, 40)]
    [SerializeField] private int resolution = 20;
    [SerializeField] private float noiseScale = 0.035f;
    [Tooltip("Açýk olduðunda kayalýk/ köþeli dað görünümü verir, kapalýysa yumuþak tepe yapar")]
    [SerializeField] private bool rockyFacetedLook = true;

    private void OnValidate()
    {
        GenerateMountain();

    }

    private void Start()
    {
        GenerateMountain();
    }

    public void GenerateMountain()
    {
        if (transform.localPosition != Vector3.zero) transform.localPosition = Vector3.zero;
        if (transform.localScale != Vector3.one) transform.localScale = Vector3.one;

        Mesh mesh = new Mesh();
        mesh.name = isCornerTile ? "ProceduralCornerMountain" : "ProceduralEdgeMountain";

        int res = Mathf.Max(4, resolution);
        float halfSize = tileSize * 0.5f;

        Vector3[,] gridVerts = new Vector3[res + 1, res + 1];

        for(int zIndex = 0; zIndex <= res; zIndex++)
        {
            float tz = (float)zIndex / res;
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
        List<int> tris = new List<int>();

        for(int z = 0; z< res; z++)
        {
            for(int x = 0; x < res; x++)
            {
                Vector3 v00 = gridVerts[x, z];
                Vector3 v10 = gridVerts[x + 1, z];
                Vector3 v01 = gridVerts[x, z + 1];
                Vector3 v11 = gridVerts[x + 1, z + 1];

                if (v00.y <= 0.01f && v10.y <= 0.01f && v01.y <= 0.01f && v11.y <= 0.01f)
                    continue;
                if (rockyFacetedLook)
                {
                    AddFlatTriangle(verts, uvs, tris, v00, v01, v10);
                    AddFlatTriangle(verts, uvs, tris, v10, v01, v11);
                }
                else
                {
                    int startIdx = verts.Count;
                    verts.Add(v00); verts.Add(v01); verts.Add(v10); verts.Add(v11);
                    uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(0, 1));
                    uvs.Add(new Vector2(1, 0)); uvs.Add(new Vector2(1, 1));

                    tris.Add(startIdx + 0); tris.Add(startIdx + 1); tris.Add(startIdx + 2);
                    tris.Add(startIdx + 2); tris.Add(startIdx + 1); tris.Add(startIdx + 3);
                }
                
            }
        }

        for(int i = 0; i< res; i++)
        {

            Vector3 n0 = gridVerts[i, res];
            Vector3 n1 = gridVerts[i + 1, res];
            AddFlatQuad(verts, uvs, tris,
                new Vector3(n1.x, 0f, n1.z), n1, n0, new Vector3(n0.x, 0f, n0.z));

            if(isCornerTile)
            {
                Vector3 e0 = gridVerts[res, i];
                Vector3 e1 = gridVerts[res, i + 1];
                AddFlatQuad(verts, uvs, tris,
                    new Vector3(e0.x, 0f, e0.z), e0, e1, new Vector3(e1.x, 0f, e1.z));
            }
        }

        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = mesh;
        GetComponent<MeshCollider>().sharedMesh = mesh;
    }

    private float CalculateMountainHeight(float localX, float localZ, float halfSize)
    {
        float tNorth = Mathf.Clamp01((localZ - mountainStartOffset) / (halfSize - mountainStartOffset));

        float tProfile = tNorth;

        if(isCornerTile)
        {
            float tEast = Mathf.Clamp01((localX - mountainStartOffset) / (halfSize - mountainStartOffset));
            tProfile = 1f - (1f - tNorth) * (1f - tEast);
        }

        if (tProfile <= 0.001f) return 0f;

        Vector3 worldPos = transform.TransformPoint(new Vector3(localX, 0f, localZ));
        float wx = (worldPos.x + 500f) * noiseScale;
        float wz = (worldPos.z + 500f) * noiseScale;

        float n1 = Mathf.PerlinNoise(wx, wz);
        float ridge1 = 1f - Mathf.Abs(n1 * 2f - 1f);
        ridge1 *= ridge1;

        float n2 = Mathf.PerlinNoise(wx * 2.4f + 31.7f, wz * 2.4f + 19.3f);
        float ridge2 = 1f - Mathf.Abs(n2 * 2f - 1f);

        float combinedNoise = Mathf.Clamp01(ridge1 * 0.7f + ridge2 * 0.3f);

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
