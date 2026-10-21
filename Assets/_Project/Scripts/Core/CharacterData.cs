using UnityEngine;

[CreateAssetMenu(fileName = "NewCharacter", menuName = "ChaosAndChance/Character Data")]
public class CharacterData : ScriptableObject
{
    [Header("Karakter Kimliði")]
    public string characterName = "Savaþçý";
    [TextArea] public string description = "Dengeli istatistiklere sahip standart karakter.";
    public Color characterColor = Color.cyan; // 3D modeller gelene kadar kapsülün rengini deðiþtirir

    [Header("Baþlangýç Ýstatistikleri")]
    public float baseMaxHealth = 100f;
    public float baseMoveSpeed = 10f;
    public float baseJumpForce = 4f;
    public float baseJumpDistance = 8f;
    public float baseDamageMultiplier = 1f;

    [Header("Baþlangýç Silahý / Yeteneði")]
    [Tooltip("Bu karakter oyuna baþladýðýnda eline verilecek silah prefabý")]
    public GameObject startingWeaponPrefab;
}