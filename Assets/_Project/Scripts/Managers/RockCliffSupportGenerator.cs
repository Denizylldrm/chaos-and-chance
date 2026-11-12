using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
public class RockCliffSupportGenerator : MonoBehaviour
{
    // rampRiseHeight = 0 ise Düz Karo desteði, > 0 ise Rampa eðimli tek parça kaya desteði üretir!
    public void BuildCliffMesh(float tileSize, float baseGroundDepth, Material cliffMaterial, float rampRiseHeight = 0f)
    {
        Mesh mesh = new Mesh();
        mesh.name = "ProceduralCliffSupport";

        int segsPerSide = 16; // Her 40m kenar 16 dilim
        float maxTotalHeight = baseGroundDepth + rampRiseHeight;
        int ySegs = Mathf.Clamp(Mathf.RoundToInt(maxTotalHeight / 1.5f), 5, 22);

        // ÖNEMLÝ: Dýþarýdan (+0.1f) deðil, tam kenar sýnýrýndan (0.0f) baþlatýyoruz ki kenarda yarýk oluþmasýn!
        float halfSize = tileSize * 0.5f;
        int ringCount = segsPerSide * 4;

        Vector2[] baseRing = new Vector2[ringCount];
        int idx = 0;
        for (int s = 0; s < 4; s++)
        {
            for (int i = 0; i < segsPerSide; i++)
            {
                float t = (float)i / segsPerSide;
                float a = Mathf.Lerp(-halfSize, halfSize, t);

                if (s == 0) baseRing[idx] = new Vector2(a, halfSize);        // Kuzey (+Z)
                else if (s == 1) baseRing[idx] = new Vector2(halfSize, -a);  // Doðu (+X)
                else if (s == 2) baseRing[idx] = new Vector2(-a, -halfSize); // Güney (-Z)
                else baseRing[idx] = new Vector2(-halfSize, a);              // Batý (-X)

                idx++;
            }
        }

        List<Vector3> verts = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        Vector3[,] grid = new Vector3[ringCount + 1, ySegs + 1];
        Vector3[] innerTopLip = new Vector3[ringCount + 1]; // Yürünen zeminin altýna giren iç dudak (boþluðu %100 kapatýr)
        float bottomLocalY = -baseGroundDepth;

        float maxSkirtFlare = 2.2f;
        float rockRoughness = 0.95f;

        for (int r = 0; r <= ringCount; r++)
        {
            Vector2 pt = baseRing[r % ringCount];

            // Rampa ise üst kenar yüksekliði Z koordinatýna göre SmoothStep ile 0'dan 4m'ye yükselir
            float tZ = Mathf.InverseLerp(-halfSize, halfSize, pt.y);
            // Üst kenarý +0.02f yukarý alýyoruz ki yürünen yüzeyin kenarýyla tam öpüþsün
            float topLocalY = ((rampRiseHeight > 0.01f) ? Mathf.SmoothStep(0f, rampRiseHeight, tZ) : 0f) + 0.02f;

            Vector2 outDir = new Vector2(
                Mathf.Abs(pt.x) >= halfSize - 0.01f ? Mathf.Sign(pt.x) : 0f,
                Mathf.Abs(pt.y) >= halfSize - 0.01f ? Mathf.Sign(pt.y) : 0f
            ).normalized;

            // Ýç dudak noktasý (yürünen zeminin 0.6 metre içine girer, üstten bakýnca þerit boþluk kalmasýný imkansýz yapar)
            Vector2 innerXZ = pt - outDir * 0.6f;
            innerTopLip[r] = new Vector3(innerXZ.x, topLocalY - 0.04f, innerXZ.y);

            for (int y = 0; y <= ySegs; y++)
            {
                float ty = (float)y / ySegs; // 0 = Üst yürüme sýnýrý, 1 = En alt zemin
                float localY = Mathf.Lerp(topLocalY, bottomLocalY, ty);

                // En üst sýrada (y == 0) çýkýntý hafif dýþarýdan (+0.05m) baþlar ve iç dudakla birleþir
                float topSeamMask = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(ty / 0.15f));
                float skirtExpand = Mathf.SmoothStep(0f, 1f, ty) * maxSkirtFlare;

                Vector3 worldSample = transform.TransformPoint(new Vector3(pt.x, localY, pt.y));
                float wx = Mathf.Round(worldSample.x * 10f) * 0.1f;
                float wy = Mathf.Round(worldSample.y * 10f) * 0.1f;
                float wz = Mathf.Round(worldSample.z * 10f) * 0.1f;

                float n1 = Mathf.PerlinNoise((wx + 300f) * 0.12f + wy * 0.06f, (wz + 300f) * 0.12f + wy * 0.08f);
                float n2 = Mathf.PerlinNoise((wx + 700f) * 0.28f, (wy + wz + 500f) * 0.28f) * 0.35f;
                float ridge = 1f - Mathf.Abs(n1 * 2f - 1f);

                // y=0 noktasýnda bile 0.05m'lik minik bir kaya payý býrakýyoruz ki incecik kaðýt kenarý görünmesin
                float displacement = 0.05f + (skirtExpand + (ridge * rockRoughness + n2)) * topSeamMask;
                Vector2 finalXZ = pt + outDir * displacement;

                grid[r, y] = new Vector3(finalXZ.x, localY, finalXZ.y);
            }
        }

        // 1. ÜST KENAR KAPATICI DUDAK (Yürünen zemin ile kaya duvarý arasýndaki þerit boþluðu %100 kapatýr!)
        for (int r = 0; r < ringCount; r++)
        {
            float u0 = (r % segsPerSide) / (float)segsPerSide;
            float u1 = ((r % segsPerSide) + 1f) / (float)segsPerSide;

            Vector3 in0 = innerTopLip[r];
            Vector3 in1 = innerTopLip[r + 1];
            Vector3 top0 = grid[r, 0];
            Vector3 top1 = grid[r + 1, 0];

            // Yukarý bakan kapak þeridi
            AddFlatTriangle(verts, uvs, tris, in0, top0, top1, new Vector2(u0, 0f), new Vector2(u0, 0.05f), new Vector2(u1, 0.05f));
            AddFlatTriangle(verts, uvs, tris, in0, top1, in1, new Vector2(u0, 0f), new Vector2(u1, 0.05f), new Vector2(u1, 0f));
        }

        // 2. YAN KAYA YAMAÇLARI
        float vScale = maxTotalHeight / tileSize;
        for (int y = 0; y < ySegs; y++)
        {
            float v0 = (1f - (float)y / ySegs) * vScale;
            float v1 = (1f - (float)(y + 1) / ySegs) * vScale;

            for (int r = 0; r < ringCount; r++)
            {
                Vector3 p00 = grid[r, y];
                Vector3 p10 = grid[r + 1, y];
                Vector3 p01 = grid[r, y + 1];
                Vector3 p11 = grid[r + 1, y + 1];

                float u0 = (r % segsPerSide) / (float)segsPerSide;
                float u1 = ((r % segsPerSide) + 1f) / (float)segsPerSide;

                AddFlatTriangle(verts, uvs, tris, p00, p01, p10, new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v0));
                AddFlatTriangle(verts, uvs, tris, p10, p01, p11, new Vector2(u1, v0), new Vector2(u0, v1), new Vector2(u1, v1));
            }
        }

        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = mesh;

        MeshCollider mc = GetComponent<MeshCollider>();
        mc.sharedMesh = null;
        mc.sharedMesh = mesh;

        if (cliffMaterial != null)
        {
            GetComponent<MeshRenderer>().sharedMaterial = cliffMaterial;
        }
    }

    private void AddFlatTriangle(List<Vector3> verts, List<Vector2> uvs, List<int> tris,
                                 Vector3 a, Vector3 b, Vector3 c, Vector2 uvA, Vector2 uvB, Vector2 uvC)
    {
        int s = verts.Count;
        verts.Add(a); verts.Add(b); verts.Add(c);
        uvs.Add(uvA); uvs.Add(uvB); uvs.Add(uvC);
        tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
    }
}