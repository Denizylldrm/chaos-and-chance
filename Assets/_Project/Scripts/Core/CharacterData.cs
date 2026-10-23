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

    public string GetLocalizedName()
    {
        if (!string.IsNullOrEmpty(characterNameKey))
            return LocalizationManager.Get(characterNameKey);

        // Inspector'da key girilmediyse isme göre otomatik çevir
        string lower = characterName.ToLowerInvariant();
        if (lower.Contains("muz") || lower.Contains("hýz") || lower.Contains("hiz") || lower.Contains("fast"))
            return LocalizationManager.Get("CHAR_FAST_NAME");
        if (lower.Contains("tank"))
            return LocalizationManager.Get("CHAR_TANK_NAME");

        return characterName;
    }

    public string GetLocalizedDescription()
    {
        if (!string.IsNullOrEmpty(descriptionKey))
            return LocalizationManager.Get(descriptionKey);

        string lower = characterName.ToLowerInvariant();
        if (lower.Contains("muz") || lower.Contains("hýz") || lower.Contains("hiz") || lower.Contains("fast"))
            return LocalizationManager.Get("CHAR_FAST_DESC");
        if (lower.Contains("tank"))
            return LocalizationManager.Get("CHAR_TANK_DESC");

        return description;
    }
}