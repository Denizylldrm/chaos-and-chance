using UnityEngine;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Jobs;
using UnityEditor;
using Unity.VisualScripting;

// Bu satır ArenaGenerator'ın sahnedeki TÜM scriptlerden ve oyunculardan önce çalışmasını garanti eder!
[DefaultExecutionOrder(-100)]
public class ArenaGenerator : MonoBehaviour
{
    private static readonly HashSet<EntityId> bakedInteractionMeshes = new HashSet<EntityId>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetInteractionMeshCache()
    {
        bakedInteractionMeshes.Clear();
    }

    private enum TileType
    {
        Flat,
        RampUp,
        RampDown,
        Jackpot,
        Market,
        Fountain,
        BossAltar,
        GivingStatue
       
    }

    private struct CellData
    {
        public TileType type;
        public int startHeight;
        public int endHeight;
        public float rotationY;
    }

    [Header("harita ve yükseklik ayarları")]
    [SerializeField] private int gridSize = 10;
    [SerializeField] private float tileSize = 40f;
    [Tooltip("Bir rampanın çıktığı metre yüksekliği(rampanın y boyutu ile aynı olmalı")]
    [SerializeField] private float rampHeight = 4f;
    [SerializeField] private int minHeightLevel = 0;
    [SerializeField] private int maxHeightLevel = 3;

    [Header("ana zemin prefableri")]
    [SerializeField] private GameObject flatTilePrefab;
    [SerializeField] private GameObject rampTilePrefab;
    [SerializeField] private GameObject jackpotTilePrefab;
    [SerializeField] private GameObject healingFountainPrefab;
    [SerializeField] private GameObject BossAltarPrefab;
    [SerializeField] private GameObject givingStatuePrefab;
    [SerializeField] private GameObject marketCabinPrefab;
    [SerializeField] private float marketYOffset = 0.88f;
    [Tooltip("Giriş kapısı +z bakıyorsa 0, +x ise -90, -z ise -180,-x ise 90 gir")]
    [SerializeField] private float marketEntranceYawOffset = 0f;
    [Tooltip("Jackpot ve Market arasındaki minimum kare mesafesi (Örn: 4 kare = 160m)")]
    [SerializeField] private float minJackpotMarketDistance = 4f;

    [Header("Zemin ve Kat Materyalleri")]
    [SerializeField] private Material lowGroundMaterial;
    [SerializeField] private Material highGroundMaterial;
    [SerializeField] private Material supportBlockMaterial;
    [Tooltip("Hangi kattan itibaren yüksek kat (kar) materyali kullanılsın? (Örn: 2)")]
    [SerializeField] private int highMaterialStartLevel = 2;

    [Header("Çevre duvarları")]
    [SerializeField] private GameObject edgeTilePrefab;
    [SerializeField] private GameObject cornerTilePrefab;

    [Header("1. Dekoratif Objeler (Sütun, Kaya vb.)")]
    [SerializeField] private GameObject[] decorativePrefabs;
    [Range(0f, 1f)]
    [SerializeField] private float decorationChance = 0.2f;

    [Header("2. Ağaç Prefableri (Dekoratiften Daha Sık)")]
    [SerializeField] private GameObject[] treePrefabs;
    [Range(0f, 1f)]
    [SerializeField] private float treeSpawnChance = 0.45f;
    [SerializeField] private int minTreesPerTile = 1;
    [SerializeField] private int maxTreesPerTile = 2;
    [SerializeField] private float minTreeScale = 1.6f;
    [SerializeField] private float maxTreeScale = 2.4f;

    [Header("3. Çiçek ve Çimen Prefableri (Yüksek Olasılık)")]
    [SerializeField] private GameObject[] foliagePrefabs;
    [Range(0f, 1f)]
    [SerializeField] private float foliageSpawnChance = 0.85f;
    [SerializeField] private int minFoliagePerTile = 3;
    [SerializeField] private int maxFoliagePerTile = 7;

    [Header("4. Kayalar")]
    [SerializeField] private GameObject[] rockPrefabs;
    [Range(0f, 1f)]
    [SerializeField] private float rockSpawnChance = 0.9f;
    [SerializeField] private int minRocksPerTile = 2;
    [SerializeField] private int maxRocksPerTile = 5;
    [SerializeField] private float minRockScale = 1.0f;
    [SerializeField] private float maxRockScale = 1.8f;
    [Tooltip("kaya,ağaç ve dekorlar arasındaki minimum mesafe")]
    [SerializeField] private float minObstacleSpacing = 8.5f;

    [Header("5. Yoğun Çimenler")]
    [SerializeField] private GameObject[] grassPrefabs;
    [Range(0f, 1f)]
    [SerializeField] private float grassSpawnChance = 1f;
    [SerializeField] private int minGrassPerTile = 10;
    [SerializeField] private int maxGrassPerTile = 20;
    [SerializeField] private float minGrassScale = 0.8f;
    [SerializeField] private float maxGrassScale = 1.4f;

    [Header("6. Yenilebilir Mantarlar")]
    [SerializeField] private GameObject[] mushroomPrefabs;
    [Range(0f, 1f)]
    [SerializeField] private float mushroomSpawnChance = 0.35f;
    [SerializeField] private int minMushroomsPerTile = 1;
    [SerializeField] private int maxMushroomsPerTile = 2;
    [SerializeField] private float minMushroomScale = 0.4f;
    [SerializeField] private float maxMushroomScale = 0.6f;

    [Header("Seed ayarı")]
    [SerializeField] private int mapSeed = 0;

    private CellData[,] gridPlan;
    private GameObject spawnedMarketInstance;
    private Vector2Int marketCenterCoord = new Vector2Int(-99, -99);
    private Vector2Int fountainCoord = new Vector2Int(-99, -99);
    private Vector2Int bossAltarCoord = new Vector2Int(-99, -99);
    private Vector2Int givingStatueCoord = new Vector2Int(-99, -99);

    private void Awake()
    {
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

        PlanInnerTiles();
        // Harita kurulurken sunak ve heykelin çarpışma verilerini işçi iş parçacıklarında hazırla.
        var meshes = new HashSet<EntityId>();
        CollectColliderMeshes(BossAltarPrefab, meshes);
        CollectColliderMeshes(givingStatuePrefab, meshes);
        meshes.ExceptWith(bakedInteractionMeshes);
        if (meshes.Count == 0)
        {
            BuildMapFromPlan(default);
            return;
        }

        var ids = new EntityId[meshes.Count];
        meshes.CopyTo(ids);
        using var meshIds = new NativeArray<EntityId>(ids, Allocator.TempJob);
        var bake = new BakeInteractionMeshes { MeshIds = meshIds }.Schedule(meshIds.Length, 1);
        try
        {
            JobHandle.ScheduleBatchedJobs();
            BuildMapFromPlan(bake);
        }
        finally
        {
            bake.Complete();
        }
        bakedInteractionMeshes.UnionWith(meshes);
    }

    private static void CollectColliderMeshes(GameObject prefab, HashSet<EntityId> meshes)
    {
        if (prefab == null) return;
        foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>())
        {
            Mesh mesh = filter.sharedMesh;
            if (mesh != null && mesh.isReadable && filter.GetComponent<Collider>() == null)
                meshes.Add(mesh.GetEntityId());
        }
    }

    private struct BakeInteractionMeshes : IJobParallelFor
    {
        [ReadOnly] public NativeArray<EntityId> MeshIds;

        public void Execute(int index)
        {
            Physics.BakeMesh(MeshIds[index], false);
        }
    }

    private void PlanInnerTiles()
    {
        bool[,] visited = new bool[gridSize, gridSize];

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

        Vector2Int[] dirs = new Vector2Int[]
        {
            new Vector2Int(0, 1),
            new Vector2Int(1, 0),
            new Vector2Int(0, -1),
            new Vector2Int(-1, 0)
        };
        float[] dirAngles = new float[] { 0f, 90f, 180f, 270f };

        List<Vector2Int> activeFlats = new List<Vector2Int>();

        marketCenterCoord = new Vector2Int(Random.Range(2, gridSize - 2), Random.Range(2, gridSize - 2));
        int marketHeight = minHeightLevel;

        visited[marketCenterCoord.x, marketCenterCoord.y] = true;
        gridPlan[marketCenterCoord.x, marketCenterCoord.y] = new CellData
        {
            type = TileType.Market,
            startHeight = marketHeight,
            endHeight = marketHeight,
            rotationY = Random.Range(0, 4) * 90f
        };
        activeFlats.Add(marketCenterCoord);

        for (int i = 0; i < 3; i++)
        {
            Vector2Int startPos = new Vector2Int(Random.Range(2, gridSize - 2), Random.Range(2, gridSize - 2));
            if (!visited[startPos.x, startPos.y])
            {
                visited[startPos.x, startPos.y] = true;
                activeFlats.Add(startPos);
            }
        }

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

        OrientMarketToOpenSide(dirs, dirAngles);
        List<Vector2Int> farJackpotSpots = new List<Vector2Int>();
        float maxDistFound = -1f;
        Vector2Int farthestSpot = new Vector2Int(1, 1);

        for (int x = 1; x < gridSize - 1; x++)
        {
            for (int z = 1; z < gridSize - 1; z++)
            {
                if (x == marketCenterCoord.x && z == marketCenterCoord.y)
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

        List<Vector2Int> validFountainSports = new List<Vector2Int>();
        for(int x = 1; x < gridSize - 1; x++)
        {
            for(int z = 1; z < gridSize -1; z++)
            {
                if (x == marketCenterCoord.x && z == marketCenterCoord.y)
                    continue;
                CellData c = gridPlan[x, z];
                bool isvalidFlat = (c.type == TileType.Flat && HasValidEntryOrExit(x, z, dirs, dirAngles));
                bool isRamp = (c.type == TileType.RampUp || c.type == TileType.RampDown);

                if (isvalidFlat || isRamp)
                {
                    validFountainSports.Add(new Vector2Int(x, z));
                }
            }
        }
        if (validFountainSports.Count > 0)
        {
            int fIndex = Random.Range(0, validFountainSports.Count);
            fountainCoord = validFountainSports[fIndex];
            validFountainSports.RemoveAt(fIndex);

            if (validFountainSports.Count > 0)
            {
                int bIndex = Random.Range(0, validFountainSports.Count);
                bossAltarCoord = validFountainSports[bIndex];
                validFountainSports.RemoveAt(bIndex); // Boss Altar karesini de çıkar ki çakışmasın
            }

            if (validFountainSports.Count > 0)
            {
                givingStatueCoord = validFountainSports[Random.Range(0, validFountainSports.Count)];
            }
        }
    }

    private bool IsInnerCell(Vector2Int pos)
    {
        return pos.x >= 1 && pos.x < gridSize - 1 && pos.y >= 1 && pos.y < gridSize - 1;
    }

    private bool HasValidEntryOrExit(int x, int z, Vector2Int[] dirs, float[] dirAngles)
    {
        int myHeight = gridPlan[x, z].startHeight;

        for (int i = 0; i < 4; i++)
        {
            Vector2Int nPos = new Vector2Int(x + dirs[i].x, z + dirs[i].y);
            if (!IsInnerCell(nPos)) continue;

            CellData neighbor = gridPlan[nPos.x, nPos.y];

            if ((neighbor.type == TileType.Flat || neighbor.type == TileType.Jackpot || neighbor.type == TileType.Market)
                && neighbor.startHeight == myHeight)
            {
                return true;
            }

            if (neighbor.type == TileType.RampUp || neighbor.type == TileType.RampDown)
            {
                float angleFromMeToNeighbor = dirAngles[i];
                float angleFromNeighborToMe = (angleFromMeToNeighbor + 180f) % 360f;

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
    private void OrientMarketToOpenSide(Vector2Int[] dirs, float[] dirAngles)
    {
        int mx = marketCenterCoord.x;
        int mz = marketCenterCoord.y;
        int marketHeight = gridPlan[mx, mz].startHeight;

        List<float> openAngles = new List<float>();

        for (int i = 0; i < 4; i++)
        {
            Vector2Int nPos = new Vector2Int(mx + dirs[i].x, mz + dirs[i].y);
            if (!IsInnerCell(nPos)) continue;

            CellData neighbor = gridPlan[nPos.x, nPos.y];

            // 1. Komşu aynı yükseklikte düz bir kare ise açık kabul et
            if ((neighbor.type == TileType.Flat || neighbor.type == TileType.Jackpot)
                && neighbor.startHeight == marketHeight)
            {
                openAngles.Add(dirAngles[i]);
                continue;
            }

            // 2. Komşu rampa ise ve doğrudan market yüksekliğine bağlanıyorsa açık kabul et
            if (neighbor.type == TileType.RampUp || neighbor.type == TileType.RampDown)
            {
                float angleFromMarketToNeighbor = dirAngles[i];
                float angleFromNeighborToMarket = (angleFromMarketToNeighbor + 180f) % 360f;

                bool connectsFromStart = Mathf.Abs(Mathf.DeltaAngle(neighbor.rotationY, angleFromMarketToNeighbor)) < 5f && neighbor.startHeight == marketHeight;
                bool connectsFromEnd = Mathf.Abs(Mathf.DeltaAngle(neighbor.rotationY, angleFromNeighborToMarket)) < 5f && neighbor.endHeight == marketHeight;

                if (connectsFromStart || connectsFromEnd)
                {
                    openAngles.Add(dirAngles[i]);
                }
            }
        }

        if (openAngles.Count > 0)
        {
            float chosenAngle = openAngles[Random.Range(0, openAngles.Count)];
            gridPlan[mx, mz].rotationY = (chosenAngle + marketEntranceYawOffset + 360f) % 360f;
        }
    }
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

    private void BuildMapFromPlan(JobHandle colliderBake)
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

                // Awake, MeshCollider.sharedMesh atamadan önce hazırlığın bitmiş olması gerekir.
                if ((x == bossAltarCoord.x && z == bossAltarCoord.y) ||
                    (x == givingStatueCoord.x && z == givingStatueCoord.y))
                    colliderBake.Complete();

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

                Material targetSurfaceMat = (baseLevel >= highMaterialStartLevel && highGroundMaterial != null)
                    ? highGroundMaterial
                    : lowGroundMaterial;

                if (cell.type == TileType.Jackpot && jackpotTilePrefab != null)
                {
                    // 1) Altına normal zemin karosunu koy ve zemin materyalini (toprak/kar) eksiksiz uygula!
                    if (flatTilePrefab != null)
                    {
                        GameObject baseFlat = Instantiate(flatTilePrefab, spawnPos, Quaternion.identity, transform);
                        ApplySurfaceMaterial(baseFlat, targetSurfaceMat);
                        if (baseLevel > 0) CreateSupportToGround(spawnPos, posY, baseFlat.transform);
                    }

                    // 2) Jackpot prefabını oluştur, içindeki ekstra zemin parçasını temizle ki havadan kare zemin inmesin,
                    //    ve Jackpot'un kendi prefab materyaline ASLA dokunma!
                    GameObject jackpotTile = Instantiate(jackpotTilePrefab, spawnPos, Quaternion.identity, transform);
                    IsolateJackpotMachineFromTileBase(jackpotTile, flatTilePrefab != null, targetSurfaceMat);

                    if (baseLevel > 0 && flatTilePrefab == null)
                    {
                        CreateSupportToGround(spawnPos, posY, jackpotTile.transform);
                    }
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
                    CreateSupportToGround(spawnPos, posY, rampTile.transform, rampHeight);

                    // Çeşme bu rampaya denk geldiyse rampanın tam orta yüksekliğine (+rampHeight * 0.5f) yerleştir
                    if (x == fountainCoord.x && z == fountainCoord.y && healingFountainPrefab != null)
                    {
                        Vector3 rampMidPos = new Vector3(spawnPos.x, posY + (rampHeight * 0.5f), spawnPos.z);
                        GameObject fountainObj = Instantiate(healingFountainPrefab, rampMidPos, Quaternion.identity, rampTile.transform);
                        SnapObjectToGround(fountainObj, rampMidPos.y);
                    }
                    else if (x == bossAltarCoord.x && z == bossAltarCoord.y && BossAltarPrefab != null)
                    {
                        Vector3 rampMidPos = new Vector3(spawnPos.x, posY + (rampHeight * 0.5f), spawnPos.z);
                        GameObject altarObj = Instantiate(BossAltarPrefab, rampMidPos, Quaternion.identity, rampTile.transform);
                        SnapObjectToGround(altarObj, rampMidPos.y);
                    }
                    else if (x == givingStatueCoord.x && z == givingStatueCoord.y && givingStatuePrefab != null)
                    {
                        Vector3 rampMidPos = new Vector3(spawnPos.x, posY + (rampHeight * 0.5f), spawnPos.z);
                        GameObject statueObj = Instantiate(givingStatuePrefab, rampMidPos, Quaternion.identity, rampTile.transform);
                        SnapObjectToGround(statueObj, rampMidPos.y);
                    }
                    else 
                    {
                        TrySpawnRampDecorations(spawnPos, rampTile.transform);
                    }
                }
                else if (cell.type == TileType.Flat && flatTilePrefab != null)
                {
                    GameObject flatTile = Instantiate(flatTilePrefab, spawnPos, Quaternion.identity, transform);
                    ApplySurfaceMaterial(flatTile, targetSurfaceMat);
                    if (baseLevel > 0) CreateSupportToGround(spawnPos, posY, flatTile.transform);

                    // Çeşme bu düzlüğe denk geldiyse buraya çeşmeyi koy (içine ağaç/kaya çıkmasın diye dekoru atla)
                    if (x == fountainCoord.x && z == fountainCoord.y && healingFountainPrefab != null)
                    {
                        GameObject fountainObj = Instantiate(healingFountainPrefab, spawnPos, Quaternion.identity, flatTile.transform);
                        SnapObjectToGround(fountainObj, spawnPos.y);
                    }
                    else if (x == bossAltarCoord.x && z == bossAltarCoord.y && BossAltarPrefab != null)
                    {
                        GameObject altarObj = Instantiate(BossAltarPrefab, spawnPos, Quaternion.identity, flatTile.transform);
                        SnapObjectToGround(altarObj, spawnPos.y);
                    }
                    else if (x == givingStatueCoord.x && z == givingStatueCoord.y && givingStatuePrefab != null)
                    {
                        GameObject statueObj = Instantiate(givingStatuePrefab, spawnPos, Quaternion.identity, flatTile.transform);
                        SnapObjectToGround(statueObj, spawnPos.y);
                    }
                    else 
                    {
                        TrySpawnDecoration(spawnPos, flatTile.transform);
                    }
                }
            }
        }
        OptimizeStaticMapBatching();
    }

    // Jackpot prefabının içinde gömülü duran 40x40m düz zemin objesini bulur ve gizler (altında zaten gerçek baseFlat var).
    // Eğer JackpotMachine bileşeni en üstteki karo objesindeyse ve altındaki zeminle beraber uçmaya çalışıyorsa,
    // sadece makineyi uçuracak şekilde zemin parçasını ayırır. Makinenin kendi materyaline ASLA dokunmaz!
    private void IsolateJackpotMachineFromTileBase(GameObject jackpotInstance, bool hasDedicatedBaseFlat, Material groundMat)
    {
        if (jackpotInstance == null) return;

        MeshRenderer[] renderers = jackpotInstance.GetComponentsInChildren<MeshRenderer>(true);
        foreach (MeshRenderer mr in renderers)
        {
            if (mr == null) continue;
            string n = mr.gameObject.name.ToLowerInvariant();

            // Makine gövdesi, kolu, ekranı veya paraşütü ise materyaline ve kendisine dokunma!
            if (n.Contains("plane010") || n.Contains("slot") || n.Contains("lever") ||
                n.Contains("handle") || n.Contains("kol") || n.Contains("jackpotreels") ||
                n.Contains("parachute") || n.Contains("psphere") || n.Contains("untitled"))
            {
                continue;
            }

            // Eğer bu parça geniş zemin karosuysa (boyutu > 12 metre ise):
            if (mr.bounds.size.x > 12f || mr.bounds.size.z > 12f || n.Contains("tile") || n.Contains("ground") || n.Contains("floor") || n.Contains("cube"))
            {
                if (hasDedicatedBaseFlat)
                {
                    // Altına zaten gerçek zemin (baseFlat) koyduğumuz için prefab içindeki kopya zemini kapatıyoruz!
                    // Böylece paraşütle inerken etrafında dev bir kare yüzey ASLA olmaz!
                    if (mr.gameObject == jackpotInstance)
                    {
                        mr.enabled = false;
                        Collider c = mr.GetComponent<Collider>();
                        if (c != null) c.enabled = false;
                    }
                    else
                    {
                        mr.gameObject.SetActive(false);
                    }
                }
                else if (groundMat != null)
                {
                    mr.sharedMaterials = new Material[] { groundMat };
                }
            }
        }
    }

    private void GetEdgeNeighborHeights(int x, int z, int maxIndex, out float leftY, out float rightY)
    {
        if (z == maxIndex)
        {
            leftY = GetAdjacentInnerHeight(x - 1, z, maxIndex) * rampHeight;
            rightY = GetAdjacentInnerHeight(x + 1, z, maxIndex) * rampHeight;
        }
        else if (z == 0)
        {
            leftY = GetAdjacentInnerHeight(x + 1, z, maxIndex) * rampHeight;
            rightY = GetAdjacentInnerHeight(x - 1, z, maxIndex) * rampHeight;
        }
        else if (x == maxIndex)
        {
            leftY = GetAdjacentInnerHeight(x, z + 1, maxIndex) * rampHeight;
            rightY = GetAdjacentInnerHeight(x, z - 1, maxIndex) * rampHeight;
        }
        else
        {
            leftY = GetAdjacentInnerHeight(x, z - 1, maxIndex) * rampHeight;
            rightY = GetAdjacentInnerHeight(x, z + 1, maxIndex) * rampHeight;
        }
    }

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

    private void CenterMarketOnTile(GameObject marketObj, Vector3 tileSurfacePos)
    {
        if (marketObj.TryGetComponent<BoxCollider>(out BoxCollider box))
        {
            Vector3 worldBoxCenter = marketObj.transform.TransformPoint(box.center);
            Vector3 offsetXZ = new Vector3(tileSurfacePos.x - worldBoxCenter.x, 0f, tileSurfacePos.z - worldBoxCenter.z);
            marketObj.transform.position += offsetXZ;
        }

        // Alt temel tahtasının zeminin altında kalıp karakterin takılmaması için 0.15f aşağı indiriyoruz
        Vector3 pos = marketObj.transform.position;
        pos.y = tileSurfacePos.y + marketYOffset - 0.15f;
        marketObj.transform.position = pos;
    }

    private void ApplySurfaceMaterial(GameObject tileObj, Material mat)
    {
        if (tileObj == null || mat == null) return;

        MeshRenderer[] renderers = tileObj.GetComponentsInChildren<MeshRenderer>();
        foreach (MeshRenderer mr in renderers)
        {
            if (mr == null) continue;
            // Dağların, Kaya Yamaçlarının ve Jackpot Makinesinin kendi materyallerine ASLA dokunma!
            if (mr.GetComponent<MountainWallGenerator>() != null) continue;
            if (mr.GetComponent<RockCliffSupportGenerator>() != null) continue;
            if (mr.GetComponentInParent<JackpotMachine>() != null) continue;

            string n = mr.gameObject.name.ToLowerInvariant();
            if (n.Contains("plane010") || n.Contains("slot") || n.Contains("lever") ||
                n.Contains("parachute") || n.Contains("psphere") || n.Contains("untitled"))
                continue;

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
        supportBlock.transform.rotation = (rampRise > 0.01f) ? parentTile.rotation : Quaternion.identity;

        RockCliffSupportGenerator cliffGen = supportBlock.AddComponent<RockCliffSupportGenerator>();
        cliffGen.BuildCliffMesh(tileSize, totalSupportHeight, supportBlockMaterial, rampRise);
    }

    private void TrySpawnDecoration(Vector3 tileCenterPos, Transform parentTile)
    {
        List<Vector3> placedSolidPositions = new List<Vector3>();

        if (decorativePrefabs != null && decorativePrefabs.Length > 0 && Random.value <= decorationChance)
        {
            SpawnSingleEnvironmentItem(decorativePrefabs, tileCenterPos, parentTile, 0.32f, 1f, 1f, 0f, false, placedSolidPositions, minObstacleSpacing);
        }

        if (treePrefabs != null && treePrefabs.Length > 0 && Random.value <= treeSpawnChance)
        {
            int count = Random.Range(minTreesPerTile, maxTreesPerTile + 1);
            for (int i = 0; i < count; i++)
            {
                SpawnSingleEnvironmentItem(treePrefabs, tileCenterPos, parentTile, 0.35f, minTreeScale, maxTreeScale, 0f, false, placedSolidPositions, minObstacleSpacing);
            }
        }

        if (rockPrefabs != null && rockPrefabs.Length > 0 && Random.value <= rockSpawnChance)
        {
            int count = Random.Range(minRocksPerTile, maxRocksPerTile + 1);
            for (int i = 0; i < count; i++)
            {
                SpawnSingleEnvironmentItem(rockPrefabs, tileCenterPos, parentTile, 0.28f, minRockScale, maxRockScale, -0.15f, true, placedSolidPositions, minObstacleSpacing);
            }
        }

        if (foliagePrefabs != null && foliagePrefabs.Length > 0 && Random.value <= foliageSpawnChance)
        {
            int count = Random.Range(minFoliagePerTile, maxFoliagePerTile + 1);
            for (int i = 0; i < count; i++)
            {
                SpawnSingleEnvironmentItem(foliagePrefabs, tileCenterPos, parentTile, 0.45f, 1f, 1f);
            }
        }
        if (grassPrefabs != null && grassPrefabs.Length > 0 && Random.value <= grassSpawnChance)
        {
            int count = Random.Range(minGrassPerTile, maxGrassPerTile + 1);
            for (int i = 0; i < count; i++)
            {
                SpawnSingleEnvironmentItem(grassPrefabs, tileCenterPos, parentTile, 0.45f, minGrassScale, maxGrassScale);
            }
        }
        if (mushroomPrefabs != null && mushroomPrefabs.Length > 0 && Random.value <= mushroomSpawnChance)
        {
            int count = Random.Range(minMushroomsPerTile, maxMushroomsPerTile + 1);
            for (int i = 0; i < count; i++)
            {
                SpawnSingleEnvironmentItem(mushroomPrefabs, tileCenterPos, parentTile, 0.42f, minMushroomScale, maxMushroomScale, -0.02f, false, placedSolidPositions, 2.5f);
            }
        }
    }
    private void TrySpawnRampDecorations(Vector3 tileCenterPos, Transform rampTile)
    {
        Physics.SyncTransforms();

        Collider[] rampColliders = rampTile.GetComponentsInChildren<Collider>();
        if (rampColliders.Length == 0) return;

        // Dekor, ağaç ve kayaların birbirine girmesini engelleyen ortak liste
        List<Vector3> placedSolidPositions = new List<Vector3>();

        if (decorativePrefabs != null && decorativePrefabs.Length > 0 && Random.value <= decorationChance)
        {
            SpawnSingleRampItem(decorativePrefabs, tileCenterPos, rampTile, rampColliders, 0.28f, 1f, 1f, -0.25f, false, placedSolidPositions, minObstacleSpacing);
        }

        if (treePrefabs != null && treePrefabs.Length > 0 && Random.value <= treeSpawnChance)
        {
            int count = Random.Range(minTreesPerTile, maxTreesPerTile + 1);
            for (int i = 0; i < count; i++)
            {
                SpawnSingleRampItem(treePrefabs, tileCenterPos, rampTile, rampColliders, 0.30f, minTreeScale, maxTreeScale, -0.35f, false, placedSolidPositions, minObstacleSpacing);
            }
        }

        if (rockPrefabs != null && rockPrefabs.Length > 0 && Random.value <= rockSpawnChance)
        {
            int count = Random.Range(minRocksPerTile, maxRocksPerTile + 1);
            for (int i = 0; i < count; i++)
            {
                SpawnSingleRampItem(rockPrefabs, tileCenterPos, rampTile, rampColliders, 0.28f, minRockScale, maxRockScale, -0.35f, true, placedSolidPositions, minObstacleSpacing);
            }
        }

        // Çiçekler ve çimenler placedPositions = null aldığı için taş/ağaç dipleriyle çakışabilir
        if (foliagePrefabs != null && foliagePrefabs.Length > 0 && Random.value <= foliageSpawnChance)
        {
            int count = Random.Range(minFoliagePerTile, maxFoliagePerTile + 1);
            for (int i = 0; i < count; i++)
            {
                SpawnSingleRampItem(foliagePrefabs, tileCenterPos, rampTile, rampColliders, 0.42f, 1f, 1f, -0.06f);
            }
        }

        // Not: Ayrı grassPrefabs dizisi eklemediysen aşağıdaki if bloğunu silebilirsin
        if (grassPrefabs != null && grassPrefabs.Length > 0 && Random.value <= grassSpawnChance)
        {
            int count = Random.Range(minGrassPerTile, maxGrassPerTile + 1);
            for (int i = 0; i < count; i++)
            {
                SpawnSingleRampItem(grassPrefabs, tileCenterPos, rampTile, rampColliders, 0.42f, minGrassScale, maxGrassScale, -0.06f);
            }
        }
        if (mushroomPrefabs != null && mushroomPrefabs.Length > 0 && Random.value <= mushroomSpawnChance)
        {
            int count = Random.Range(minMushroomsPerTile, maxMushroomsPerTile + 1);
            for (int i = 0; i < count; i++)
            {
                SpawnSingleRampItem(mushroomPrefabs, tileCenterPos, rampTile, rampColliders, 0.40f, minMushroomScale, maxMushroomScale, -0.04f, false, placedSolidPositions, 2.5f);
            }
        }
    }

    private void SpawnSingleRampItem(
        GameObject[] prefabArray,
        Vector3 tileCenterPos,
        Transform rampTile,
        Collider[] rampColliders,
        float spreadFactor,
        float minScale = 1f,
        float maxScale = 1f,
        float ySinkOffset = -0.1f,
        bool ensureSolidCollider = false,
        List<Vector3> placedPositions = null,
        float minSpacing = 0f)
    {
        GameObject prefab = prefabArray[Random.Range(0, prefabArray.Length)];
        if (prefab == null) return;

        bool foundSpot = false;
        RaycastHit bestHit = default;
        int maxAttempts = (placedPositions != null && minSpacing > 0f) ? 15 : 5;
        float minSpacingSqr = minSpacing * minSpacing;

        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            float offsetX = Random.Range(-tileSize * spreadFactor, tileSize * spreadFactor);
            float offsetZ = Random.Range(-tileSize * spreadFactor, tileSize * spreadFactor);
            Vector3 candidateXZ = new Vector3(tileCenterPos.x + offsetX, tileCenterPos.y, tileCenterPos.z + offsetZ);

            // Katı objeler arası çakışma kontrolü
            if (placedPositions != null && minSpacing > 0f)
            {
                bool overlaps = false;
                for (int i = 0; i < placedPositions.Count; i++)
                {
                    float dx = candidateXZ.x - placedPositions[i].x;
                    float dz = candidateXZ.z - placedPositions[i].z;
                    if ((dx * dx + dz * dz) < minSpacingSqr)
                    {
                        overlaps = true;
                        break;
                    }
                }
                if (overlaps) continue;
            }

            // Rampanın yürünebilir eğimli yüzeyini bulmak için Raycast
            Ray downRay = new Ray(new Vector3(candidateXZ.x, tileCenterPos.y + rampHeight + 10f, candidateXZ.z), Vector3.down);
            bool hitSurface = false;
            float highestY = float.MinValue;

            foreach (Collider col in rampColliders)
            {
                if (col == null || !col.enabled) continue;
                if (col.GetComponent<RockCliffSupportGenerator>() != null) continue;

                if (col.Raycast(downRay, out RaycastHit hit, rampHeight + 25f))
                {
                    // Yan dik duvarları atla, sadece yürünebilir üst yüzeyi kabul et
                    if (hit.normal.y < 0.5f) continue;

                    if (hit.point.y > highestY)
                    {
                        highestY = hit.point.y;
                        bestHit = hit;
                        hitSurface = true;
                    }
                }
            }

            if (hitSurface)
            {
                foundSpot = true;
                break;
            }
        }

        if (!foundSpot) return;
        if (placedPositions != null) placedPositions.Add(bestHit.point);

        // Eğime tam oturan rotasyon
        // 1. Önce dik (eğimsiz) halde oluşturup taban-pivot mesafesini doğru ölç
        Quaternion uprightRot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * prefab.transform.localRotation;
        GameObject instance = Instantiate(prefab, bestHit.point, uprightRot, rampTile);

        float randomScale = Random.Range(minScale, maxScale);
        instance.transform.localScale = prefab.transform.localScale * randomScale;

        float pivotToBottom = 0f;
        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            Bounds combinedBounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                combinedBounds.Encapsulate(renderers[i].bounds);
            }
            pivotToBottom = instance.transform.position.y - combinedBounds.min.y;
        }

        // 2. Şimdi rampa eğimine yatır ve rampanın yüzey normali boyunca tam oturt
        Quaternion slopeRot = Quaternion.FromToRotation(Vector3.up, bestHit.normal);
        instance.transform.rotation = slopeRot * uprightRot;
        instance.transform.position = bestHit.point + bestHit.normal * (pivotToBottom + ySinkOffset);

        if (ensureSolidCollider)
        {
            MeshFilter[] meshFilters = instance.GetComponentsInChildren<MeshFilter>();
            foreach (MeshFilter mf in meshFilters)
            {
                if (mf.sharedMesh == null) continue;

                Collider existingCol = mf.GetComponent<Collider>();
                if (existingCol == null)
                {
                    MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }
                else
                {
                    existingCol.isTrigger = false;
                }
            }
        }
    }
    private void SpawnSingleEnvironmentItem(
         GameObject[] prefabArray,
         Vector3 tileCenterPos,
         Transform parentTile,
         float spreadFactor,
         float minScale = 1f,
         float maxScale = 1f,
         float ySinkOffset = 0f,
         bool ensureSolidCollider = false,
         List<Vector3> placedPositions = null,
         float minSpacing = 0f)
    {
        int randomIndex = Random.Range(0, prefabArray.Length);
        GameObject prefab = prefabArray[randomIndex];
        if (prefab == null) return;

        Vector3 spawnPos = Vector3.zero;
        bool foundValidSpot = false;
        int maxAttempts = (placedPositions != null && minSpacing > 0f) ? 15 : 1;
        float minSpacingSqr = minSpacing * minSpacing;

        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            float offsetX = Random.Range(-tileSize * spreadFactor, tileSize * spreadFactor);
            float offsetZ = Random.Range(-tileSize * spreadFactor, tileSize * spreadFactor);
            Vector3 candidatePos = new Vector3(tileCenterPos.x + offsetX, tileCenterPos.y, tileCenterPos.z + offsetZ);

            bool overlaps = false;
            if (placedPositions != null && minSpacing > 0f)
            {
                for (int i = 0; i < placedPositions.Count; i++)
                {
                    float dx = candidatePos.x - placedPositions[i].x;
                    float dz = candidatePos.z - placedPositions[i].z;
                    if ((dx * dx + dz * dz) < minSpacingSqr)
                    {
                        overlaps = true;
                        break;
                    }
                }
            }

            if (!overlaps)
            {
                spawnPos = candidatePos;
                foundValidSpot = true;
                break;
            }
        }

        if (!foundValidSpot) return;
        if (placedPositions != null) placedPositions.Add(spawnPos);

        Quaternion randomYRot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        Quaternion finalRot = randomYRot * prefab.transform.localRotation;

        GameObject instance = Instantiate(prefab, spawnPos, finalRot, parentTile);

        float randomScale = Random.Range(minScale, maxScale);
        instance.transform.localScale = prefab.transform.localScale * randomScale;

        SnapObjectToGround(instance, tileCenterPos.y + ySinkOffset);

        if (ensureSolidCollider)
        {
            MeshFilter[] meshFilters = instance.GetComponentsInChildren<MeshFilter>();
            foreach (MeshFilter mf in meshFilters)
            {
                if (mf.sharedMesh == null) continue;

                Collider existingCol = mf.GetComponent<Collider>();
                if (existingCol == null)
                {
                    MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }
                else
                {
                    existingCol.isTrigger = false;
                }
            }
        }
    }

    private void SnapObjectToGround(GameObject obj, float groundY)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;

        Bounds combinedBounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            combinedBounds.Encapsulate(renderers[i].bounds);
        }

        float bottomY = combinedBounds.min.y;
        float diffY = groundY - bottomY;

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

    private void OptimizeStaticMapBatching()
    {
        int foliageLayer = LayerMask.NameToLayer("Foliage");
        List<GameObject> staticTargets = new List<GameObject>();
        HashSet<string> unreadableMeshes = new HashSet<string>();

        MeshRenderer[] renderers = GetComponentsInChildren<MeshRenderer>(false);

        foreach (MeshRenderer mr in renderers)
        {
            if (mr == null || !mr.enabled) continue;
            GameObject go = mr.gameObject;

            // 1. Rüzgarla sallanan çim/çiçek katmanını atla
            if (foliageLayer != -1 && go.layer == foliageLayer) continue;

            // 2. Animasyonlu, fizikli veya hareketli (Jackpot/Hologram vb.) objeleri atla
            if (go.GetComponentInParent<Animator>() != null) continue;
            if (go.GetComponentInParent<Rigidbody>() != null) continue;
            if (go.name.Contains("Jackpot") || go.name.Contains("Hologram")) continue;
            if (go.GetComponentInParent<EdibleMushroom>() != null) continue;

            // 3. Rüzgar shader'ı kullanan materyalleri atla (vertex animasyonu bozulmasın)
            bool usesWindShader = false;
            Material[] mats = mr.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] != null && mats[i].shader != null &&
                    (mats[i].shader.name.Contains("Foliage") || mats[i].shader.name.Contains("Wind")))
                {
                    usesWindShader = true;
                    break;
                }
            }
            if (usesWindShader) continue;

            MeshFilter mf = go.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;

            // 4. Read/Write kapalıysa Unity bunu birleştiremez; hangileri olduğunu raporla
            if (!mf.sharedMesh.isReadable)
            {
                unreadableMeshes.Add(mf.sharedMesh.name);
                continue;
            }

            staticTargets.Add(go);
        }

        if (staticTargets.Count > 0)
        {
            StaticBatchingUtility.Combine(staticTargets.ToArray(), gameObject);
        }

        Debug.Log($"[ArenaGenerator] Static Batching tamamlandı: {staticTargets.Count} obje birleştirildi.");

        if (unreadableMeshes.Count > 0)
        {
            Debug.LogWarning("[ArenaGenerator] Read/Write kapalı olduğu için birleştirilemeyen mesh'ler: " +
                             string.Join(", ", unreadableMeshes));
        }

    }
}
