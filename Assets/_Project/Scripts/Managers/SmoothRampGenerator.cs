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
        List<int> tris = new List<int>();

        float halfW = width * 0.5f;
        float halfL = length * 0.5f;

        // Sadece Üst Kavisli Yürüme Yüzeyi (Altýndaki tüm kaya duvarlarýný RockCliffSupportGenerator tek parça örer!)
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
            tris.Add(r0); tris.Add(r1); tris.Add(r0 + 1);
            tris.Add(r0 + 1); tris.Add(r1); tris.Add(r1 + 1);
        }

        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = mesh;

        MeshCollider mc = GetComponent<MeshCollider>();
        mc.sharedMesh = null;
        mc.sharedMesh = mesh;
    }
}