using UnityEngine;

public enum LobbyPrivacy
{
    FriendsOnly, // Sadece Arkadaþlar
    Public       // Herkese Açýk
}

public class GameSessionManager : MonoBehaviour
{
    public static GameSessionManager Instance;

    [Header("Oda ve Lobi Ayarlarý")]
    public bool isMultiplayer = false;

    [Range(1, 4)]
    [Tooltip("Tek oyunculuda 1, Çok oyunculuda 2, 3 veya 4 seçilir")]
    public int maxPlayers = 1;

    public LobbyPrivacy privacy = LobbyPrivacy.FriendsOnly;

    [Header("Yerel Oyuncunun Seçtiði Karakter")]
    public CharacterData selectedCharacter;

    [Header("Odadaki Tüm Oyuncularýn Karakterleri (1-4 Kiþi)")]
    public int localPlayerSlotIndex = 0;
    public CharacterData[] lobbyPlayerCharacters = new CharacterData[4];

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void ConfigureSingleplayer()
    {
        isMultiplayer = false;
        maxPlayers = 1;
        Debug.Log("[LOBÝ] Tek Oyunculu mod seçildi.");
    }

    public void ConfigureMultiplayer(int roomSize, LobbyPrivacy roomPrivacy)
    {
        isMultiplayer = true;
        maxPlayers = Mathf.Clamp(roomSize, 2, 4);
        privacy = roomPrivacy;
        Debug.Log($"[LOBÝ] Çok Oyunculu oda kuruldu! Kapasite: {maxPlayers} Kiþi | Gizlilik: {privacy}");
    }

    public void SetPlayerCharacter(int slotIndex, CharacterData data)
    {
        if (lobbyPlayerCharacters == null || lobbyPlayerCharacters.Length < 4)
        {
            lobbyPlayerCharacters = new CharacterData[4];
        }

        if (slotIndex >= 0 && slotIndex < 4)
        {
            lobbyPlayerCharacters[slotIndex] = data;
        }

        if (slotIndex == localPlayerSlotIndex)
        {
            selectedCharacter = data;
        }
    }

    public CharacterData GetPlayerCharacter(int slotIndex, CharacterData fallback = null)
    {
        if (lobbyPlayerCharacters != null && slotIndex >= 0 && slotIndex < lobbyPlayerCharacters.Length)
        {
            if (lobbyPlayerCharacters[slotIndex] != null)
                return lobbyPlayerCharacters[slotIndex];
        }

        return selectedCharacter != null ? selectedCharacter : fallback;
    }
}