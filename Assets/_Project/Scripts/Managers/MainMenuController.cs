using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class MainMenuController : MonoBehaviour
{
    [Header("Sahne Ayarý")]
    public string gameSceneName = "Scene_Deniz";

    [Header("Paneller (Ekranlar)")]
    public GameObject mainPanel;
    public GameObject lobbyPanel;
    public GameObject settingsPanel;
    public GameObject multiplayerTopBar;

    [Header("Ayarlar - Dil Seçici (< DÝL >)")]
    public TextMeshProUGUI currentLanguageNameText;

    [Header("Karakter Seçimi")]
    public CharacterData[] availableCharacters;
    public TextMeshProUGUI selectedCharacterText;

    [Header("Çok Oyunculu Oda & Lobi UI")]
    public TextMeshProUGUI lobbyStatusText;
    public Button startGameButton;
    public TextMeshProUGUI readyButtonText;

    [Header("Steam Test Modu")]
    public bool testSimulateFriendJoin = true;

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

        AutoBindSceneButtons();
    }

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += RefreshAllDynamicTexts;
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= RefreshAllDynamicTexts;
    }

    private void Start()
    {
        ShowMainMenu();
        SelectCharacter(0);
        UpdateLanguageSelectorUI();
    }

    // L TUÞU ÝPTAL EDÝLDÝ - Update fonksiyonu tamamen silindi.

    private void AutoBindSceneButtons()
    {
        Dictionary<string, string> textToKeyMap = new Dictionary<string, string>()
        {
            { "TEK OYUNCULU", "BTN_SINGLEPLAYER" },
            { "ÇOK OYUNCULU", "BTN_MULTIPLAYER" },
            { "AYARLAR", "BTN_SETTINGS" },
            { "DÝL", "LBL_LANGUAGE" },
            { "DÝLÝ", "LBL_LANGUAGE" }, // EKLENDÝ
            { "DÝL:", "LBL_LANGUAGE" },
            { "ÇIKIÞ", "BTN_QUIT" },
            { "2 KÝÞÝ", "BTN_2PLAYERS" },
            { "3 KÝÞÝ", "BTN_3PLAYERS" },
            { "4 KÝÞÝ", "BTN_4PLAYERS" },
            { "GÝZLÝLÝK DEÐÝÞTÝR", "BTN_PRIVACY" },
            { "GÝZLÝLÝK", "BTN_PRIVACY" }, // EKLENDÝ
            { "PRIVACY", "BTN_PRIVACY" },  // EKLENDÝ
            { "+ ARKADAÞ DAVET ET", "BTN_INVITE" },
            { "ARKADAÞ DAVET ET", "BTN_INVITE" },
            { "+ INVITE FRIEND", "BTN_INVITE" }, // EKLENDÝ
            { "HIZLI SEÇ", "BTN_CHAR_FAST" },
            { "TANK SEÇ", "BTN_CHAR_TANK" },
            { "OYUNU BAÞLAT", "BTN_START_GAME" },
            { "GERÝ DÖN", "BTN_BACK" }
        };

        TMP_Text[] allTexts = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (TMP_Text tmp in allTexts)
        {
            if (tmp == selectedCharacterText || tmp == lobbyStatusText ||
                tmp == readyButtonText || tmp == currentLanguageNameText)
                continue;

            LocalizedText loc = tmp.GetComponent<LocalizedText>();
            if (loc != null && !string.IsNullOrEmpty(loc.translationKey))
                continue;

            string cleanText = tmp.text.Trim().ToUpperInvariant();
            if (textToKeyMap.TryGetValue(cleanText, out string matchedKey))
            {
                if (loc == null) loc = tmp.gameObject.AddComponent<LocalizedText>();
                loc.SetKey(matchedKey);
            }
        }
    }

    private void RefreshAllDynamicTexts()
    {
        SelectCharacter(currentCharacterIndex);
        UpdateLobbyUI();
        UpdateLanguageSelectorUI();
    }

    private void UpdateLanguageSelectorUI()
    {
        if (currentLanguageNameText != null)
        {
            currentLanguageNameText.text = LocalizationManager.Get("LANG_NAME");
        }
    }

    public void OnClickOpenSettings()
    {
        mainPanel.SetActive(false);
        lobbyPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(true);
        UpdateLanguageSelectorUI();
    }

    public void OnClickNextLanguage()
    {
        LocalizationManager.NextLanguage();
    }

    public void OnClickPreviousLanguage()
    {
        LocalizationManager.PreviousLanguage();
    }

    public void OnClickToggleLanguage()
    {
        LocalizationManager.NextLanguage();
    }

    public void OnClickSetLanguage(string langCode)
    {
        LocalizationManager.SetLanguage(langCode);
    }

    public void ShowMainMenu()
    {
        mainPanel.SetActive(true);
        lobbyPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    public void OnClickSingleplayer()
    {
        GameSessionManager.Instance.ConfigureSingleplayer();
        currentPlayersInLobby = 1;
        isLocalPlayerReady = true;

        mainPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        lobbyPanel.SetActive(true);
        multiplayerTopBar.SetActive(false);

        UpdateLobbyUI();
    }

    public void OnClickMultiplayer()
    {
        GameSessionManager.Instance.ConfigureMultiplayer(2, LobbyPrivacy.FriendsOnly);
        currentPlayersInLobby = 1;
        isLocalPlayerReady = false;

        mainPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        lobbyPanel.SetActive(true);
        multiplayerTopBar.SetActive(true);

        UpdateLobbyUI();
    }

    public void OnClickQuit()
    {
        Application.Quit();
    }

    public void SetRoomCapacity(int capacity)
    {
        GameSessionManager.Instance.ConfigureMultiplayer(capacity, GameSessionManager.Instance.privacy);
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
        if (currentPlayersInLobby >= max) return;

        if (testSimulateFriendJoin)
        {
            OnPlayerJoinedLobby();
        }
    }

    public void OnPlayerJoinedLobby()
    {
        int max = GameSessionManager.Instance.maxPlayers;
        if (currentPlayersInLobby < max)
        {
            currentPlayersInLobby++;
            isLocalPlayerReady = false;
            UpdateLobbyUI();
        }
    }

    public void OnPlayerLeftLobby()
    {
        if (currentPlayersInLobby > 1)
        {
            currentPlayersInLobby--;
            isLocalPlayerReady = false;
            UpdateLobbyUI();
        }
    }

    public void SelectCharacter(int index)
    {
        if (availableCharacters == null || availableCharacters.Length == 0) return;

        currentCharacterIndex = Mathf.Clamp(index, 0, availableCharacters.Length - 1);
        CharacterData chosen = availableCharacters[currentCharacterIndex];
        GameSessionManager.Instance.selectedCharacter = chosen;

        if (selectedCharacterText != null)
        {
            selectedCharacterText.text = LocalizationManager.Get(
                "CHAR_INFO_FORMAT",
                chosen.GetLocalizedName().ToUpper(),
                chosen.GetLocalizedDescription(),
                chosen.baseMaxHealth,
                chosen.baseMoveSpeed,
                chosen.baseJumpForce
            );
        }
    }

    public void OnClickToggleReady()
    {
        isLocalPlayerReady = !isLocalPlayerReady;
        UpdateLobbyUI();
    }

    public void OnClickStartGame()
    {
        if (GameSessionManager.Instance.isMultiplayer)
        {
            int max = GameSessionManager.Instance.maxPlayers;
            if (currentPlayersInLobby < max || !isLocalPlayerReady) return;
        }

        if (GameSessionManager.Instance.selectedCharacter == null && availableCharacters.Length > 0)
        {
            GameSessionManager.Instance.selectedCharacter = availableCharacters[0];
        }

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
                lobbyStatusText.text = LocalizationManager.Get("LOBBY_SINGLEPLAYER_INFO");
            }
            else
            {
                string privacyStr = (GameSessionManager.Instance.privacy == LobbyPrivacy.FriendsOnly)
                    ? LocalizationManager.Get("PRIVACY_FRIENDS")
                    : LocalizationManager.Get("PRIVACY_PUBLIC");

                int needed = max - currentPlayersInLobby;
                string roomRequirementMsg = isRoomFull
                    ? LocalizationManager.Get("LOBBY_ROOM_FULL")
                    : LocalizationManager.Get("LOBBY_WAITING_PLAYERS", needed);

                lobbyStatusText.text = LocalizationManager.Get(
                    "LOBBY_STATUS_FORMAT",
                    max,
                    privacyStr,
                    currentPlayersInLobby,
                    roomRequirementMsg
                );
            }
        }

        if (readyButtonText != null)
        {
            readyButtonText.text = isLocalPlayerReady
                ? LocalizationManager.Get("BTN_READY_CANCEL")
                : LocalizationManager.Get("BTN_READY");
        }

        if (startGameButton != null)
        {
            startGameButton.interactable = !GameSessionManager.Instance.isMultiplayer || (isRoomFull && isLocalPlayerReady);
        }
    }
}