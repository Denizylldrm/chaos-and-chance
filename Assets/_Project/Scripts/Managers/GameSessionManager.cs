using UnityEngine;

public enum LobbyPrivacy
{
    FriendsOnly,
    Public
}

public class GameSessionManager : MonoBehaviour
{
    public static GameSessionManager Instance;

    [Header("Oda ve Lobi Ayarlarý")]
    public bool isMultiplayer = false;
    [Range(1, 4)] public int maxPlayers = 1;
    public LobbyPrivacy privacy = LobbyPrivacy.Public;

    [Header("Oda Kodu ve Ortak Harita Seed")]
    public string roomCode = "";
    public int sharedMapSeed = 0;

    [Header("Yerel Oyuncunun Seçtiði Karakter")]
    public CharacterData selectedCharacter;

    [Header("Odadaki Tüm Oyuncularýn Karakterleri, Ýsimleri ve Hazýr Durumlarý (1-4 Kiþi)")]
    public int localPlayerSlotIndex = 0;
    public CharacterData[] lobbyPlayerCharacters = new CharacterData[4];
    public string[] lobbyPlayerNames = new string[4] { "Player 1", "Player 2", "Player 3", "Player 4" };
    public bool[] lobbySlotConnected = new bool[4] { true, false, false, false };
    public bool[] lobbyPlayerReady = new bool[4] { false, false, false, false };

    private const string CODE_CHARS = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureArraysInitialized();
            if (string.IsNullOrEmpty(roomCode))
                GenerateNewRoomCode();
            if (sharedMapSeed == 0)
                sharedMapSeed = Random.Range(10000, 999999);

            NetworkManager.EnsureExists();
            SetPlayerName(0, NetworkManager.GetLocalSteamNickname(0));
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void EnsureArraysInitialized()
    {
        if (lobbyPlayerCharacters == null || lobbyPlayerCharacters.Length < 4)
            lobbyPlayerCharacters = new CharacterData[4];
        if (lobbyPlayerNames == null || lobbyPlayerNames.Length < 4)
            lobbyPlayerNames = new string[4] { "Player 1", "Player 2", "Player 3", "Player 4" };
        if (lobbySlotConnected == null || lobbySlotConnected.Length < 4)
            lobbySlotConnected = new bool[4] { true, false, false, false };
        if (lobbyPlayerReady == null || lobbyPlayerReady.Length < 4)
            lobbyPlayerReady = new bool[4] { false, false, false, false };

        for (int i = 0; i < 4; i++)
        {
            if (string.IsNullOrEmpty(lobbyPlayerNames[i]))
                lobbyPlayerNames[i] = $"Player {i + 1}";
        }
    }

    public string GenerateNewRoomCode()
    {
        char[] buffer = new char[6];
        for (int i = 0; i < buffer.Length; i++)
            buffer[i] = CODE_CHARS[Random.Range(0, CODE_CHARS.Length)];
        roomCode = new string(buffer);
        sharedMapSeed = Random.Range(10000, 999999);
        return roomCode;
    }

    public void ConfigureSingleplayer()
    {
        EnsureArraysInitialized();
        isMultiplayer = false;
        maxPlayers = 1;
        localPlayerSlotIndex = 0;
        sharedMapSeed = Random.Range(10000, 999999);
        lobbySlotConnected[0] = true;
        SetPlayerName(0, NetworkManager.GetLocalSteamNickname(0));
        for (int i = 1; i < 4; i++)
        {
            lobbySlotConnected[i] = false;
            lobbyPlayerReady[i] = false;
            lobbyPlayerCharacters[i] = null;
        }
    }

    public void ConfigureMultiplayer(int roomSize, LobbyPrivacy roomPrivacy, bool regenerateCode = false)
    {
        EnsureArraysInitialized();
        isMultiplayer = true;
        maxPlayers = Mathf.Clamp(roomSize, 2, 4);
        privacy = roomPrivacy;

        if (regenerateCode || string.IsNullOrEmpty(roomCode))
            GenerateNewRoomCode();
    }

    public void SetPlayerName(int slotIndex, string playerName)
    {
        EnsureArraysInitialized();
        if (slotIndex >= 0 && slotIndex < 4)
        {
            lobbyPlayerNames[slotIndex] = string.IsNullOrWhiteSpace(playerName) ? $"Player {slotIndex + 1}" : playerName;
            lobbySlotConnected[slotIndex] = true;
        }
    }

    public string GetPlayerName(int slotIndex)
    {
        EnsureArraysInitialized();
        if (slotIndex >= 0 && slotIndex < 4)
        {
            if (lobbySlotConnected[slotIndex] && !string.IsNullOrWhiteSpace(lobbyPlayerNames[slotIndex]))
                return lobbyPlayerNames[slotIndex];
            return $"Player {slotIndex + 1}";
        }
        return $"Player {slotIndex + 1}";
    }

    public void SetPlayerReady(int slotIndex, bool isReady, bool broadcast = true)
    {
        EnsureArraysInitialized();
        if (slotIndex >= 0 && slotIndex < 4)
        {
            lobbyPlayerReady[slotIndex] = isReady;
            if (broadcast && isMultiplayer && slotIndex == localPlayerSlotIndex && NetworkManager.Instance != null)
            {
                NetworkManager.Instance.BroadcastLobbyStateToAll();
            }
        }
    }

    public bool GetPlayerReady(int slotIndex)
    {
        EnsureArraysInitialized();
        return (slotIndex >= 0 && slotIndex < 4) && lobbyPlayerReady[slotIndex];
    }

    public void SetPlayerCharacter(int slotIndex, CharacterData data)
    {
        EnsureArraysInitialized();

        if (slotIndex >= 0 && slotIndex < 4)
        {
            lobbyPlayerCharacters[slotIndex] = data;
            if (data != null)
                lobbySlotConnected[slotIndex] = true;
        }

        if (slotIndex == localPlayerSlotIndex)
        {
            selectedCharacter = data;
            if (isMultiplayer && NetworkManager.Instance != null)
            {
                NetworkManager.Instance.BroadcastLobbyStateToAll();
            }
        }
    }

    public CharacterData GetPlayerCharacter(int slotIndex, CharacterData fallback = null)
    {
        EnsureArraysInitialized();
        if (lobbyPlayerCharacters != null && slotIndex >= 0 && slotIndex < lobbyPlayerCharacters.Length)
        {
            if (lobbyPlayerCharacters[slotIndex] != null)
                return lobbyPlayerCharacters[slotIndex];
        }
        return (slotIndex == localPlayerSlotIndex && selectedCharacter != null) ? selectedCharacter : fallback;
    }
}