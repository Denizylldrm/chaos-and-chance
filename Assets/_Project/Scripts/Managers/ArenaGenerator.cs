using UnityEngine;
using System.Collections.Generic;
using UnityEditor;
using Unity.VisualScripting;
// Bu satır ArenaGenerator'ın sahnedeki TÜM scriptlerden ve oyunculardan önce çalışmasını garanti eder!
[DefaultExecutionOrder(-100)]

public class ArenaGenerator : MonoBehaviour
{
    //Her bir karenin ne olduğunu takip edebileceğimiz tipler.
  private enum TileType
    {
        Flat,
        RampUp,
        RampDown,
        Jackpot,
        Market
    }

    //Haritadaki her (x,z) karesinni hafızası.
    private struct CellData
    {
        public TileType type;
        public int startHeight; // karenin başladığı kat(0,1,2,3..)
        public int endHeight;   // karenin bittiği kat(düzlükse startheight ile aynıdır).
        public float rotationY; // karenin baktığı yön (0 veya 180 derece)
    }

    [Header("harita ve yükseklik ayarları")]
    [SerializeField] private int gridSize = 10;    //10x10 ızgara
    [SerializeField] private float tileSize = 40f; // her karı 40x40 metre
    [Tooltip("Bir rampanın çıktığı metre yüksekliği(rampanın y boyutu ile aynı olmalı")]
    [SerializeField] private float rampHeight = 4f;
    [SerializeField] private int minHeightLevel = 0; //alt sınır katı (0'ın altına inemez)
    [SerializeField] private int maxHeightLevel = 3; // üst sınır katı (en fazla 3. kata çıkar).

    [Header("ana zemin prefableri")]
    [SerializeField] private GameObject flatTilePrefab; 
    [SerializeField] private GameObject rampTilePrefab;
    [SerializeField] private GameObject jackpotTilePrefab;
    [SerializeField] private GameObject marketCabinPrefab;
    [SerializeField] private float marketYOffset = 0.88f; //prefabin kendi yüksekliği böyle olduğu için
    [Tooltip("Jackpot ve Market arasındaki minimum kare mesafesi (Örn: 4 kare = 160m)")]
    [SerializeField] private float minJackpotMarketDistance = 4f;

    [Header("Zemin ve Kat Materyalleri")]
    [SerializeField] private Material lowGroundMaterial;     // Kat 0 ve 1 için (rocky_terrain_02)
    [SerializeField] private Material highGroundMaterial;    // Kat 2 ve 3 için (Kar veya üst kat materyali)
    [SerializeField] private Material supportBlockMaterial;  // Ground_Support blokları için (rocks_ground_04)
    [Tooltip("Hangi kattan itibaren yüksek kat (kar) materyali kullanılsın? (Örn: 2)")]
    [SerializeField] private int highMaterialStartLevel = 2;
    [Header("Çevre duvarları")]
    [SerializeField] private GameObject edgeTilePrefab;
    [SerializeField] private GameObject cornerTilePrefab;

    [Header("1. Dekoratif Objeler (Sütun, Kaya vb.)")]
    [SerializeField] private GameObject[] decorativePrefabs;
    [Range(0f, 1f)]
    [Tooltip("0.2 = her düzlükte %20 ihtimalle dekoratif obje çıkar")]
    [SerializeField] private float decorationChance = 0.2f;

    [Header("2. Ağaç Prefableri (Dekoratiften Daha Sık)")]
    [SerializeField] private GameObject[] treePrefabs;
    [Range(0f, 1f)]
    [Tooltip("0.45 = her düzlükte %45 ihtimalle ağaç çıkar")]
    [SerializeField] private float treeSpawnChance = 0.45f;
    [SerializeField] private int minTreesPerTile = 1;
    [SerializeField] private int maxTreesPerTile = 2;

    [Header("3. Çiçek ve Çimen Prefableri (Yüksek Olasılık)")]
    [SerializeField] private GameObject[] foliagePrefabs;
    [Range(0f, 1f)]
    [Tooltip("0.85 = her düzlükte %85 ihtimalle çiçek/çimen kümesi çıkar")]
    [SerializeField] private float foliageSpawnChance = 0.85f;
    [SerializeField] private int minFoliagePerTile = 3;
    [SerializeField] private int maxFoliagePerTile = 7;

    [Header("Seed ayarı")]
    [SerializeField] private int mapSeed = 0;

    // harita planını sahneye dizmeden önce hafızada tutacağımız 2 boyutlu tablo.
    private CellData[,] gridPlan;

    private GameObject spawnedMarketInstance;
    private void Awake()
    {
        // Online oyunda tüm oyuncularda %100 aynı haritanın oluşması için ortak tohumu (sharedMapSeed) kullan!
        if (GameSessionManager.Instance != null && GameSessionManager.Instance.sharedMapSeed != 0)
        {
            mapSeed = GameSessionManager.Instance.sharedMapSeed;
        }
        else if (mapSeed == 0)
        {
            mapSeed = Random.Range(1, 999999);
        }
        GenerateMap(mapSeed);
    }


    public void GenerateMap(int seed)
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }
        if (spawnedMarketInstance != null) Destroy(spawnedMarketInstance);
        Random.InitState(seed);
        gridPlan = new CellData[gridSize, gridSize];

        // 1.aşama: rampa ve düzlüklerin yükseklik/ geçiş planını çıkart
        PlanInnerTiles();

        // 2. aşama: planlanan haritayı sahneye diz
        BuildMapFromPlan();
    }

    // Marketin merkez karesini hafızada tutalım ki yan karelerine dekor (ağaç/kaya) çıkmasın
    private Vector2Int marketCenterCoord = new Vector2Int(-99, -99);

    private void PlanInnerTiles()
    {
        bool[,] visited = new bool[gridSize, gridSize];

        // 1. Önce tüm iç haritayı Kat 0'da Düzlük (Flat) olarak başlat
        for (int x = 1; x < gridSize - 1; x++)
        {
            for (int z = 1; z < gridSize - 1; z++)
            {
                gridPlan[x, z] = new CellData
                {
                    type = TileType.Flat,
                    startHeight = minHeightLevel,
                    endHeight = minHeightLevel,
                    rotationY = 0f
                };
            }
        }

        // 4 Ana Yön: İleri (+Z: 0°), Sağ (+X: 90°), Geri (-Z: 180°), Sol (-X: 270°)
        Vector2Int[] dirs = new Vector2Int[]
        {
            new Vector2Int(0, 1),   // İleri (+Z) -> 0 derece
            new Vector2Int(1, 0),   // Sağ (+X)   -> 90 derece
            new Vector2Int(0, -1),  // Geri (-Z)  -> 180 derece
            new Vector2Int(-1, 0)   // Sol (-X)   -> 270 derece
        };
        float[] dirAngles = new float[] { 0f, 90f, 180f, 270f };

        // Üzerinden yeni rampalar dallandırabileceğimiz aktif düzlüklerin listesi
        List<Vector2Int> activeFlats = new List<Vector2Int>();

        // --- MARKETİ VE ETRAFINDAKİ 3x3 DÜZLÜK ALANI EN BAŞTAN REZERVE ET ---
        // Dağ sınırından 1 kare içeride (2 ile gridSize-3 arası) seçiyoruz ki 3x3 alan dağlara da çarpmasın
        marketCenterCoord = new Vector2Int(Random.Range(2, gridSize - 2), Random.Range(2, gridSize - 2));
        int marketHeight = minHeightLevel;

        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dz = -1; dz <= 1; dz++)
            {
                Vector2Int mPos = new Vector2Int(marketCenterCoord.x + dx, marketCenterCoord.y + dz);
                visited[mPos.x, mPos.y] = true; // Rampalar bu 3x3 düzlüğün içine girmesin!

                gridPlan[mPos.x, mPos.y] = new CellData
                {
                    type = (dx == 0 && dz == 0) ? TileType.Market : TileType.Flat,
                    startHeight = marketHeight,
                    endHeight = marketHeight,
                    rotationY = (dx == 0 && dz == 0) ? Random.Range(0, 4) * 90f : 0f
                };

                // Marketin etrafındaki 8 komşu düzlükten dışarıya doğru rampalar başlayabilsin
                if (dx != 0 || dz != 0)
                {
                    activeFlats.Add(mPos);
                }
            }
        }

        // Başlangıç için rastgele ek ana noktalar seç
        for (int i = 0; i < 3; i++)
        {
            Vector2Int startPos = new Vector2Int(Random.Range(2, gridSize - 2), Random.Range(2, gridSize - 2));
            if (!visited[startPos.x, startPos.y])
            {
                visited[startPos.x, startPos.y] = true;
                activeFlats.Add(startPos);
            }
        }

        // 2. Düzlüklerden 4 yöne (İleri, Geri, Sağ, Sol) rampalar ve yeni katlar inşa et
        int maxBranches = gridSize * gridSize;
        for (int step = 0; step < maxBranches && activeFlats.Count > 0; step++)
        {
            int pickIndex = (Random.value < 0.7f) ? activeFlats.Count - 1 : Random.Range(0, activeFlats.Count);
            Vector2Int curr = activeFlats[pickIndex];
            int currHeight = gridPlan[curr.x, curr.y].startHeight;

            int[] order = { 0, 1, 2, 3 };
            for (int i = 0; i < 4; i++)
            {
                int r = Random.Range(i, 4);
                (order[i], order[r]) = (order[r], order[i]);
            }

            bool branchCreated = false;

            foreach (int d in order)
            {
                Vector2Int dir = dirs[d];
                float baseAngle = dirAngles[d];

                bool canUp = currHeight < maxHeightLevel;
                bool canDown = currHeight > minHeightLevel;
                if (!canUp && !canDown) continue;

                bool goUp = canUp && (!canDown || Random.value < 0.55f);
                int heightStep = goUp ? 1 : -1;

                int rampLength = (Random.value < 0.35f) ? 2 : 1;
                int targetHeight = currHeight + (heightStep * rampLength);

                if (targetHeight > maxHeightLevel || targetHeight < minHeightLevel)
                {
                    rampLength = 1;
                    targetHeight = currHeight + heightStep;
                }

                bool spaceFree = true;
                for (int dist = 1; dist <= rampLength + 1; dist++)
                {
                    Vector2Int checkPos = curr + dir * dist;
                    if (!IsInnerCell(checkPos) || visited[checkPos.x, checkPos.y])
                    {
                        spaceFree = false;
                        break;
                    }
                }

                if (!spaceFree) continue;

                int h = currHeight;
                for (int r = 1; r <= rampLength; r++)
                {
                    Vector2Int rampPos = curr + dir * r;
                    int nextH = h + heightStep;

                    gridPlan[rampPos.x, rampPos.y] = new CellData
                    {
                        type = goUp ? TileType.RampUp : TileType.RampDown,
                        startHeight = h,
                        endHeight = nextH,
                        rotationY = goUp ? baseAngle : (baseAngle + 180f) % 360f
                    };
                    visited[rampPos.x, rampPos.y] = true;
                    h = nextH;
                }

                Vector2Int flatPos = curr + dir * (rampLength + 1);
                gridPlan[flatPos.x, flatPos.y] = new CellData
                {
                    type = TileType.Flat,
                    startHeight = h,
                    endHeight = h,
                    rotationY = 0f
                };
                visited[flatPos.x, flatPos.y] = true;
                activeFlats.Add(flatPos);

                branchCreated = true;
                break;
            }

            if (!branchCreated)
            {
                activeFlats.RemoveAt(pickIndex);
            }
        }

        // 3. KÖR KUYU ÖNLEYİCİ
        for (int pass = 0; pass < 2; pass++)
        {
            for (int x = 1; x < gridSize - 1; x++)
            {
                for (int z = 1; z < gridSize - 1; z++)
                {
                    if (gridPlan[x, z].type == TileType.Flat && !HasValidEntryOrExit(x, z, dirs, dirAngles))
                    {
                        int neighborFlatHeight = GetAccessibleNeighborFlatHeight(x, z, dirs);
                        gridPlan[x, z].startHeight = neighborFlatHeight;
                        gridPlan[x, z].endHeight = neighborFlatHeight;
                    }
                }
            }
        }

        // 4. JACKPOT SEÇİMİ (Marketin 3x3 alanının dışında ve Marketten uzakta olacak şekilde)
        List<Vector2Int> farJackpotSpots = new List<Vector2Int>();
        float maxDistFound = -1f;
        Vector2Int farthestSpot = new Vector2Int(1, 1);

        for (int x = 1; x < gridSize - 1; x++)
        {
            for (int z = 1; z < gridSize - 1; z++)
            {
                // Marketin 3x3 düzlük komşuluğunun içine Jackpot koyma
                if (Mathf.Abs(x - marketCenterCoord.x) <= 1 && Mathf.Abs(z - marketCenterCoord.y) <= 1)
                    continue;

                if (gridPlan[x, z].type == TileType.Flat && HasValidEntryOrExit(x, z, dirs, dirAngles))
                {
                    Vector2Int spot = new Vector2Int(x, z);
                    float dist = Vector2Int.Distance(marketCenterCoord, spot);

                    if (dist >= minJackpotMarketDistance)
                    {
                        farJackpotSpots.Add(spot);
                    }
                    if (dist > maxDistFound)
                    {
                        maxDistFound = dist;
                        farthestSpot = spot;
                    }
                }
            }
        }

        if (farJackpotSpots.Count > 0)
        {
            Vector2Int chosenJackpot = farJackpotSpots[Random.Range(0, farJackpotSpots.Count)];
            gridPlan[chosenJackpot.x, chosenJackpot.y].type = TileType.Jackpot;
        }
        else if (maxDistFound > 0f)
        {
            gridPlan[farthestSpot.x, farthestSpot.y].type = TileType.Jackpot;
        }
    }

    private bool IsInnerCell(Vector2Int pos)
    {
        return pos.x >= 1 && pos.x < gridSize - 1 && pos.y >= 1 && pos.y < gridSize - 1;
    }
    // Bir düzlüğün en az 1 yönden yürüyerek giriş-çıkış yolu (aynı katta düzlük veya kendisine bağlanan rampa) var mı kontrol eder
    private bool HasValidEntryOrExit(int x, int z, Vector2Int[] dirs, float[] dirAngles)
    {
        int myHeight = gridPlan[x, z].startHeight;

        for (int i = 0; i < 4; i++)
        {
            Vector2Int nPos = new Vector2Int(x + dirs[i].x, z + dirs[i].y);
            if (!IsInnerCell(nPos)) continue;

            CellData neighbor = gridPlan[nPos.x, nPos.y];

            // 1. Komşu kare düz bir alansa ve bizimle aynı kattaysa buradan yürüyerek girilip çıkılabilir!
            if ((neighbor.type == TileType.Flat || neighbor.type == TileType.Jackpot || neighbor.type == TileType.Market)
                && neighbor.startHeight == myHeight)
            {
                return true;
            }

            // 2. Komşu kare bir Rampaysa, rampanın yönü bizim kareye doğru mu ve yüksekliği bizim kata bağlanıyor mu?
            if (neighbor.type == TileType.RampUp || neighbor.type == TileType.RampDown)
            {
                float angleFromMeToNeighbor = dirAngles[i];
                float angleFromNeighborToMe = (angleFromMeToNeighbor + 180f) % 360f;

                // Rampa bizim kareyle aynı doğrultuda (yan duvarı değil, ağız kısmı bize dönük) ve katımızla eşleşiyor mu?
                bool connectsFromStart = Mathf.Abs(Mathf.DeltaAngle(neighbor.rotationY, angleFromMeToNeighbor)) < 5f && neighbor.startHeight == myHeight;
                bool connectsFromEnd = Mathf.Abs(Mathf.DeltaAngle(neighbor.rotationY, angleFromNeighborToMe)) < 5f && neighbor.endHeight == myHeight;

                if (connectsFromStart || connectsFromEnd)
                {
                    return true;
                }
            }
        }

        return false;
    }

    // Kapalı kalan bir çukur karesini, etrafındaki en yakın düzlüğün katına eşitleyerek çıkış yolu açar
    private int GetAccessibleNeighborFlatHeight(int x, int z, Vector2Int[] dirs)
    {
        int bestHeight = gridPlan[x, z].startHeight;
        int minDiff = 999;

        for (int i = 0; i < 4; i++)
        {
            Vector2Int nPos = new Vector2Int(x + dirs[i].x, z + dirs[i].y);
            if (!IsInnerCell(nPos)) continue;

            CellData neighbor = gridPlan[nPos.x, nPos.y];
            if (neighbor.type == TileType.Flat || neighbor.type == TileType.Jackpot || neighbor.type == TileType.Market)
            {
                int diff = Mathf.Abs(neighbor.startHeight - gridPlan[x, z].startHeight);
                if (diff > 0 && diff < minDiff)
                {
                    minDiff = diff;
                    bestHeight = neighbor.startHeight;
                }
            }
        }
        return bestHeight;
    }
    private void BuildMapFromPlan()
    {
        float startOffset = (gridSize - 1) * tileSize * 0.5f;
        int maxIndex = gridSize - 1;

        for (int x = 0; x < gridSize; x++)
        {
            for (int z = 0; z < gridSize; z++)
            {
                float posX = (x * tileSize) - startOffset;
                float posZ = (z * tileSize) - startOffset;

                bool isXEdge = (x == 0 || x == maxIndex);
                bool isZEdge = (z == 0 || z == maxIndex);

                // 1. DÖRT KÖŞE DAĞI
                if (isXEdge && isZEdge)
                {
                    if (cornerTilePrefab != null)
                    {
                        int adjLevel = GetAdjacentInnerHeight(x, z, maxIndex);
                        float edgeY = adjLevel * rampHeight;
                        Vector3 edgePos = new Vector3(posX, edgeY, posZ);

                        Quaternion cornerRot = GetCornerRotation(x, z, maxIndex);
                        GameObject cornerTile = Instantiate(cornerTilePrefab, edgePos, cornerRot, transform);

                        Material edgeSurfaceMat = (adjLevel >= highMaterialStartLevel && highGroundMaterial != null) ? highGroundMaterial : lowGroundMaterial;
                        ApplySurfaceMaterial(cornerTile, edgeSurfaceMat);

                        if (adjLevel > 0) CreateSupportToGround(edgePos, edgeY, cornerTile.transform);

                        GetCornerNeighborHeights(x, z, maxIndex, out float leftY, out float rightY);
                        MountainWallGenerator mGen = cornerTile.GetComponentInChildren<MountainWallGenerator>();
                        if (mGen != null) mGen.SetNeighborBaseHeights(leftY, rightY);
                    }
                    continue;
                }

                // 2. DIŞ KENAR DAĞLARI
                if (isXEdge || isZEdge)
                {
                    if (edgeTilePrefab != null)
                    {
                        int adjLevel = GetAdjacentInnerHeight(x, z, maxIndex);
                        float edgeY = adjLevel * rampHeight;
                        Vector3 edgePos = new Vector3(posX, edgeY, posZ);

                        Quaternion edgeRot = GetEdgeRotation(x, z, maxIndex);
                        GameObject edgeTile = Instantiate(edgeTilePrefab, edgePos, edgeRot, transform);

                        Material edgeSurfaceMat = (adjLevel >= highMaterialStartLevel && highGroundMaterial != null) ? highGroundMaterial : lowGroundMaterial;
                        ApplySurfaceMaterial(edgeTile, edgeSurfaceMat);

                        if (adjLevel > 0) CreateSupportToGround(edgePos, edgeY, edgeTile.transform);

                        GetEdgeNeighborHeights(x, z, maxIndex, out float leftY, out float rightY);
                        MountainWallGenerator mGen = edgeTile.GetComponentInChildren<MountainWallGenerator>();
                        if (mGen != null) mGen.SetNeighborBaseHeights(leftY, rightY);
                    }
                    continue;
                }

                // 3. İÇ ARENA KAROLARI
                CellData cell = gridPlan[x, z];
                int baseLevel = Mathf.Min(cell.startHeight, cell.endHeight);
                float posY = baseLevel * rampHeight;

                Vector3 spawnPos = new Vector3(posX, posY, posZ);
                Quaternion spawnRot = Quaternion.Euler(0f, cell.rotationY, 0f);


                // Bu karonun katına göre hangi zemin materyalini kullanacağını seç
                Material targetSurfaceMat = (baseLevel >= highMaterialStartLevel && highGroundMaterial != null)
                    ? highGroundMaterial
                    : lowGroundMaterial;


                if (cell.type == TileType.Jackpot && jackpotTilePrefab != null)
                {
                    // Jackpot g�ky�z�nden para��tle inece�i i�in alt�na sabit zemin karosunu da koy
                    if (flatTilePrefab != null && jackpotTilePrefab.GetComponentInChildren<JackpotMachine>() != null)
                    {
                        GameObject baseFlat = Instantiate(flatTilePrefab, spawnPos, Quaternion.identity, transform);
                        if (baseLevel > 0) CreateSupportToGround(spawnPos, posY, baseFlat.transform);
                    }

                    GameObject jackpotTile = Instantiate(jackpotTilePrefab, spawnPos, Quaternion.identity, transform);

                    if (baseLevel > 0 && flatTilePrefab == null) CreateSupportToGround(spawnPos, posY, jackpotTile.transform);

                    ApplySurfaceMaterial(jackpotTile, targetSurfaceMat);
                    if (baseLevel > 0) CreateSupportToGround(spawnPos, posY, jackpotTile.transform);

                }
                else if (cell.type == TileType.Market && flatTilePrefab != null && marketCabinPrefab != null)
                {
                    GameObject marketTile = Instantiate(flatTilePrefab, spawnPos, Quaternion.identity, transform);
                    ApplySurfaceMaterial(marketTile, targetSurfaceMat);
                    if (baseLevel > 0) CreateSupportToGround(spawnPos, posY, marketTile.transform);

                    if (spawnedMarketInstance == null)
                    {
                        spawnedMarketInstance = Instantiate(marketCabinPrefab, spawnPos, spawnRot, transform);
                        CenterMarketOnTile(spawnedMarketInstance, spawnPos);
                    }
                }
                else if ((cell.type == TileType.RampUp || cell.type == TileType.RampDown) && rampTilePrefab != null)
                {
                    GameObject rampTile = Instantiate(rampTilePrefab, spawnPos, spawnRot, transform);
                    ApplySurfaceMaterial(rampTile, targetSurfaceMat);
                    // Rampanın hangi katta olduğuna bakmaksızın (Kat 0 dahil) altındaki kaya yamacını tek parça oluştur!
                    CreateSupportToGround(spawnPos, posY, rampTile.transform, rampHeight);
                }
                else if (cell.type == TileType.Flat && flatTilePrefab != null)
                {
                    GameObject flatTile = Instantiate(flatTilePrefab, spawnPos, Quaternion.identity, transform);
                    ApplySurfaceMaterial(flatTile, targetSurfaceMat);
                    if (baseLevel > 0) CreateSupportToGround(spawnPos, posY, flatTile.transform);

                    // Marketin 3x3 çevresindeyse çitlere girmemesi için dekor koyma
                    if (Mathf.Abs(x - marketCenterCoord.x) > 1 || Mathf.Abs(z - marketCenterCoord.y) > 1)
                    {
                        TrySpawnDecoration(spawnPos, flatTile.transform);
                    }
                }
            }
        }
    }
    // Kenar dağının Sol (-X) ve Sağ (+X) yanındaki dağ karolarının taban yüksekliğini bulur
    private void GetEdgeNeighborHeights(int x, int z, int maxIndex, out float leftY, out float rightY)
    {
        if (z == maxIndex) // Kuzey kenarı (0°)
        {
            leftY = GetAdjacentInnerHeight(x - 1, z, maxIndex) * rampHeight;
            rightY = GetAdjacentInnerHeight(x + 1, z, maxIndex) * rampHeight;
        }
        else if (z == 0) // Güney kenarı (180°)
        {
            leftY = GetAdjacentInnerHeight(x + 1, z, maxIndex) * rampHeight;
            rightY = GetAdjacentInnerHeight(x - 1, z, maxIndex) * rampHeight;
        }
        else if (x == maxIndex) // Doğu kenarı (90°)
        {
            leftY = GetAdjacentInnerHeight(x, z + 1, maxIndex) * rampHeight;
            rightY = GetAdjacentInnerHeight(x, z - 1, maxIndex) * rampHeight;
        }
        else // Batı kenarı (270°)
        {
            leftY = GetAdjacentInnerHeight(x, z - 1, maxIndex) * rampHeight;
            rightY = GetAdjacentInnerHeight(x, z + 1, maxIndex) * rampHeight;
        }
    }

    // Köşe dağının birleştiği iki kenar dağının taban yüksekliğini bulur
    private void GetCornerNeighborHeights(int x, int z, int maxIndex, out float leftY, out float rightY)
    {
        if (x == maxIndex && z == maxIndex)
        {
            leftY = GetAdjacentInnerHeight(x - 1, z, maxIndex) * rampHeight;
            rightY = GetAdjacentInnerHeight(x, z - 1, maxIndex) * rampHeight;
        }
        else if (x == maxIndex && z == 0)
        {
            leftY = GetAdjacentInnerHeight(x, z + 1, maxIndex) * rampHeight;
            rightY = GetAdjacentInnerHeight(x - 1, z, maxIndex) * rampHeight;
        }
        else if (x == 0 && z == 0)
        {
            leftY = GetAdjacentInnerHeight(x + 1, z, maxIndex) * rampHeight;
            rightY = GetAdjacentInnerHeight(x, z + 1, maxIndex) * rampHeight;
        }
        else
        {
            leftY = GetAdjacentInnerHeight(x, z - 1, maxIndex) * rampHeight;
            rightY = GetAdjacentInnerHeight(x + 1, z, maxIndex) * rampHeight;
        }
    }
    private int GetAdjacentInnerHeight(int x, int z, int maxIndex)
    {
        int innerX = Mathf.Clamp(x, 1, maxIndex - 1);
        int innerZ = Mathf.Clamp(z, 1, maxIndex - 1);
        CellData adjCell = gridPlan[innerX, innerZ];
        return Mathf.Min(adjCell.startHeight, adjCell.endHeight);
    }


    //marketin scalesini bozmadan tam ortaya oturtur
    // Marketin scalesini bozmadan tam ortaya ve zemin üstüne oturtur
    private void CenterMarketOnTile(GameObject marketObj, Vector3 tileSurfacePos)
    {
        if (marketObj.TryGetComponent<BoxCollider>(out BoxCollider box))
        {
            Vector3 worldBoxCenter = marketObj.transform.TransformPoint(box.center);
            Vector3 offsetXZ = new Vector3(tileSurfacePos.x - worldBoxCenter.x, 0f, tileSurfacePos.z - worldBoxCenter.z);
            marketObj.transform.position += offsetXZ;
        }

        // Çitlerin ve temelin yerin altında kalmaması için hafifçe yukarı kaldırıyoruz (+marketYOffset)
        Vector3 pos = marketObj.transform.position;
        pos.y = tileSurfacePos.y + marketYOffset; // Inspector'daki marketYOffset (örn: 0.15f - 0.3f yapabilirsin)
        marketObj.transform.position = pos;
    }
    //0 ın üzerindeki katlar için karonun altını 0a kadar doldururX

    private void ApplySurfaceMaterial(GameObject tileObj, Material mat)
    {
        if (tileObj == null || mat == null) return;

        MeshRenderer[] renderers = tileObj.GetComponentsInChildren<MeshRenderer>();
        foreach (MeshRenderer mr in renderers)
        {
            // Dağların ve Kaya Yamaçlarının (Support) kendi materyallerine dokunma!
            if (mr.GetComponent<MountainWallGenerator>() != null) continue;
            if (mr.GetComponent<RockCliffSupportGenerator>() != null) continue;

            // Rampada eskiden kalma 2 materyal slotu varsa 1'e düşür ve sadece zemin materyalini ata!
            mr.sharedMaterials = new Material[] { mat };
        }
    }

    private void CreateSupportToGround(Vector3 tilePos, float currentY, Transform parentTile, float rampRise = 0f)
    {
        if (currentY <= 0.01f && rampRise <= 0.01f) return;

        float totalSupportHeight = currentY + 1.5f;
        Vector3 supportPos = new Vector3(tilePos.x, tilePos.y - 0.03f, tilePos.z);

        GameObject supportBlock = new GameObject("Ground_Cliff_Support");
        supportBlock.transform.SetParent(parentTile, false);
        supportBlock.transform.position = supportPos;
        // ÖNEMLİ: Rampanın baktığı yönü (parentTile.rotation) koru ki eğim yönü rampayla %100 aynı olsun!
        supportBlock.transform.rotation = (rampRise > 0.01f) ? parentTile.rotation : Quaternion.identity;

        RockCliffSupportGenerator cliffGen = supportBlock.AddComponent<RockCliffSupportGenerator>();
        cliffGen.BuildCliffMesh(tileSize, totalSupportHeight, supportBlockMaterial, rampRise);
    }
    private void TrySpawnDecoration(Vector3 tileCenterPos, Transform parentTile)
    {
        // 1. Klasik Dekoratif Objeler (Sütun vb.)
        if (decorativePrefabs != null && decorativePrefabs.Length > 0 && Random.value <= decorationChance)
        {
            SpawnSingleEnvironmentItem(decorativePrefabs, tileCenterPos, parentTile, 0.3f);
        }

        // 2. Ağaçlar (Dekoratiften biraz daha sık, kare başına 1-2 adet)
        if (treePrefabs != null && treePrefabs.Length > 0 && Random.value <= treeSpawnChance)
        {
            int count = Random.Range(minTreesPerTile, maxTreesPerTile + 1);
            for (int i = 0; i < count; i++)
            {
                SpawnSingleEnvironmentItem(treePrefabs, tileCenterPos, parentTile, 0.35f);
            }
        }

        // 3. Çiçek ve Çimenler (Yüksek olasılıkla, kare başına 3-7 adet)
        if (foliagePrefabs != null && foliagePrefabs.Length > 0 && Random.value <= foliageSpawnChance)
        {
            int count = Random.Range(minFoliagePerTile, maxFoliagePerTile + 1);
            for (int i = 0; i < count; i++)
            {
                SpawnSingleEnvironmentItem(foliagePrefabs, tileCenterPos, parentTile, 0.42f);
            }
        }
    }

    private void SpawnSingleEnvironmentItem(GameObject[] prefabArray, Vector3 tileCenterPos, Transform parentTile, float spreadFactor)
    {
        int randomIndex = Random.Range(0, prefabArray.Length);
        GameObject prefab = prefabArray[randomIndex];
        if (prefab == null) return;

        float offsetX = Random.Range(-tileSize * spreadFactor, tileSize * spreadFactor);
        float offsetZ = Random.Range(-tileSize * spreadFactor, tileSize * spreadFactor);

        Vector3 spawnPos = new Vector3(tileCenterPos.x + offsetX, tileCenterPos.y, tileCenterPos.z + offsetZ);

        // DEVİRME ÖNLEYİCİ: Prefabın kendi dik durma açısını (örn: X = -90) koru, sadece dünya Y ekseninde döndür!
        Quaternion randomYRot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        Quaternion finalRot = randomYRot * prefab.transform.localRotation;

        GameObject instance = Instantiate(prefab, spawnPos, finalRot, parentTile);

        // YERİN ALTINA GİRME ÖNLEYİCİ: Modelin en alt noktasını bulup tam zemin yüzeyine (tileCenterPos.y) oturt!
        SnapObjectToGround(instance, tileCenterPos.y);
    }

    private void SnapObjectToGround(GameObject obj, float groundY)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;

        // Objenin tüm parçalarının dünyadaki en alt (minimum Y) noktasını bul
        Bounds combinedBounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            combinedBounds.Encapsulate(renderers[i].bounds);
        }

        float bottomY = combinedBounds.min.y;
        float diffY = groundY - bottomY;

        // Eğer objenin altı zeminin altında veya havada kaldıysa tam zemine hizala
        obj.transform.position += new Vector3(0f, diffY, 0f);
    }
    private Quaternion GetEdgeRotation(int x, int z, int maxIndex)
    {
        if (z == maxIndex) return Quaternion.Euler(0f, 0f, 0f);
        if (x == maxIndex) return Quaternion.Euler(0f, 90f, 0f);
        if (z == 0) return Quaternion.Euler(0f, 180f, 0f);
        return Quaternion.Euler(0f, 270f, 0f);
    }

    private Quaternion GetCornerRotation(int x, int z, int maxIndex)
    {
        if (x == maxIndex && z == maxIndex) return Quaternion.Euler(0f, 0f, 0f);
        if (x == maxIndex && z == 0) return Quaternion.Euler(0f, 90f, 0f);
        if (x == 0 && z == 0) return Quaternion.Euler(0f, 180f, 0f);
        return Quaternion.Euler(0f, 270f, 0f);
    }
}
