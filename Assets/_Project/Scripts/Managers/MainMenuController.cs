using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class MainMenuController : MonoBehaviour
{
    [Header("Sahne Ayarý")]
    [Tooltip("Oyunu Baþlat'a basýnca yüklenecek sahnenin tam adý")]
    public string gameSceneName = "Scene_Deniz";

    [Header("Paneller (Ekranlar)")]
    public GameObject mainPanel;              // Ýlk açýlan Tek / Çok Oyunculu seçim ekraný
    public GameObject lobbyPanel;             // Karakter seçimi ve oda ayarlarý ekraný
    public GameObject multiplayerTopBar;      // Sadece Çok Oyunculuda görünen üst ayar kutusu

    [Header("Karakter Seçimi")]
    [Tooltip("Oluþturduðun Hýzlý ve Tank karakter kartlarýný buraya sürükle")]
    public CharacterData[] availableCharacters;
    public TextMeshProUGUI selectedCharacterText;

    [Header("Çok Oyunculu Oda & Lobi UI")]
    public TextMeshProUGUI lobbyStatusText;
    public Button startGameButton;
    public TextMeshProUGUI readyButtonText;

    [Header("Steam Test Modu (Steam Baðlanýnca Kapatýlacak)")]
    [Tooltip("Açýksa: Unity'de test edebilmen için Davet butonuna basýnca arkadaþýn daveti kabul etmiþ gibi odaya ekler.\nKapalýysa: Sadece davet gönderir, gerçek oyuncunun girmesini bekler.")]
    public bool testSimulateFriendJoin = true;

    // Lobi içi durum deðiþkenleri
    private int currentCharacterIndex = 0;
    private int currentPlayersInLobby = 1;
    private bool isLocalPlayerReady = false;

    private void Awake()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (GameSessionManager.Instance == null)
        {
            GameObject sessionObj = new GameObject("GameSessionManager");
            sessionObj.AddComponent<GameSessionManager>();
        }
    }

    private void Start()
    {
        ShowMainMenu();
        SelectCharacter(0);
    }

    // --- 1. ANA MENÜ BUTON FONKSÝYONLARI ---

    public void OnClickSingleplayer()
    {
        GameSessionManager.Instance.ConfigureSingleplayer();
        currentPlayersInLobby = 1;
        isLocalPlayerReady = true;

        mainPanel.SetActive(false);
        lobbyPanel.SetActive(true);
        multiplayerTopBar.SetActive(false);

        UpdateLobbyUI();
    }

    public void OnClickMultiplayer()
    {
        GameSessionManager.Instance.ConfigureMultiplayer(2, LobbyPrivacy.FriendsOnly);
        currentPlayersInLobby = 1; // Odayý kuran kiþi (Sen)
        isLocalPlayerReady = false;

        mainPanel.SetActive(false);
        lobbyPanel.SetActive(true);
        multiplayerTopBar.SetActive(true);

        UpdateLobbyUI();
    }

    public void ShowMainMenu()
    {
        mainPanel.SetActive(true);
        lobbyPanel.SetActive(false);
    }

    public void OnClickQuit()
    {
        Application.Quit();
        Debug.Log("Oyundan çýkýldý.");
    }

    // --- 2. ÇOK OYUNCULU ODA AYARLARI (2-3-4 KÝÞÝ, GÝZLÝLÝK, DAVET) ---

    public void SetRoomCapacity(int capacity)
    {
        GameSessionManager.Instance.ConfigureMultiplayer(capacity, GameSessionManager.Instance.privacy);

        // Kapasite düþürüldüyse fazla oyuncu sayýsýný sýnýrla ve Hazýr durumunu sýfýrla
        if (currentPlayersInLobby > capacity)
        {
            currentPlayersInLobby = capacity;
        }
        isLocalPlayerReady = false;

        UpdateLobbyUI();
    }

    public void ToggleRoomPrivacy()
    {
        LobbyPrivacy newPrivacy = (GameSessionManager.Instance.privacy == LobbyPrivacy.FriendsOnly)
            ? LobbyPrivacy.Public
            : LobbyPrivacy.FriendsOnly;

        GameSessionManager.Instance.ConfigureMultiplayer(GameSessionManager.Instance.maxPlayers, newPrivacy);
        UpdateLobbyUI();
    }

    public void OnClickInviteFriend()
    {
        int max = GameSessionManager.Instance.maxPlayers;

        if (currentPlayersInLobby >= max)
        {
            Debug.Log("[LOBÝ] Oda zaten tam kapasite dolu! Daha fazla davet gönderilemez.");
            return;
        }

        // Gerçek Steam davet penceresi burada açýlacak (SteamFriends.ActivateGameOverlayInviteDialog)
        Debug.Log("[STEAM] Steam arkadaþ davet penceresi açýldý, arkadaþýnýn katýlmasý bekleniyor...");

        // Sadece Unity Editor içinde tek baþýna test yaparken odayý doldurabilmen için:
        if (testSimulateFriendJoin)
        {
            OnPlayerJoinedLobby();
        }
    }

    // STEAM CALLBACK: Gerçekte bir oyuncu Steam lobisine girdiðinde bu fonksiyon çalýþacak
    public void OnPlayerJoinedLobby()
    {
        int max = GameSessionManager.Instance.maxPlayers;
        if (currentPlayersInLobby < max)
        {
            currentPlayersInLobby++;
            isLocalPlayerReady = false; // Yeni biri girince herkes tekrar hazýr olmalý
            Debug.Log($"[LOBÝ] Odaya yeni oyuncu katýldý! ({currentPlayersInLobby}/{max})");
            UpdateLobbyUI();
        }
    }

    // STEAM CALLBACK: Bir oyuncu odadan çýkarsa bu fonksiyon çalýþacak
    public void OnPlayerLeftLobby()
    {
        if (currentPlayersInLobby > 1)
        {
            currentPlayersInLobby--;
            isLocalPlayerReady = false;
            UpdateLobbyUI();
        }
    }

    // --- 3. KARAKTER SEÇÝMÝ VE HAZIR / BAÞLAT SÝSTEMÝ ---

    public void SelectCharacter(int index)
    {
        if (availableCharacters == null || availableCharacters.Length == 0) return;

        currentCharacterIndex = Mathf.Clamp(index, 0, availableCharacters.Length - 1);
        CharacterData chosen = availableCharacters[currentCharacterIndex];
        GameSessionManager.Instance.selectedCharacter = chosen;

        if (selectedCharacterText != null)
        {
            selectedCharacterText.text =
                $"<b>SEÇÝLEN KARAKTER: {chosen.characterName.ToUpper()}</b>\n" +
                $"{chosen.description}\n\n" +
                $"Can: {chosen.baseMaxHealth} | Hýz: {chosen.baseMoveSpeed} | Zýplama: {chosen.baseJumpForce}";
        }
    }

    public void OnClickToggleReady()
    {
        isLocalPlayerReady = !isLocalPlayerReady;
        UpdateLobbyUI();
    }

    public void OnClickStartGame()
    {
        // ÇOK OYUNCULU KATI KONTROL: Oda tam dolmadan ve hazýr olmadan kesinlikle baþlatma!
        if (GameSessionManager.Instance.isMultiplayer)
        {
            int max = GameSessionManager.Instance.maxPlayers;
            if (currentPlayersInLobby < max)
            {
                Debug.LogWarning($"[LOBÝ] Oyun baþlatýlamaz! Oda {max} kiþilik ama odada {currentPlayersInLobby} kiþi var.");
                return;
            }
            if (!isLocalPlayerReady)
            {
                Debug.LogWarning("[LOBÝ] Oyun baþlatýlamaz! Henüz Hazýr Olmadýnýz.");
                return;
            }
        }

        if (GameSessionManager.Instance.selectedCharacter == null && availableCharacters.Length > 0)
        {
            GameSessionManager.Instance.selectedCharacter = availableCharacters[0];
        }

        // Sahne geçiþinde UI.Image MissingReferenceException hatasýný önlemek için seçili UI objesini býrak
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        SceneManager.LoadScene(gameSceneName);
    }

    private void UpdateLobbyUI()
    {
        int max = GameSessionManager.Instance.maxPlayers;
        bool isRoomFull = (currentPlayersInLobby >= max);

        if (lobbyStatusText != null)
        {
            if (!GameSessionManager.Instance.isMultiplayer)
            {
                lobbyStatusText.text = "MOD: TEK OYUNCULU (Karakterini seç ve baþla)";
            }
            else
            {
                string privacyStr = (GameSessionManager.Instance.privacy == LobbyPrivacy.FriendsOnly)
                    ? "Sadece Arkadaþlar"
                    : "Herkese Açýk";

                int needed = max - currentPlayersInLobby;
                string roomRequirementMsg = isRoomFull
                    ? "<color=green>(Oda Tam Dolu! Hazýr olup baþlatabilirsin)</color>"
                    : $"<color=yellow>(Baþlamak için {needed} oyuncunun daha odaya girmesi bekleniyor!)</color>";

                lobbyStatusText.text =
                    $"ODA KAPASÝTESÝ: {max} Kiþilik | GÝZLÝLÝK: {privacyStr}\n" +
                    $"ODADAKÝ OYUNCULAR: {currentPlayersInLobby} / {max} {roomRequirementMsg}";
            }
        }

        if (readyButtonText != null)
        {
            readyButtonText.text = isLocalPlayerReady ? "HAZIRSIN (Ýptal)" : "HAZIR OL";
        }

        // OYUNU BAÞLAT BUTONU KÝLÝDÝ:
        // Tek oyunculuda her zaman açýk; Çok oyunculuda ise SADECE oda tam doluysa (2/2, 3/3, 4/4) VE Hazýr olunduysa açýk!
        if (startGameButton != null)
        {
            if (!GameSessionManager.Instance.isMultiplayer)
            {
                startGameButton.interactable = true;
            }
            else
            {
                startGameButton.interactable = isRoomFull && isLocalPlayerReady;
            }
        }
    }
}