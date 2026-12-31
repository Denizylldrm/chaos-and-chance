using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class MapManager : MonoBehaviour
{
    private const float MinimapMarkerSizeMultiplier = 1.25f;
    private const float FullMapMarkerSizeMultiplier = 2f;

    public static MapManager Instance { get; private set; }

    [Header("1. Dünya Harita Boyutlarý (ArenaGenerator ile Ayný)")]
    [SerializeField] private float mapWorldSize = 400f; // 400x400 metre

    [Header("2. Büyük Harita (M Tuþu) UI Referanslarý")]
    [SerializeField] private GameObject fullMapPanel;       // M ile açýlýp kapanacak ana panel
    [SerializeField] private RectTransform fullMapRect;     // Büyük harita alaný (Örn: 600x600)
    [SerializeField] private RawImage fullMapFogImage;      // Büyük harita gölge katmaný
    [SerializeField] private RectTransform fullMapIconsParent; // Büyük harita ikon tutucusu

    [Header("3. Minimap (Sol Üst) UI Referanslarý")]
    [SerializeField] private RectTransform minimapMaskRect; // Sol üstteki sabit çerçeve (Örn: 220x220)
    [SerializeField] private RectTransform minimapContentRect; // Ýçeride kayan harita alaný (Örn: 600x600)
    [SerializeField] private RawImage minimapFogImage;      // Minimap gölge katmaný
    [SerializeField] private RectTransform minimapIconsParent; // Minimap ikon tutucusu

    [Header("4. Gölge (Fog of War) Ayarlarý")]
    [SerializeField] private int fogTextureResolution = 128; // Gölge dokusu çözünürlüðü
    [SerializeField] private float revealRadiusMeters = 45f; // Oyuncunun açtýðý görüþ çapý (Metre)
    [SerializeField] private Color fogColor = new Color(0.05f, 0.05f, 0.08f, 0.92f); // Koyu gölge rengi

    [Header("5. Oyuncu Noktalarý (Blips) Ayarlarý")]
    [SerializeField] private GameObject playerDotPrefab;    // Yuvarlak beyaz UI Image prefabý
    [SerializeField]
    private Color[] playerColors = new Color[]
    {
        new Color(0.2f, 0.8f, 1f),   // 1. Oyuncu: Açýk Mavi
        new Color(0.3f, 1f, 0.4f),   // 2. Oyuncu: Yeþil
        new Color(1f, 0.85f, 0.2f),  // 3. Oyuncu: Sarý
        new Color(1f, 0.4f, 0.8f)    // 4. Oyuncu: Pembe/Mor
    };

    // Gölge dokusu ve piksel hafýzasý
    private Texture2D fogTexture;
    private Color[] fogPixels;

    // Sahnedeki oyuncularý ve haritadaki noktalarýný tutan yapý
    private class TrackedPlayer
    {
        public Transform playerTransform;
        public RectTransform fullMapDot;
        public RectTransform minimapDot;
        public Image fullMapImage;
        public Image minimapImage;
        public PlayerStats playerStats;
        public Color fallbackDotColor;
        public bool isLocalPlayer;
    }

    private List<TrackedPlayer> trackedPlayers = new List<TrackedPlayer>();
    private Transform localPlayerTransform;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        InitializeFogOfWar();

        // Oyun baþladýðýnda büyük harita kapalý olsun
        if (fullMapPanel != null)
            fullMapPanel.SetActive(false);
    }

    // Haritanýn tamamýný baþlangýçta karanlýk gölgeyle kaplar
    private void InitializeFogOfWar()
    {
        fogTexture = new Texture2D(fogTextureResolution, fogTextureResolution, TextureFormat.RGBA32, false);
        fogTexture.filterMode = FilterMode.Bilinear;
        fogTexture.wrapMode = TextureWrapMode.Clamp;

        fogPixels = new Color[fogTextureResolution * fogTextureResolution];

        // Sis dalgalanmasý için rastgele baþlangýç kaymasý
        float offsetX = Random.Range(0f, 100f);
        float offsetY = Random.Range(0f, 100f);
        float noiseScale = 6f; // Bulutlarýn sýklýðý

        // Koyu antrasit ve hafif mavimsi/morumsu bulut tonlarý (%100 Opak)
        Color darkTone = new Color(0.08f, 0.08f, 0.11f, 1f);
        Color lightTone = new Color(0.18f, 0.19f, 0.25f, 1f);

        for (int y = 0; y < fogTextureResolution; y++)
        {
            for (int x = 0; x < fogTextureResolution; x++)
            {
                float u = (float)x / fogTextureResolution;
                float v = (float)y / fogTextureResolution;

                // Yumuþak Perlin Bulutlarý (Kare ýzgaralar kaldýrýldý)
                float noise1 = Mathf.PerlinNoise(u * noiseScale + offsetX, v * noiseScale + offsetY);
                float noise2 = Mathf.PerlinNoise(u * (noiseScale * 2.5f) + offsetX, v * (noiseScale * 2.5f) + offsetY) * 0.35f;
                float combinedNoise = Mathf.Clamp01(noise1 + noise2 * 0.5f);

                Color finalColor = Color.Lerp(darkTone, lightTone, combinedNoise);
                finalColor.a = 1f; // Alttaki harita kesinlikle görünmesin

                fogPixels[y * fogTextureResolution + x] = finalColor;
            }
        }

        fogTexture.SetPixels(fogPixels);
        fogTexture.Apply();

        // Dokuyu ata ve RawImage renklerini Beyaz yap ki bulut dokusu kararmasýn
        if (fullMapFogImage != null)
        {
            fullMapFogImage.color = Color.white;
            fullMapFogImage.texture = fogTexture;
        }

        if (minimapFogImage != null)
        {
            minimapFogImage.color = Color.white;
            minimapFogImage.texture = fogTexture;
        }
    }

    private string[] playerTags = { "Player1", "Player2", "Player3", "Player4" };
    private float playerScanTimer = 0f;

    private void Start()
    {
        ScanForPlayers();
    }

    private void Update()
    {
        // Multiplayer'da sonradan odaya giren oyuncularý da yakalamak için saniyede 1 kez kontrol et
        playerScanTimer -= Time.deltaTime;
        if (playerScanTimer <= 0f)
        {
            ScanForPlayers();
            playerScanTimer = 1f;
        }

        HandleMapToggleInput();
        UpdatePlayersAndFog();
    }

    // Sahnedeki Player1, Player2, Player3 ve Player4 tag'li karakterleri bulur
    private void ScanForPlayers()
    {
        for (int i = 0; i < playerTags.Length; i++)
        {
            GameObject foundPlayer = GameObject.FindGameObjectWithTag(playerTags[i]);
            if (foundPlayer != null)
            {
                // Ýlk bulunan oyuncuyu (veya henüz yerel oyuncu atanmadýysa bunu) merkez oyuncu yap
                bool isLocal = (localPlayerTransform == null);
                RegisterPlayer(foundPlayer.transform, i, isLocal);
            }
        }
    }

    // M tuþuna BASILI TUTULDUÐU sürece büyük haritayý açar, býrakýnca kapatýr
    private void HandleMapToggleInput()
    {
        bool isHoldingM = false;

#if ENABLE_INPUT_SYSTEM
        if (!UIManager.IsGamePausedOrModalOpen && Keyboard.current != null && Keyboard.current.mKey.isPressed)
            isHoldingM = true;
#else
        if (!UIManager.IsGamePausedOrModalOpen && Input.GetKey(KeyCode.M))
            isHoldingM = true;
#endif

        if (fullMapPanel != null && fullMapPanel.activeSelf != isHoldingM)
        {
            fullMapPanel.SetActive(isHoldingM);
            if (isHoldingM && fullMapPanel.activeInHierarchy)
                AchievementService.RecordMapOpened();
        }
    }

    // Oyuncuyu kendi numarasýna (0-3) ait renkle haritaya kaydeder
    public void RegisterPlayer(Transform playerTransform, int playerIndex, bool isLocalPlayer)
    {
        if (playerTransform == null || playerDotPrefab == null) return;

        // Ayný oyuncu zaten eklendiyse tekrar ekleme
        foreach (var p in trackedPlayers)
        {
            if (p.playerTransform == playerTransform) return;
        }

        Color assignedColor = playerColors[playerIndex % playerColors.Length];

        TrackedPlayer newPlayer = new TrackedPlayer
        {
            playerTransform = playerTransform,
            playerStats = playerTransform.GetComponent<PlayerStats>(),
            fallbackDotColor = assignedColor,
            isLocalPlayer = isLocalPlayer
        };

        newPlayer.fullMapDot = CreatePlayerMarker(fullMapIconsParent, FullMapMarkerSizeMultiplier, out newPlayer.fullMapImage);
        newPlayer.minimapDot = CreatePlayerMarker(minimapIconsParent, MinimapMarkerSizeMultiplier, out newPlayer.minimapImage);
        UpdatePlayerMarkerIcons(newPlayer);

        if (isLocalPlayer)
        {
            localPlayerTransform = playerTransform;
        }

        trackedPlayers.Add(newPlayer);
    }

    private RectTransform CreatePlayerMarker(RectTransform parent, float sizeMultiplier, out Image image)
    {
        image = null;
        if (parent == null) return null;

        GameObject marker = Instantiate(playerDotPrefab, parent);
        if (marker.TryGetComponent(out image))
            image.preserveAspect = true;

        RectTransform rect = marker.GetComponent<RectTransform>();
        if (rect != null)
            rect.sizeDelta *= sizeMultiplier;

        return rect;
    }

    private static void UpdatePlayerMarkerIcons(TrackedPlayer player)
    {
        CharacterData character = player.playerStats != null ? player.playerStats.assignedCharacterData : null;
        Sprite icon = character != null ? character.minimapIcon : null;
        Color tint = icon != null ? Color.white : player.fallbackDotColor;

        ApplyPlayerMarkerIcon(player.fullMapImage, icon, tint);
        ApplyPlayerMarkerIcon(player.minimapImage, icon, tint);
    }

    private static void ApplyPlayerMarkerIcon(Image image, Sprite icon, Color tint)
    {
        if (image == null) return;

        image.overrideSprite = icon;
        image.color = tint;
    }

    // Oyuncu noktalarýný hareket ettirir, gölgeyi açar ve Minimap'i oyuncuya ortalar
    private void UpdatePlayersAndFog()
    {
        bool fogChanged = false;

        for (int i = trackedPlayers.Count - 1; i >= 0; i--)
        {
            TrackedPlayer tp = trackedPlayers[i];
            if (tp.playerTransform == null)
            {
                if (tp.fullMapDot != null)
                    Destroy(tp.fullMapDot.gameObject);
                if (tp.minimapDot != null)
                    Destroy(tp.minimapDot.gameObject);
                trackedPlayers.RemoveAt(i);
                continue;
            }

            UpdatePlayerMarkerIcons(tp);
            Vector3 worldPos = tp.playerTransform.position;

            // Dünya koordinatýný (-200 ile +200 arasý) 0.0 ile 1.0 arasýna (UV) çevir
            Vector2 normalizedPos = WorldToNormalized(worldPos);

            // Büyük haritadaki nokta pozisyonunu güncelle
            if (tp.fullMapDot != null && fullMapRect != null)
            {
                tp.fullMapDot.anchoredPosition = NormalizedToRectPos(normalizedPos, fullMapRect);
            }

            // Minimap'teki nokta pozisyonunu güncelle
            if (tp.minimapDot != null && minimapContentRect != null)
            {
                tp.minimapDot.anchoredPosition = NormalizedToRectPos(normalizedPos, minimapContentRect);
            }

            // Oyuncunun etrafýndaki gölgeyi (Fog of War) temizle
            // (Ýstersen sadece tp.isLocalPlayer için açýlmasýný da saðlayabilirsin)
            if (RevealFogAtNormalizedPos(normalizedPos))
            {
                fogChanged = true;
            }
        }

        // Gölgede yeni açýlan bir piksel varsa dokuyu güncelle
        if (fogChanged)
        {
            fogTexture.SetPixels(fogPixels);
            fogTexture.Apply();
        }

        // Minimap içeriðini yerel oyuncuya ortala, ancak harita kenara dayandýðýnda kaymayý durdur (Beyazlýk çýkmasýn)
        if (localPlayerTransform != null && minimapContentRect != null && minimapMaskRect != null)
        {
            Vector2 localNorm = WorldToNormalized(localPlayerTransform.position);
            Vector2 localMapPos = NormalizedToRectPos(localNorm, minimapContentRect);

            Vector2 targetPos = -localMapPos;

            // Haritanýn çerçeveden taþabileceði maksimum sýnýrlarý hesapla
            float maxOffsetX = Mathf.Max(0f, (minimapContentRect.rect.width - minimapMaskRect.rect.width) * 0.5f);
            float maxOffsetY = Mathf.Max(0f, (minimapContentRect.rect.height - minimapMaskRect.rect.height) * 0.5f);

            // Harita kenara ulaþtýðýnda o yönde kaymayý kilitle
            targetPos.x = Mathf.Clamp(targetPos.x, -maxOffsetX, maxOffsetX);
            targetPos.y = Mathf.Clamp(targetPos.y, -maxOffsetY, maxOffsetY);

            minimapContentRect.anchoredPosition = targetPos;
        }
    }

    // (-200, +200) dünya koordinatýný (0, 1) oranýna çevirir
    private Vector2 WorldToNormalized(Vector3 worldPos)
    {
        float halfSize = mapWorldSize * 0.5f;
        float u = Mathf.Clamp01((worldPos.x + halfSize) / mapWorldSize);
        float v = Mathf.Clamp01((worldPos.z + halfSize) / mapWorldSize);
        return new Vector2(u, v);
    }

    // (0, 1) oranýný UI RectTransform üzerindeki piksel koordinatýna çevirir
    private Vector2 NormalizedToRectPos(Vector2 normPos, RectTransform targetRect)
    {
        float width = targetRect.rect.width;
        float height = targetRect.rect.height;
        float x = (normPos.x - 0.5f) * width;
        float y = (normPos.y - 0.5f) * height;
        return new Vector2(x, y);
    }

    // Oyuncunun bulunduðu noktadaki gölge piksellerini yumuþak bir daire þeklinde siler
    private bool RevealFogAtNormalizedPos(Vector2 normPos)
    {
        int centerX = Mathf.RoundToInt(normPos.x * (fogTextureResolution - 1));
        int centerY = Mathf.RoundToInt(normPos.y * (fogTextureResolution - 1));

        // Metre cinsinden yarýçapý piksel yarýçapýna çevir
        int pixelRadius = Mathf.RoundToInt((revealRadiusMeters / mapWorldSize) * fogTextureResolution);
        int sqrRadius = pixelRadius * pixelRadius;

        int minX = Mathf.Max(0, centerX - pixelRadius);
        int maxX = Mathf.Min(fogTextureResolution - 1, centerX + pixelRadius);
        int minY = Mathf.Max(0, centerY - pixelRadius);
        int maxY = Mathf.Min(fogTextureResolution - 1, centerY + pixelRadius);

        bool modified = false;

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                int dx = x - centerX;
                int dy = y - centerY;
                int distSqr = dx * dx + dy * dy;

                if (distSqr <= sqrRadius)
                {
                    int index = y * fogTextureResolution + x;

                    // Kenarlarýn yumuþak açýlmasý için mesafe oraný
                    float distRatio = Mathf.Sqrt(distSqr) / pixelRadius;
                    float targetAlpha = Mathf.SmoothStep(0f, fogColor.a, Mathf.Clamp01((distRatio - 0.6f) / 0.4f));

                    // Sadece mevcut gölge daha koyuysa aç (Açýlan yer tekrar kapanmasýn)
                    if (fogPixels[index].a > targetAlpha + 0.01f)
                    {
                        fogPixels[index].a = targetAlpha;
                        modified = true;
                    }
                }
            }
        }

        return modified;
    }
}