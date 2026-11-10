using UnityEngine;
using System.Collections.Generic;
using UnityEditor;
using Unity.VisualScripting;

public class ArenaGenerator : MonoBehaviour
{
    //Her bir karenin ne olduðunu takip edebileceðimiz tipler.
  private enum TileType
    {
        Flat,
        RampUp,
        RampDown,
        Jackpot,
        Market
    }

    //Haritadaki her (x,z) karesinni hafýzasý.
    private struct CellData
    {
        public TileType type;
        public int startHeight; // karenin baþladýðý kat(0,1,2,3..)
        public int endHeight;   // karenin bittiði kat(düzlükse startheight ile aynýdýr).
        public float rotationY; // karenin baktýðý yön (0 veya 180 derece)
    }

    [Header("harita ve yükseklik ayarlarý")]
    [SerializeField] private int gridSize = 10;    //10x10 ýzgara
    [SerializeField] private float tileSize = 40f; // her karý 40x40 metre
    [Tooltip("Bir rampanýn çýktýðý metre yüksekliði(rampanýn y boyutu ile ayný olmalý")]
    [SerializeField] private float rampHeight = 4f;
    [SerializeField] private int minHeightLevel = 0; //alt sýnýr katý (0'ýn altýna inemez)
    [SerializeField] private int maxHeightLevel = 3; // üst sýnýr katý (en fazla 3. kata çýkar).

    [Header("ana zemin prefableri")]
    [SerializeField] private GameObject flatTilePrefab; 
    [SerializeField] private GameObject rampTilePrefab;
    [SerializeField] private GameObject jackpotTilePrefab;
    [SerializeField] private GameObject marketCabinPrefab;
    [SerializeField] private float marketYOffset = 0.88f; //prefabin kendi yüksekliði böyle olduðu için
    [Tooltip("Jackpot ve Market arasýndaki minimum kare mesafesi (Örn: 4 kare = 160m)")]
    [SerializeField] private float minJackpotMarketDistance = 4f;

    [Header("Zemin ve Kat Materyalleri")]
    [SerializeField] private Material lowGroundMaterial;     // Kat 0 ve 1 için (rocky_terrain_02)
    [SerializeField] private Material highGroundMaterial;    // Kat 2 ve 3 için (Kar veya üst kat materyali)
    [SerializeField] private Material supportBlockMaterial;  // Ground_Support bloklarý için (rocks_ground_04)
    [Tooltip("Hangi kattan itibaren yüksek kat (kar) materyali kullanýlsýn? (Örn: 2)")]
    [SerializeField] private int highMaterialStartLevel = 2;
    [Header("Çevre duvarlarý")]
    [SerializeField] private GameObject edgeTilePrefab;
    [SerializeField] private GameObject cornerTilePrefab;

    [Header("Dekoratif objeler (Sadece düzlükte)")]
    [SerializeField] private GameObject[] decorativePrefabs;
    [Range(0f, 1f)]
    [Tooltip("0.2 = her düzlükte %20 ihtimalle dekoratif obje çýkar")]
    [SerializeField] private float decorationChance = 0.2f;

    [Header("Seed ayarý")]
    [SerializeField] private int mapSeed = 0;

    // harita planýný sahneye dizmeden önce hafýzada tutacaðýmýz 2 boyutlu tablo.
    private CellData[,] gridPlan;

    private GameObject spawnedMarketInstance;
    private void Start()
    {
        // Online oyunda tüm oyuncularda %100 ayný haritanýn oluþmasý için ortak tohumu (sharedMapSeed) kullan!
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

        // 1.aþama: rampa ve düzlüklerin yükseklik/ geçiþ planýný çýkart
        PlanInnerTiles();

        // 2. aþama: planlanan haritayý sahneye diz
        BuildMapFromPlan();
    }

    // Marketin merkez karesini hafýzada tutalým ki yan karelerine dekor (aðaç/kaya) çýkmasýn
    private Vector2Int marketCenterCoord = new Vector2Int(-99, -99);

    private void PlanInnerTiles()
    {
        bool[,] visited = new bool[gridSize, gridSize];

        // 1. Önce tüm iç haritayý Kat 0'da Düzlük (Flat) olarak baþlat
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

        // 4 Ana Yön: Ýleri (+Z: 0°), Sað (+X: 90°), Geri (-Z: 180°), Sol (-X: 270°)
        Vector2Int[] dirs = new Vector2Int[]
        {
            new Vector2Int(0, 1),   // Ýleri (+Z) -> 0 derece
            new Vector2Int(1, 0),   // Sað (+X)   -> 90 derece
            new Vector2Int(0, -1),  // Geri (-Z)  -> 180 derece
            new Vector2Int(-1, 0)   // Sol (-X)   -> 270 derece
        };
        float[] dirAngles = new float[] { 0f, 90f, 180f, 270f };

        // Üzerinden yeni rampalar dallandýrabileceðimiz aktif düzlüklerin listesi
        List<Vector2Int> activeFlats = new List<Vector2Int>();

        // --- MARKETÝ VE ETRAFINDAKÝ 3x3 DÜZLÜK ALANI EN BAÞTAN REZERVE ET ---
        // Dað sýnýrýndan 1 kare içeride (2 ile gridSize-3 arasý) seçiyoruz ki 3x3 alan daðlara da çarpmasýn
        marketCenterCoord = new Vector2Int(Random.Range(2, gridSize - 2), Random.Range(2, gridSize - 2));
        int marketHeight = minHeightLevel;

        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dz = -1; dz <= 1; dz++)
            {
                Vector2Int mPos = new Vector2Int(marketCenterCoord.x + dx, marketCenterCoord.y + dz);
                visited[mPos.x, mPos.y] = true; // Rampalar bu 3x3 düzlüðün içine girmesin!

                gridPlan[mPos.x, mPos.y] = new CellData
                {
                    type = (dx == 0 && dz == 0) ? TileType.Market : TileType.Flat,
                    startHeight = marketHeight,
                    endHeight = marketHeight,
                    rotationY = (dx == 0 && dz == 0) ? Random.Range(0, 4) * 90f : 0f
                };

                // Marketin etrafýndaki 8 komþu düzlükten dýþarýya doðru rampalar baþlayabilsin
                if (dx != 0 || dz != 0)
                {
                    activeFlats.Add(mPos);
                }
            }
        }

        // Baþlangýç için rastgele ek ana noktalar seç
        for (int i = 0; i < 3; i++)
        {
            Vector2Int startPos = new Vector2Int(Random.Range(2, gridSize - 2), Random.Range(2, gridSize - 2));
            if (!visited[startPos.x, startPos.y])
            {
                visited[startPos.x, startPos.y] = true;
                activeFlats.Add(startPos);
            }
        }

        // 2. Düzlüklerden 4 yöne (Ýleri, Geri, Sað, Sol) rampalar ve yeni katlar inþa et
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

        // 3. KÖR KUYU ÖNLEYÝCÝ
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

        // 4. JACKPOT SEÇÝMÝ (Marketin 3x3 alanýnýn dýþýnda ve Marketten uzakta olacak þekilde)
        List<Vector2Int> farJackpotSpots = new List<Vector2Int>();
        float maxDistFound = -1f;
        Vector2Int farthestSpot = new Vector2Int(1, 1);

        for (int x = 1; x < gridSize - 1; x++)
        {
            for (int z = 1; z < gridSize - 1; z++)
            {
                // Marketin 3x3 düzlük komþuluðunun içine Jackpot koyma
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
    // Bir düzlüðün en az 1 yönden yürüyerek giriþ-çýkýþ yolu (ayný katta düzlük veya kendisine baðlanan rampa) var mý kontrol eder
    private bool HasValidEntryOrExit(int x, int z, Vector2Int[] dirs, float[] dirAngles)
    {
        int myHeight = gridPlan[x, z].startHeight;

        for (int i = 0; i < 4; i++)
        {
            Vector2Int nPos = new Vector2Int(x + dirs[i].x, z + dirs[i].y);
            if (!IsInnerCell(nPos)) continue;

            CellData neighbor = gridPlan[nPos.x, nPos.y];

            // 1. Komþu kare düz bir alansa ve bizimle ayný kattaysa buradan yürüyerek girilip çýkýlabilir!
            if ((neighbor.type == TileType.Flat || neighbor.type == TileType.Jackpot || neighbor.type == TileType.Market)
                && neighbor.startHeight == myHeight)
            {
                return true;
            }

            // 2. Komþu kare bir Rampaysa, rampanýn yönü bizim kareye doðru mu ve yüksekliði bizim kata baðlanýyor mu?
            if (neighbor.type == TileType.RampUp || neighbor.type == TileType.RampDown)
            {
                float angleFromMeToNeighbor = dirAngles[i];
                float angleFromNeighborToMe = (angleFromMeToNeighbor + 180f) % 360f;

                // Rampa bizim kareyle ayný doðrultuda (yan duvarý deðil, aðýz kýsmý bize dönük) ve katýmýzla eþleþiyor mu?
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

    // Kapalý kalan bir çukur karesini, etrafýndaki en yakýn düzlüðün katýna eþitleyerek çýkýþ yolu açar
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

                // 1. DÖRT KÖÞE DAÐI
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

                // 2. DIÞ KENAR DAÐLARI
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

                // 3. ÝÇ ARENA KAROLARI
                CellData cell = gridPlan[x, z];
                int baseLevel = Mathf.Min(cell.startHeight, cell.endHeight);
                float posY = baseLevel * rampHeight;

                Vector3 spawnPos = new Vector3(posX, posY, posZ);
                Quaternion spawnRot = Quaternion.Euler(0f, cell.rotationY, 0f);

                // Bu karonun katýna göre hangi zemin materyalini kullanacaðýný seç
                Material targetSurfaceMat = (baseLevel >= highMaterialStartLevel && highGroundMaterial != null)
                    ? highGroundMaterial
                    : lowGroundMaterial;

                if (cell.type == TileType.Jackpot && jackpotTilePrefab != null)
                {
                    GameObject jackpotTile = Instantiate(jackpotTilePrefab, spawnPos, Quaternion.identity, transform);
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
                    if (baseLevel > 0) CreateSupportToGround(spawnPos, posY, rampTile.transform);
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
    // Kenar daðýnýn Sol (-X) ve Sað (+X) yanýndaki dað karolarýnýn taban yüksekliðini bulur
    private void GetEdgeNeighborHeights(int x, int z, int maxIndex, out float leftY, out float rightY)
    {
        if (z == maxIndex) // Kuzey kenarý (0°)
        {
            leftY = GetAdjacentInnerHeight(x - 1, z, maxIndex) * rampHeight;
            rightY = GetAdjacentInnerHeight(x + 1, z, maxIndex) * rampHeight;
        }
        else if (z == 0) // Güney kenarý (180°)
        {
            leftY = GetAdjacentInnerHeight(x + 1, z, maxIndex) * rampHeight;
            rightY = GetAdjacentInnerHeight(x - 1, z, maxIndex) * rampHeight;
        }
        else if (x == maxIndex) // Doðu kenarý (90°)
        {
            leftY = GetAdjacentInnerHeight(x, z + 1, maxIndex) * rampHeight;
            rightY = GetAdjacentInnerHeight(x, z - 1, maxIndex) * rampHeight;
        }
        else // Batý kenarý (270°)
        {
            leftY = GetAdjacentInnerHeight(x, z - 1, maxIndex) * rampHeight;
            rightY = GetAdjacentInnerHeight(x, z + 1, maxIndex) * rampHeight;
        }
    }

    // Köþe daðýnýn birleþtiði iki kenar daðýnýn taban yüksekliðini bulur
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
    private void CenterMarketOnTile(GameObject marketObj, Vector3 tileSurfacePos)
    {
        if(marketObj.TryGetComponent<BoxCollider>(out BoxCollider box))
        {

            Vector3 worldBoxCenter = marketObj.transform.TransformPoint(box.center);
            Vector3 offsetXZ = new Vector3(tileSurfacePos.x - worldBoxCenter.x, 0f, tileSurfacePos.z - worldBoxCenter.z);
            marketObj.transform.position += offsetXZ;
        }
        //çitlerin havada kalmamasý için zemin yüzeyine oturt
        Vector3 pos = marketObj.transform.position;
        pos.y = tileSurfacePos.y;
        marketObj.transform.position = pos;
    }
    //0 ýn üzerindeki katlar için karonun altýný 0a kadar doldururX

    private void ApplySurfaceMaterial(GameObject tileObj, Material mat)
    {
        if (tileObj == null || mat == null) return;

        MeshRenderer[] renderers = tileObj.GetComponentsInChildren<MeshRenderer>();
        foreach (MeshRenderer mr in renderers)
        {
            // Dað mesh'inin kendi kaya/kar materyallerine kesinlikle dokunma!
            if (mr.GetComponent<MountainWallGenerator>() != null) continue;

            // Eðer bu bir Rampa ise ve 2 alt-yüzeyi (Üst yüzey + Yan duvarlar) varsa:
            // Üst yüzey zemin materyali (yeþil/kar), yan duvarlar ise kaya (support) materyali olsun!
            if (mr.GetComponent<SmoothRampGenerator>() != null && supportBlockMaterial != null && mr.sharedMaterials.Length > 1)
            {
                mr.sharedMaterials = new Material[] { mat, supportBlockMaterial };
            }
            else
            {
                mr.sharedMaterial = mat;
            }
        }
    }

    private void CreateSupportToGround(Vector3 tilePos, float currentY, Transform parentTile)
    {
        if (flatTilePrefab == null || currentY <= 0.01f) return;

        // Karonun 1m'lik kendi yan þeridini de tek parça kaya gibi kapatmak için tam tepe yüzeyin hizasýndan (-0.02f) baþlatýyoruz
        // Geniþliðini de 1.002f yapýyoruz ki üstteki bloðun yan yüzeyiyle Z-fighting (titreme) yapmadan onu örtsün.
        float totalSupportHeight = currentY + 1f;
        Vector3 supportPos = new Vector3(tilePos.x, tilePos.y - 0.02f, tilePos.z);

        GameObject supportBlock = Instantiate(flatTilePrefab, supportPos, Quaternion.identity, parentTile);
        supportBlock.name = "Ground_Support";
        supportBlock.transform.localScale = new Vector3(1.002f, totalSupportHeight - 0.02f, 1.002f);

        if (supportBlockMaterial != null)
        {
            MeshRenderer[] renderers = supportBlock.GetComponentsInChildren<MeshRenderer>();
            foreach (MeshRenderer mr in renderers)
            {
                mr.sharedMaterial = supportBlockMaterial;
            }
        }
    }
    private void TrySpawnDecoration(Vector3 tileCenterPos, Transform parentTile)
    {
        if (decorativePrefabs == null || decorativePrefabs.Length == 0) return;

        //belirlenen yüzde ihtimalle bu düzlüðe dekor koy
        if (Random.value <= decorationChance)
        {
            int randomIndex = Random.Range(0,decorativePrefabs.Length);

            //obje hep karenin tam göbeðinde çýkmasýn diye 40x40 karenin içinde(-12m ile 12m arasý rastgele kaydýr.
            float offsetX = Random.Range(-tileSize * 0.3f, tileSize * 0.3f);
            float offsetZ = Random.Range(-tileSize * 0.3f, tileSize * 0.3f);

            Vector3 decoPos = new Vector3(tileCenterPos.x + offsetX, tileCenterPos.y, tileCenterPos.z + offsetZ);
            Quaternion decoRot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            Instantiate(decorativePrefabs[randomIndex], decoPos, decoRot, parentTile);
        }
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
