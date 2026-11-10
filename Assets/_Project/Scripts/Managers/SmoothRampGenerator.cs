using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
public class SmoothRampGenerator : MonoBehaviour
{
    [Header("Rampa Ölçüleri (Karo Sistemiyle Uyumlu)")]
    [SerializeField] private float width = 40f;
    [SerializeField] private float length = 40f;
    [SerializeField] private float height = 4f;
    [SerializeField] private float baseThickness = 1f;

    [Header("Yumuþaklýk (Ovalleþtirme) Ayarý")]
    [Range(8, 64)]
    [SerializeField] private int smoothnessSegments = 32;

    private void OnValidate()
    {
        GenerateSmoothRamp();
    }

    private void Awake()
    {
        GenerateSmoothRamp();
    }

    public void GenerateSmoothRamp()
    {
        Mesh mesh = new Mesh();
        mesh.name = "SmoothTerrainRamp";

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();

        List<int> topTris = new List<int>();  // Submesh 0: Üst Yürüme Yüzeyi (Zemin Materyali)
        List<int> sideTris = new List<int>(); // Submesh 1: Yan ve Arka Duvarlar (Kaya Support Materyali)

        float halfW = width * 0.5f;
        float halfL = length * 0.5f;
        float bottomY = -baseThickness;

        // 1. ÜST KAVÝSLÝ YÜZEY
        for (int i = 0; i <= smoothnessSegments; i++)
        {
            float t = (float)i / smoothnessSegments;
            float z = Mathf.Lerp(-halfL, halfL, t);
            float y = Mathf.SmoothStep(0f, height, t);

            float dy_dt = 6f * height * t * (1f - t);
            float dy_dz = dy_dt / length;
            Vector3 smoothNormal = new Vector3(0f, 1f, -dy_dz).normalized;

            verts.Add(new Vector3(-halfW, y, z));
            verts.Add(new Vector3(halfW, y, z));
            normals.Add(smoothNormal);
            normals.Add(smoothNormal);
            uvs.Add(new Vector2(0f, t));
            uvs.Add(new Vector2(1f, t));
        }

        for (int i = 0; i < smoothnessSegments; i++)
        {
            int r0 = i * 2;
            int r1 = (i + 1) * 2;
            topTris.Add(r0); topTris.Add(r1); topTris.Add(r0 + 1);
            topTris.Add(r0 + 1); topTris.Add(r1); topTris.Add(r1 + 1);
        }

        // 2. SOL VE SAÐ YAN DUVARLAR (Sünmeyi önlemek için kesintisiz UV ile Submesh 1'e eklenir)
        for (int i = 0; i < smoothnessSegments; i++)
        {
            float t0 = (float)i / smoothnessSegments;
            float t1 = (float)(i + 1) / smoothnessSegments;
            float z0 = Mathf.Lerp(-halfL, halfL, t0);
            float z1 = Mathf.Lerp(-halfL, halfL, t1);
            float y0 = Mathf.SmoothStep(0f, height, t0);
            float y1 = Mathf.SmoothStep(0f, height, t1);

            float vBottom = 0f;
            float v0 = (y0 - bottomY) / width;
            float v1 = (y1 - bottomY) / width;

            // Sol Duvar (-X)
            AddQuadWithUV(verts, normals, uvs, sideTris,
                new Vector3(-halfW, bottomY, z1),
                new Vector3(-halfW, y1, z1),
                new Vector3(-halfW, y0, z0),
                new Vector3(-halfW, bottomY, z0),
                new Vector2(t1, vBottom), new Vector2(t1, v1), new Vector2(t0, v0), new Vector2(t0, vBottom),
                Vector3.left);

            // Sað Duvar (+X)
            AddQuadWithUV(verts, normals, uvs, sideTris,
                new Vector3(halfW, bottomY, z0),
                new Vector3(halfW, y0, z0),
                new Vector3(halfW, y1, z1),
                new Vector3(halfW, bottomY, z1),
                new Vector2(t0, vBottom), new Vector2(t0, v0), new Vector2(t1, v1), new Vector2(t1, vBottom),
                Vector3.right);
        }

        // 3. ALT TABAN, ÖN KAPAK (-Z) VE ARKA KAPAK (+Z)
        AddQuad(verts, normals, uvs, sideTris,
            new Vector3(-halfW, bottomY, halfL),
            new Vector3(-halfW, bottomY, -halfL),
            new Vector3(halfW, bottomY, -halfL),
            new Vector3(halfW, bottomY, halfL),
            Vector3.down);

        AddQuad(verts, normals, uvs, sideTris,
            new Vector3(-halfW, bottomY, -halfL),
            new Vector3(-halfW, 0f, -halfL),
            new Vector3(halfW, 0f, -halfL),
            new Vector3(halfW, bottomY, -halfL),
            Vector3.back);

        AddQuad(verts, normals, uvs, sideTris,
            new Vector3(halfW, bottomY, halfL),
            new Vector3(halfW, height, halfL),
            new Vector3(-halfW, height, halfL),
            new Vector3(-halfW, bottomY, halfL),
            Vector3.forward);

        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);

        mesh.subMeshCount = 2;
        mesh.SetTriangles(topTris, 0);
        mesh.SetTriangles(sideTris, 1);
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = mesh;
        GetComponent<MeshCollider>().sharedMesh = mesh;

        // MeshRenderer'da 2 materyal slotu hazýrla
        MeshRenderer mr = GetComponent<MeshRenderer>();
        if (mr != null && mr.sharedMaterials.Length < 2)
        {
            Material currentMat = mr.sharedMaterial;
            mr.sharedMaterials = new Material[] { currentMat, currentMat };
        }
    }

    private void AddQuad(List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> tris,
                         Vector3 bl, Vector3 tl, Vector3 tr, Vector3 br, Vector3 normal)
    {
        AddQuadWithUV(verts, normals, uvs, tris, bl, tl, tr, br,
            new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0), normal);
    }

    private void AddQuadWithUV(List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> tris,
                               Vector3 bl, Vector3 tl, Vector3 tr, Vector3 br,
                               Vector2 uvBL, Vector2 uvTL, Vector2 uvTR, Vector2 uvBR, Vector3 normal)
    {
        int start = verts.Count;
        verts.Add(bl); verts.Add(tl); verts.Add(tr); verts.Add(br);
        for (int i = 0; i < 4; i++) normals.Add(normal);
        uvs.Add(uvBL); uvs.Add(uvTL); uvs.Add(uvTR); uvs.Add(uvBR);

        tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
        tris.Add(start); tris.Add(start + 2); tris.Add(start + 3);
    }
}