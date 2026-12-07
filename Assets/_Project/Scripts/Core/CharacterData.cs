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
    public Sprite minimapIcon;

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
        if (!string.IsNullOrEmpty(characterNameKey))
        {
            string localizedName = LocalizationManager.Get(characterNameKey);
            if (localizedName != characterNameKey)
                return localizedName;
        }

        string lower = (characterName + " " + name).ToLowerInvariant();
        string keyLower = characterNameKey != null ? characterNameKey.ToLowerInvariant() : "";

        if (lower.Contains("magma") || lower.Contains("pyro") || lower.Contains("ates") || lower.Contains("ateþ") || keyLower.Contains("magma"))
            return LocalizationManager.CurrentLanguage == "TR" ? "Magma Elçisi" : "Magma Envoy";
        if (lower.Contains("alien") || lower.Contains("uzay") || keyLower.Contains("alien"))
            return LocalizationManager.CurrentLanguage == "TR" ? "Plazma Elçisi (Alien)" : "Plasma Envoy (Alien)";
        if (lower.Contains("arkeolog") || lower.Contains("archaeolog") || lower.Contains("arcaeolog"))
            return LocalizationManager.Get("CHAR_ARCH_NAME");
        if (lower.Contains("archer") || lower.Contains("okcu") || lower.Contains("okçu") || lower.Contains("bow"))
            return LocalizationManager.Get("CHAR_ARCHER_NAME");
        if (lower.Contains("muz") || lower.Contains("hýz") || lower.Contains("hiz") || lower.Contains("fast") || lower.Contains("monkey") || lower.Contains("maymun") || lower.Contains("chimp"))
            return LocalizationManager.Get("CHAR_FAST_NAME");
        if (lower.Contains("tank") || lower.Contains("knight") || lower.Contains("sovalye") || lower.Contains("þövalye"))
            return LocalizationManager.Get("CHAR_TANK_NAME");
        if (lower.Contains("diver") || lower.Contains("dalgic") || lower.Contains("dalgýç"))
            return LocalizationManager.Get("CHAR_DIVER_NAME");
        if (lower.Contains("magic") || lower.Contains("mage") || lower.Contains("buyucu") || lower.Contains("büyücü") || lower.Contains("wizard"))
            return LocalizationManager.Get("CHAR_MAGE_NAME");
        if (lower.Contains("soldier") || lower.Contains("asker"))
            return LocalizationManager.Get("CHAR_SOLDIER_NAME");

        return characterName;
    }

    public string GetLocalizedDescription()
    {
        string lower = (characterName + " " + name).ToLowerInvariant();

        if (lower.Contains("magma") || lower.Contains("pyro") || lower.Contains("ates") || lower.Contains("ateþ"))
            return LocalizationManager.CurrentLanguage == "TR"
                ? "Asasýndan fýrlattýðý magma küreleriyle alan hasarý (AoE) verir ve düþmanlarý yakar."
                : "Fires magma orbs from its staff that deal area damage (AoE) and burn enemies over time.";

        if (lower.Contains("alien") || lower.Contains("uzay"))
            return LocalizationManager.CurrentLanguage == "TR"
                ? "Mýzraðýnýn ucundan patlayýcý mavi plazma küreleri fýrlatarak alan hasarý (AoE) verir."
                : "Fires explosive blue plasma orbs from its spear tip that deal area-of-effect (AoE) damage.";

        if (!string.IsNullOrEmpty(descriptionKey))
            return LocalizationManager.Get(descriptionKey);

        if (lower.Contains("arkeolog") || lower.Contains("archaeolog") || lower.Contains("arcaeolog"))
            return LocalizationManager.Get("CHAR_ARCH_DESC");
        if (lower.Contains("archer") || lower.Contains("okcu") || lower.Contains("okçu") || lower.Contains("bow"))
            return LocalizationManager.Get("CHAR_ARCHER_DESC");
        if (lower.Contains("muz") || lower.Contains("hýz") || lower.Contains("hiz") || lower.Contains("fast") || lower.Contains("monkey") || lower.Contains("maymun") || lower.Contains("chimp"))
            return LocalizationManager.Get("CHAR_FAST_DESC");
        if (lower.Contains("tank") || lower.Contains("knight") || lower.Contains("sovalye") || lower.Contains("þövalye"))
            return LocalizationManager.Get("CHAR_TANK_DESC");
        if (lower.Contains("diver") || lower.Contains("dalgic") || lower.Contains("dalgýç"))
            return LocalizationManager.Get("CHAR_DIVER_DESC");
        if (lower.Contains("magic") || lower.Contains("mage") || lower.Contains("buyucu") || lower.Contains("büyücü") || lower.Contains("wizard"))
            return LocalizationManager.Get("CHAR_MAGE_DESC");
        if (lower.Contains("soldier") || lower.Contains("asker"))
            return LocalizationManager.Get("CHAR_SOLDIER_DESC");

        return description;
    }

    public string GetPassiveAbilitySummary()
    {
        string lower = (characterName + " " + name).ToLowerInvariant();

        if (lower.Contains("magma") || lower.Contains("pyro") || lower.Contains("ates") || lower.Contains("ateþ"))
            return LocalizationManager.CurrentLanguage == "TR"
                ? "Pasif: Magma Alan Patlamasý, Yanma Hasarý (DoT) ve +%10 Kritik Þansý"
                : "Passive: Magma Area Blast, Burn Damage (DoT) & +10% Crit Chance";
        if (lower.Contains("alien") || lower.Contains("uzay"))
            return LocalizationManager.CurrentLanguage == "TR"
                ? "Pasif: Mavi Plazma Alan Patlamasý (AoE), +%30 Patlama Çapý ve +%25 Elit Hasarý"
                : "Passive: Blue Plasma Area Blast (AoE), +30% Blast Radius & +25% Elite Damage";
        if (lower.Contains("arkeolog") || lower.Contains("archaeolog") || lower.Contains("arcaeolog"))
            return LocalizationManager.Get("PASSIVE_ARCH");
        if (lower.Contains("archer") || lower.Contains("okcu") || lower.Contains("okçu") || lower.Contains("bow"))
            return LocalizationManager.Get("PASSIVE_ARCHER");
        if (lower.Contains("muz") || lower.Contains("hýz") || lower.Contains("hiz") || lower.Contains("fast") || lower.Contains("monkey") || lower.Contains("maymun") || lower.Contains("chimp"))
            return LocalizationManager.Get("PASSIVE_FAST");
        if (lower.Contains("tank") || lower.Contains("knight") || lower.Contains("sovalye") || lower.Contains("þövalye"))
            return LocalizationManager.Get("PASSIVE_TANK");
        if (lower.Contains("diver") || lower.Contains("dalgic") || lower.Contains("dalgýç"))
            return LocalizationManager.Get("PASSIVE_DIVER");
        if (lower.Contains("magic") || lower.Contains("mage") || lower.Contains("buyucu") || lower.Contains("büyücü") || lower.Contains("wizard"))
            return LocalizationManager.Get("PASSIVE_MAGE");
        if (lower.Contains("soldier") || lower.Contains("asker"))
            return LocalizationManager.Get("PASSIVE_SOLDIER");

        return "";
    }

    private void OnValidate()
    {
        SyncInspectorFieldsFromCode();
    }

    [ContextMenu("Koddaki Ýsim ve Ýstatistikleri Inspector'a Þimdi Yansýt")]
    public void SyncInspectorFieldsFromCode()
    {
        string check = (name + " " + characterName + " " + (characterPrefab != null ? characterPrefab.name : "")).ToLowerInvariant();

        if (check.Contains("magma") || check.Contains("pyro") || check.Contains("ates") || check.Contains("ateþ"))
        {
            characterName = "Magma Elçisi";
            description = "Asasýndan fýrlattýðý magma küreleriyle alan hasarý (AoE) verir ve düþmanlarý yakar.";
            characterNameKey = "CHAR_MAGMA_NAME";
            descriptionKey = "CHAR_MAGMA_DESC";
            baseMaxHealth = 105f;
            baseMoveSpeed = 10.6f;
            baseJumpForce = 4f;
            baseJumpDistance = 8f;
            baseDamageMultiplier = 1.10f;
        }
        else if (check.Contains("alien") || check.Contains("uzay"))
        {
            characterName = "Plazma Elçisi (Alien)";
            description = "Mýzraðýnýn ucundan patlayýcý mavi plazma küreleri fýrlatarak alan hasarý (AoE) verir.";
            characterNameKey = "CHAR_ALIEN_NAME";
            descriptionKey = "CHAR_ALIEN_DESC";
            baseMaxHealth = 115f;
            baseMoveSpeed = 11.0f;
            baseJumpForce = 4f;
            baseJumpDistance = 8f;
            baseDamageMultiplier = 1.15f;
        }
        else if (check.Contains("archer") || check.Contains("okcu") || check.Contains("okçu") || check.Contains("bow"))
        {
            characterName = "Okçu";
            description = "Uzak mesafeden keskin oklar fýrlatýr.";
            characterNameKey = "CHAR_ARCHER_NAME";
            descriptionKey = "CHAR_ARCHER_DESC";
            baseMaxHealth = 90f;
            baseMoveSpeed = 11.2f;
            baseJumpForce = 4f;
            baseJumpDistance = 8f;
            baseDamageMultiplier = 1.0f;
        }
        else if (check.Contains("magic") || check.Contains("mage") || check.Contains("buyucu") || check.Contains("büyücü") || check.Contains("sihirbaz") || check.Contains("wizard"))
        {
            characterName = "Sihirbaz";
            description = "Keskin iskambil kartlarý ve illüzyonlarla düþmanlarý yok eder.";
            characterNameKey = "CHAR_MAGE_NAME";
            descriptionKey = "CHAR_MAGE_DESC";
            baseMaxHealth = 85f;
            baseMoveSpeed = 10.2f;
            baseJumpForce = 4f;
            baseJumpDistance = 8f;
            baseDamageMultiplier = 1.15f;
        }
        else if (check.Contains("chimp") || check.Contains("monkey") || check.Contains("maymun") || check.Contains("muz") || check.Contains("fast"))
        {
            characterName = "Þempanze";
            description = "Çok hýzlý koþar ve çeviktir.";
            characterNameKey = "CHAR_FAST_NAME";
            descriptionKey = "CHAR_FAST_DESC";
            baseMaxHealth = 95f;
            baseMoveSpeed = 13.5f;
            baseJumpForce = 5.2f;
            baseJumpDistance = 10.5f;
            baseDamageMultiplier = 1.0f;
        }
        else if (check.Contains("knight") || check.Contains("sovalye") || check.Contains("þövalye") || check.Contains("tank"))
        {
            characterName = "Þövalye";
            description = "Yavaþ ama çok yüksek cana sahiptir.";
            characterNameKey = "CHAR_TANK_NAME";
            descriptionKey = "CHAR_TANK_DESC";
            baseMaxHealth = 160f;
            baseMoveSpeed = 9.2f;
            baseJumpForce = 4f;
            baseJumpDistance = 8f;
            baseDamageMultiplier = 1.15f;
        }
        else if (check.Contains("diver") || check.Contains("dalgic") || check.Contains("dalgýç"))
        {
            characterName = "Dalgýç";
            description = "Derin sularýn dayanýklý savaþçýsý.";
            characterNameKey = "CHAR_DIVER_NAME";
            descriptionKey = "CHAR_DIVER_DESC";
            baseMaxHealth = 130f;
            baseMoveSpeed = 9.5f;
            baseJumpForce = 4f;
            baseJumpDistance = 8f;
            baseDamageMultiplier = 1.0f;
        }
        else if (check.Contains("soldier") || check.Contains("asker"))
        {
            characterName = "Asker";
            description = "Yüksek hýzlý mermiler ateþleyen niþancý.";
            characterNameKey = "CHAR_SOLDIER_NAME";
            descriptionKey = "CHAR_SOLDIER_DESC";
            baseMaxHealth = 110f;
            baseMoveSpeed = 10.0f;
            baseJumpForce = 4f;
            baseJumpDistance = 8f;
            baseDamageMultiplier = 1.20f;
        }
        else if (check.Contains("arch") || check.Contains("arkeolog") || check.Contains("arcaeolog"))
        {
            characterName = "Arkeolog";
            description = "Kemik atar ve kemik kýrar bir tarihçi.";
            characterNameKey = "CHAR_ARCH_NAME";
            descriptionKey = "CHAR_ARCH_DESC";
            baseMaxHealth = 105f;
            baseMoveSpeed = 10.5f;
            baseJumpForce = 4f;
            baseJumpDistance = 8f;
            baseDamageMultiplier = 1.0f;
        }
    }

}

#if UNITY_EDITOR
[CustomEditor(typeof(CharacterData))]
public class CharacterDataEditor : Editor
{
    private void OnEnable()
    {
        CharacterData data = (CharacterData)target;
        if (data != null)
        {
            data.SyncInspectorFieldsFromCode();
            EditorUtility.SetDirty(data);
        }
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        CharacterData data = (CharacterData)target;

        EditorGUILayout.Space(15);
        GUI.backgroundColor = new Color(0.2f, 0.8f, 0.3f);
        if (GUILayout.Button("OYUNDAKÝ KADRAJI VE VERÝLERÝ BU DOSYAYA KAYDET", GUILayout.Height(35)))
        {
            data.SyncInspectorFieldsFromCode();
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            Debug.Log($"[{data.characterName}] Ýsim, açýklama, istatistik ve kadraj ayarlarý veri dosyasýna kalýcý olarak kaydedildi!");
        }
        GUI.backgroundColor = Color.white;
    }
}
#endif