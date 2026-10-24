using UnityEngine;

[CreateAssetMenu(fileName = "NewCharacter", menuName = "ChaosAndChance/Character Data")]
public class CharacterData : ScriptableObject
{
    [Header("Karakter Kimliði")]
    public string characterName = "Savaþçý";
    [TextArea] public string description = "Dengeli istatistiklere sahip standart karakter.";

    [Header("Çoklu Dil Anahtarlarý (Boþ Býrakýlsa Bile Otomatik Algýlar)")]
    public string characterNameKey = "";
    public string descriptionKey = "";

    [Header("Baþlangýç Ýstatistikleri")]
    public float baseMaxHealth = 100f;
    public float baseMoveSpeed = 10f;
    public float baseJumpForce = 4f;
    public float baseJumpDistance = 8f;
    public float baseDamageMultiplier = 1f;

    [Header("Baþlangýç Silahý / Yeteneði")]
    public GameObject startingWeaponPrefab;

    [Header("Referanslar")]
    public GameObject characterPrefab;

    [Header("Lobi Vitrin ve Çerçeve Ayarlarý")]
    [Tooltip("Boþ býrakýrsan sistem 3D modelin hareketsiz fotoðrafýný otomatik çeker!")]
    public Sprite characterIcon;
    [Tooltip("3D önizleme panelindeki modelin pozisyon ince ayarý")]
    public Vector3 previewPositionOffset = Vector3.zero;
    [Tooltip("3D önizleme panelindeki modelin büyüklük çarpaný")]
    public float previewScale = 1f;

    public string GetLocalizedName()
    {
        string lower = characterName.ToLowerInvariant();
        string keyLower = characterNameKey != null ? characterNameKey.ToLowerInvariant() : "";

        if (lower.Contains("arkeolog") || lower.Contains("arcaeolog") || keyLower.Contains("arcaeolog"))
            return LocalizationManager.Get("CHAR_ARCH_NAME");
        if (lower.Contains("muz") || lower.Contains("hýz") || lower.Contains("hiz") || lower.Contains("fast"))
            return LocalizationManager.Get("CHAR_FAST_NAME");
        if (lower.Contains("tank"))
            return LocalizationManager.Get("CHAR_TANK_NAME");

        if (!string.IsNullOrEmpty(characterNameKey))
            return LocalizationManager.Get(characterNameKey);

        return characterName;
    }

    public string GetLocalizedDescription()
    {
        if (!string.IsNullOrEmpty(descriptionKey))
            return LocalizationManager.Get(descriptionKey);

        string lower = characterName.ToLowerInvariant();
        string keyLower = characterNameKey != null ? characterNameKey.ToLowerInvariant() : "";

        if (lower.Contains("arkeolog") || lower.Contains("arcaeolog") || keyLower.Contains("arcaeolog"))
            return LocalizationManager.Get("CHAR_ARCH_DESC");
        if (lower.Contains("muz") || lower.Contains("hýz") || lower.Contains("hiz") || lower.Contains("fast"))
            return LocalizationManager.Get("CHAR_FAST_DESC");
        if (lower.Contains("tank"))
            return LocalizationManager.Get("CHAR_TANK_DESC");

        return description;
    }
}