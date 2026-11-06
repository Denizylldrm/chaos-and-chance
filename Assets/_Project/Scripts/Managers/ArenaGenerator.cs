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
        Jackpot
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
        Random.InitState(seed);
        gridPlan = new CellData[gridSize, gridSize];

        // 1.aþama: rampa ve düzlüklerin yükseklik/ geçiþ planýný çýkart
        PlanInnerTiles();

        // 2. aþama: planlanan haritayý sahneye diz
        BuildMapFromPlan();
    }

    private void PlanInnerTiles()
    {
        //jackpotu sadece düzlüklerin üzerine koyabilmek için uygun düzlük koordinatýný tutacaðýmýz liste
        List<Vector2Int> validFlatSpots = new List<Vector2Int>();

        //dýþ kenarlar(0 ve gridsize -1) duvar olduðu için iç alaný(1den gridsize -2'ye kadar) planlýyoruz.
        for (int x = 1; x < gridSize - 1; x++)
        {
            // her þeride alt sýnýrdan ve düzlük olarak baþlýyoruz.
            int currentHeight = minHeightLevel;
            TileType previousType = TileType.Flat;

            for(int z = 1; z < gridSize - 1; z++)
            {
                CellData cell = new CellData();
                bool isLastInnerCell = (z == gridSize - 2);
                //kural 1: haritanýn ilk veya son karesiyse, rampa duvara çarpmasýn diye mecburi düzlük olur
                if(z == 1 || isLastInnerCell)
                {
                    cell.type = TileType.Flat;
                }
                //kural 2: bir önceki kare yukarý rampa ise ya rampayý uzatýr yada üst noktada düzlük olur.
                else if(previousType == TileType.RampUp)
                {
                    //üst sýnýra ulaþtýysa rampa devam edemez mecburi düzlük olur
                    if(currentHeight >= maxHeightLevel)
                    {
                        cell.type = TileType.Flat;
                    }
                    else
                    {
                        //%40 ihtimalle rampayý uzat, %60 ihtimalle düzlüðe çýk
                        cell.type = (Random.value <0.4f) ? TileType.RampUp : TileType.Flat;
                    }
                }
                //kural 3: bir önceki kare aþaðý rampa ise ya iniþi uzatýr yada düzlük olur
                else if(previousType == TileType.RampDown)
                {
                    // alt sýnýra indiysek daha fazla inemez, mecburi düzlük olur
                    if(currentHeight <= minHeightLevel)
                    {
                        cell.type = TileType.Flat;
                    }
                    else
                    {
                        //%40 ihtimalle iniþ rampasýný uzat, %60 ihtimalle düzlüðe geç
                        cell.type = (Random.value <0.4f) ? TileType.RampDown : TileType.Flat;
                    }
                }
                //kural 4: bir önceki kare düzlük ise düz devam edebilir yada rampa gelebilir
                else if(previousType == TileType.Flat)
                {
                    bool canGoUp = currentHeight < maxHeightLevel;
                    bool canGoDown = currentHeight > maxHeightLevel;

                    float roll = Random.value; //0.0 ile 1.0 arasý zar at

                    if(roll <0.5f) //%50 ihtimalle düzlük devam etsin
                    {
                        cell.type = TileType.Flat;
                    }
                    else if(roll <0.75 && canGoUp) // %25 ihtimalle yukarý rampa baþlasýn
                    {
                        cell.type = TileType.RampUp;
                    }
                    else if (canGoDown) // kalan ihtimalde inebiliyorsa aþaðý rampa baþlasýn
                    {
                        cell.type = TileType.RampDown;
                    }
                    else
                    {
                        cell.type = TileType.Flat;
                    }
                }
                //seçilen tipe göre kat yüksekliðini ve yönünü kaydet
                if(cell.type == TileType.Flat)
                {
                    cell.startHeight = currentHeight;
                    cell.endHeight = currentHeight;
                    cell.rotationY = 0f;

                    // burasý bir düzlük olduðu için jackpot buraya düþebilir, listeye ekle
                    validFlatSpots.Add(new Vector2Int(x, z));
                }
                else if(cell.type == TileType.RampUp)
                {
                    cell.startHeight = currentHeight;
                    currentHeight++; // bir üst kata çýktýk
                    cell.endHeight = currentHeight;
                    cell.rotationY = 0f; // ileri (+z) yönünde rampa
                }
                else if(cell.type == TileType.RampDown)
                {
                    cell.startHeight = currentHeight;
                    currentHeight--; //bir alt kata indik
                    cell.endHeight = currentHeight;
                    cell.rotationY = 180f;// rampayý 180 derece çevirerek iniþ rampasý oluyor
                }

                gridPlan[x,z] = cell;
                previousType = cell.type;
            }
            // oluþan tüm düzlüklerin arasýndan rastgele birini seçip jackpot ilan et
         
        }
   if(validFlatSpots.Count > 0)
            {
                int randomIndex =  Random.Range(0,validFlatSpots.Count);
                Vector2Int chosenSpot = validFlatSpots[randomIndex];
                gridPlan[chosenSpot.x, chosenSpot.y].type = TileType.Jackpot;
            }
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

                //1. dört köþe duvarý (y=0 hizasýnda sabit)
                if(isXEdge && isZEdge)
                {
                    if(cornerTilePrefab != null)
                    {
                        Quaternion cornerRot = GetCornerRotation(x, z, maxIndex); 
                        Instantiate(cornerTilePrefab, new Vector3(posX, 0f, posZ), cornerRot, transform);
                    }
                    continue;
                }
                //2. dýþ kenar duvarý y=0 sabit
                if (isXEdge || isZEdge)
                {
                    if (edgeTilePrefab != null) 
                    {
                        Quaternion edgeRot = GetEdgeRotation(x,z, maxIndex);
                        Instantiate(edgeTilePrefab,new Vector3(posX, 0f, posZ),edgeRot, transform);
                    }
                    continue;
                }
                //3. iç arena karolarý planlanan yükseklik ve yöne göre
                CellData cell = gridPlan[x,z];

                //rampa aþaðý inerken 180 derece döndüðünde tabaný her zaman alt kata oturmalýdýr.
                //bu yüzden yüksekliði her zaman baþlangýç ve bitiþ katlarýndan küçük olanýna göre alýrýz.
                int baseLevel = Mathf.Min(cell.startHeight, cell.endHeight);
                float posY = baseLevel * rampHeight;

                Vector3 spawnPos = new Vector3(posX,posY,posZ);
                Quaternion spawnRot = Quaternion.Euler(0f,cell.rotationY,0f);

                if(cell.type == TileType.Jackpot && jackpotTilePrefab != null)
                {
                    GameObject jackpotTile = Instantiate(jackpotTilePrefab, spawnPos, Quaternion.identity, transform);
                    if (baseLevel > 0) CreateSupportToGround(spawnPos, posY, jackpotTile.transform);
                }
                else if ((cell.type == TileType.RampUp || cell.type == TileType.RampDown) && rampTilePrefab != null)
                {
                    GameObject rampTile = Instantiate(rampTilePrefab, spawnPos, spawnRot, transform);
                    if (baseLevel > 0) CreateSupportToGround(spawnPos, posY, rampTile.transform);
                }
                else if (cell.type == TileType.Flat && flatTilePrefab != null)
                {
                    GameObject flatTile = Instantiate(flatTilePrefab, spawnPos, Quaternion.identity, transform);
                    if (baseLevel > 0) CreateSupportToGround(spawnPos, posY, flatTile.transform);
                    //4. dekoratif obje kontrolü
                    TrySpawnDecoration(spawnPos, flatTile.transform);
                }
            }
        }
    }
    //0 ýn üzerindeki katlar için karonun altýný 0a kadar doldururX
    private void CreateSupportToGround(Vector3 tilePos, float currentY, Transform parentTile)
    {
        if (flatTilePrefab == null) return;
        //Karonun kendi 1 metrelik tabanýyla çakýþmamasý için 1 metre aþaðýdan baþlatýyoruz.
        Vector3 supportPos = new Vector3(tilePos.x, tilePos.y - 1f, tilePos.z);
        //Düzlük prefabini karonun altýna koyup y boyutunu currenty kadar aþaðý uzatýyor.
        GameObject supportBlock = Instantiate(flatTilePrefab, tilePos,Quaternion.identity, parentTile);
        supportBlock.name = "Ground_Support";
        supportBlock.transform.localScale = new Vector3(1f,currentY,1f);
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
