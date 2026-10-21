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

    [Header("Seçilen Karakter")]
    public CharacterData selectedCharacter;

    private void Awake()
    {
        // Sahne deðiþse bile (Menüden Oyuna geçerken) bu objeyi silme!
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

    // Ana Menüden "Tek Oyunculu" seçildiðinde çaðrýlýr
    public void ConfigureSingleplayer()
    {
        isMultiplayer = false;
        maxPlayers = 1;
        Debug.Log("[LOBÝ] Tek Oyunculu mod seçildi.");
    }

    // Ana Menüden "Çok Oyunculu" seçildiðinde çaðrýlýr (2, 3 veya 4 kiþilik)
    public void ConfigureMultiplayer(int roomSize, LobbyPrivacy roomPrivacy)
    {
        isMultiplayer = true;
        maxPlayers = Mathf.Clamp(roomSize, 2, 4); // En az 2, en fazla 4 kiþi garantisi
        privacy = roomPrivacy;
        Debug.Log($"[LOBÝ] Çok Oyunculu oda kuruldu! Kapasite: {maxPlayers} Kiþi | Gizlilik: {privacy}");
    }
}