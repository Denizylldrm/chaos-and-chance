using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class FloatingIslandBaseGenerator : MonoBehaviour
{
    [Header("Ada Boyutlarý (Haritanýn Dýþ Sýnýrý)")]
    [Tooltip("Haritanýn X eksenindeki toplam geniþliði (örn: 400)")]
    [SerializeField] private float width = 400f;
    [Tooltip("Haritanýn Z eksenindeki toplam derinliði (örn: 400)")]
    [SerializeField] private float depth = 400f;
    [Tooltip("Adanýn alt ucunun Y=0'dan ne kadar aþaðý ineceði")]
    [SerializeField] private float islandDepth = 160f;

    [Header("Üst Dýþ Yamaç (Taþan Çýkýntýlarý Kapatma)")]
    [Tooltip("Dýþ yamacýn Y=0'dan ne kadar yukarýda (daðýn sýrtýnda) baþlayacaðý")]
    [SerializeField] private float upperSlopeHeight = 32f;
    [Tooltip("Yamaç aþaðý inerken çýkýntýlarý örtmek için her yönden kaç metre dýþa taþacaðý")]
    [SerializeField] private float outerBulge = 18f;
    [Tooltip("Üst kenarýn daðýn içine gömülme payý (arada boþluk kalmamasý için)")]
    [SerializeField] private float topInset = 4f;
    [Tooltip("Üst yamacýn kavis oraný (0.6-0.8 dýþa kavisli, 1.0 düz eðim)")]
    [Range(0.4f, 1.5f)]
    [SerializeField] private float upperCurvePower = 0.68f;

    [Header("Alt Kavis ve Form Ayarlarý")]
    [Tooltip("1'den küçük deðerler (0.65 - 0.85) dýþa kavisli bir iniþ verir")]
    [Range(0.4f, 1.5f)]
    [SerializeField] private float curvePower = 0.72f;
    [Tooltip("Aþaðý indikçe 4 köþeyi ne kadar yumuþatýp doðal koniye çevireceði")]
    [Range(0f, 1f)]
    [SerializeField] private float cornerRoundness = 0.55f;

    [Header("Doðal Kaya Girinti Çýkýntýsý")]
    [SerializeField] private float rockNoiseAmplitude = 8f;
    [SerializeField] private float rockNoiseFrequency = 0.025f;
    [SerializeField] private float noiseSeed = 42f;

    [Header("Optimizasyon (Poligon Yoðunluðu)")]
    [Range(4, 32)]
    [SerializeField] private int segmentsPerSide = 12;
    [Range(2, 8)]
    [SerializeField] private int upperRings = 3;
    [Range(3, 12)]
    [SerializeField] private int verticalRings = 6;
    [SerializeField] private float uvTileSize = 40f;

    private Mesh generatedMesh;

    private void Start()
    {
        GenerateIslandBase();
    }

    [ContextMenu("Adanýn Altýný Oluþtur / Güncelle")]
    public void GenerateIslandBase()
    {
        MeshFilter mf = GetComponent<MeshFilter>();
        MeshRenderer mr = GetComponent<MeshRenderer>();

        mr.shadowCastingMode = ShadowCastingMode.Off;

        if (generatedMesh == null)
        {
            generatedMesh = new Mesh { name = "FloatingIslandBase_Mesh" };
        }
        else
        {
            generatedMesh.Clear();
        }

        int totalCols = segmentsPerSide * 4;
        int ringVertCount = totalCols + 1;
        int totalRings = upperRings + verticalRings;
        int ringCount = totalRings + 1;

        Vector3[] vertices = new Vector3[ringVertCount * ringCount];
        Vector2[] uvs = new Vector2[vertices.Length];

        float halfW = width * 0.5f;
        float halfD = depth * 0.5f;

        float topHalfW = Mathf.Max(1f, halfW - topInset);
        float topHalfD = Mathf.Max(1f, halfD - topInset);

        float rimHalfW = halfW + outerBulge;
        float rimHalfD = halfD + outerBulge;
        float rimAvgRadius = (rimHalfW + rimHalfD) * 0.5f;
        float totalPerimeter = (rimHalfW * 2f + rimHalfD * 2f) * 2f;

        for (int r = 0; r < ringCount; r++)
        {
            float globalT = r / (float)totalRings;
            float noiseMask = Mathf.Sin(globalT * Mathf.PI);

            float y;
            bool isUpper = r <= upperRings;
            float lowerT = isUpper ? 0f : (r - upperRings) / (float)verticalRings;

            float curHalfW;
            float curHalfD;
            float lowerScale = 1f;

            if (isUpper)
            {
                float u = r / (float)upperRings; // 0 = dað sýrtý, 1 = en geniþ dýþ kenar (Y=0)
                y = Mathf.Lerp(upperSlopeHeight, 0f, u);
                float bulgeFactor = Mathf.Pow(u, upperCurvePower);
                curHalfW = Mathf.Lerp(topHalfW, rimHalfW, bulgeFactor);
                curHalfD = Mathf.Lerp(topHalfD, rimHalfD, bulgeFactor);
            }
            else
            {
                y = -lowerT * islandDepth;
                lowerScale = (r == totalRings) ? 0f : Mathf.Pow(1f - lowerT, curvePower);
                curHalfW = rimHalfW;
                curHalfD = rimHalfD;
            }

            for (int c = 0; c <= totalCols; c++)
            {
                int wrappedC = c % totalCols;
                Vector2 sqPos = GetSquarePerimeterPoint(wrappedC, segmentsPerSide, curHalfW, curHalfD);
                Vector2 dir = sqPos.normalized;

                float px;
                float pz;

                if (isUpper)
                {
                    px = sqPos.x;
                    pz = sqPos.y;
                }
                else
                {
                    Vector2 circlePos = dir * rimAvgRadius;
                    Vector2 blendedPos = Vector2.Lerp(sqPos, circlePos, lowerT * cornerRoundness);
                    px = blendedPos.x * lowerScale;
                    pz = blendedPos.y * lowerScale;
                }

                float py = y;

                if (noiseMask > 0.001f && rockNoiseAmplitude > 0f)
                {
                    float n = Mathf.PerlinNoise(
                        (sqPos.x + noiseSeed) * rockNoiseFrequency,
                        (sqPos.y + y * 0.5f + noiseSeed) * rockNoiseFrequency
                    ) - 0.5f;

                    float radialOffset = n * 2f * rockNoiseAmplitude * noiseMask;

                    // Üst yamaçta pürüzlerin içeri çöküp gri çýkýntýyý tekrar açmamasý için dýþa hafif pay
                    if (isUpper && radialOffset < 0f) radialOffset *= 0.35f;

                    px += dir.x * radialOffset;
                    pz += dir.y * radialOffset;
                    py += n * rockNoiseAmplitude * 0.4f * noiseMask;
                }

                int idx = r * ringVertCount + c;
                vertices[idx] = new Vector3(px, py, pz);

                float uCoord = (c / (float)totalCols) * (totalPerimeter / Mathf.Max(1f, uvTileSize));
                float vCoord = (upperSlopeHeight - y) / Mathf.Max(1f, uvTileSize);
                uvs[idx] = new Vector2(uCoord, vCoord);
            }
        }

        int[] triangles = new int[totalCols * totalRings * 6];
        int triIdx = 0;

        for (int r = 0; r < totalRings; r++)
        {
            for (int c = 0; c < totalCols; c++)
            {
                int a = r * ringVertCount + c;
                int b = a + 1;
                int cIdx = (r + 1) * ringVertCount + c;
                int d = cIdx + 1;

                triangles[triIdx++] = a;
                triangles[triIdx++] = b;
                triangles[triIdx++] = d;

                triangles[triIdx++] = a;
                triangles[triIdx++] = d;
                triangles[triIdx++] = cIdx;
            }
        }

        generatedMesh.vertices = vertices;
        generatedMesh.uv = uvs;
        generatedMesh.triangles = triangles;
        generatedMesh.RecalculateNormals();
        generatedMesh.RecalculateBounds();

        mf.sharedMesh = generatedMesh;
    }

    private Vector2 GetSquarePerimeterPoint(int colIndex, int segPerSide, float halfW, float halfD)
    {
        int side = colIndex / segPerSide;
        float frac = (colIndex % segPerSide) / (float)segPerSide;

        switch (side)
        {
            case 0: return new Vector2(Mathf.Lerp(-halfW, halfW, frac), -halfD);
            case 1: return new Vector2(halfW, Mathf.Lerp(-halfD, halfD, frac));
            case 2: return new Vector2(Mathf.Lerp(halfW, -halfW, frac), halfD);
            default: return new Vector2(-halfW, Mathf.Lerp(halfD, -halfD, frac));
        }
    }
}