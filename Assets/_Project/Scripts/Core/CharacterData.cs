#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

[CreateAssetMenu(fileName = "NewCharacter", menuName = "ChaosAndChance/Character Data")]
public class CharacterData : ScriptableObject
{
    [Header("Karakter Kimliði")]
    public string characterName = "Savaþçý";
    [TextArea] public string description = "Dengeli istatistiklere sahip standart karakter.";

    [Header("Çoklu Dil Anahtarlarý")]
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
    public Sprite characterIcon;
    public Vector3 previewPositionOffset = Vector3.zero;
    public float previewScale = 1f;

    [Header("Karaktere Özel 3D Önizleme Kadrajý (Büyük Panel)")]
    [Range(0.1f, 1.2f)] public float customLiveHeightRatio = 0.52f;
    [Range(0.4f, 3.0f)] public float customLiveDistanceMult = 1.35f;
    [Range(-25f, 25f)] public float customLivePitch = 4f;

    [Header("Karaktere Özel Kare Portre Kadrajý (Küçük Çerçeve)")]
    [Range(0.1f, 1.2f)] public float customPortraitHeightRatio = 0.78f;
    [Range(0.25f, 2.5f)] public float customPortraitDistanceMult = 0.55f;
    [Range(-25f, 25f)] public float customPortraitPitch = 6f;

    public string GetLocalizedName()
    {
        string lower = characterName.ToLowerInvariant();
        string keyLower = characterNameKey != null ? characterNameKey.ToLowerInvariant() : "";

        if (lower.Contains("arkeolog") || lower.Contains("arcaeolog") || keyLower.Contains("arcaeolog"))
            return LocalizationManager.Get("CHAR_ARCH_NAME");
        if (lower.Contains("muz") || lower.Contains("hýz") || lower.Contains("hiz") || lower.Contains("fast") || lower.Contains("monkey") || lower.Contains("maymun"))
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
        if (lower.Contains("muz") || lower.Contains("hýz") || lower.Contains("hiz") || lower.Contains("fast") || lower.Contains("monkey") || lower.Contains("maymun"))
            return LocalizationManager.Get("CHAR_FAST_DESC");
        if (lower.Contains("tank"))
            return LocalizationManager.Get("CHAR_TANK_DESC");

        return description;
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(CharacterData))]
public class CharacterDataEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        CharacterData data = (CharacterData)target;

        EditorGUILayout.Space(15);
        GUI.backgroundColor = new Color(0.2f, 0.8f, 0.3f);
        if (GUILayout.Button("OYUNDAKÝ KADRAJI BU DOSYAYA KAYDET", GUILayout.Height(35)))
        {
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            Debug.Log($"[{data.characterName}] Kadraj ayarlarý veri dosyasýna kalýcý olarak kaydedildi!");
        }
        GUI.backgroundColor = Color.white;
    }
}
#endif