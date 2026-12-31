using System;
using System.Collections.Generic;
using UnityEngine;

public static class MetaProgressionManager
{
    public const int MAX_CHARACTER_MASTERY_LEVEL = 14;
    private const string PREFS_SOULS_KEY = "Meta_PermanentSouls_v1";
    private const string PREFS_CHAR_LEVEL_PREFIX = "Meta_CharMasteryLvl_";

    public static Action OnSoulsChanged;
    public static Action<string> OnCharacterLevelChanged;

    public static int MatchBossSoulsEarned = 0;
    public static int MatchGoldConvertedSoulsEarned = 0;
    private static bool matchEndConversionDone = false;

    // Play modunda "Test Ýçin Geçici Ruh Ekle" kullanýldýðýnda PlayerPrefs'i kirletmemek için RAM'de tutar
    private static bool isTemporaryTestSession = false;
    private static int tempSessionSouls = 0;
    private static readonly Dictionary<string, int> tempSessionCharLevels = new Dictionary<string, int>();

    public static bool IsSingleplayerMode()
    {
        return GameSessionManager.Instance == null || !GameSessionManager.Instance.isMultiplayer;
    }

    public static int TotalSouls
    {
        get
        {
            if (Application.isPlaying && isTemporaryTestSession)
                return Mathf.Max(0, tempSessionSouls);
            return Mathf.Max(0, PlayerPrefs.GetInt(PREFS_SOULS_KEY, 0));
        }
        private set
        {
            int clamped = Mathf.Max(0, value);
            if (Application.isPlaying && isTemporaryTestSession)
            {
                tempSessionSouls = clamped;
            }
            else
            {
                PlayerPrefs.SetInt(PREFS_SOULS_KEY, clamped);
                PlayerPrefs.Save();
            }
            OnSoulsChanged?.Invoke();
        }
    }

    // Play modunda geçici test ruhu ekler; Play modunu durdurduðunda (RAM sýfýrlanýnca) eski haline döner!
    public static void AddTemporaryDebugSoulsForPlaySession(int amount)
    {
        if (!Application.isPlaying || amount <= 0) return;

        if (!isTemporaryTestSession)
        {
            isTemporaryTestSession = true;
            tempSessionSouls = Mathf.Max(0, PlayerPrefs.GetInt(PREFS_SOULS_KEY, 0));
            tempSessionCharLevels.Clear();
        }

        tempSessionSouls += amount;
        OnSoulsChanged?.Invoke();
    }

    public static void ResetAllSavedProgressPermanently()
    {
        isTemporaryTestSession = false;
        tempSessionSouls = 0;
        tempSessionCharLevels.Clear();

        PlayerPrefs.DeleteKey(PREFS_SOULS_KEY);
        string[] knownIds = { "Archaeologist", "Archer", "Chimpanzee", "Diver", "Knight", "Magician", "Soldier", "Alien", "Magma", "Warrior", "Default" };
        foreach (string id in knownIds)
        {
            PlayerPrefs.DeleteKey(PREFS_CHAR_LEVEL_PREFIX + id);
        }
        PlayerPrefs.Save();
        OnSoulsChanged?.Invoke();
    }

    public static void ResetMatchTracking()
    {
        MatchBossSoulsEarned = 0;
        MatchGoldConvertedSoulsEarned = 0;
        matchEndConversionDone = false;
    }

    public static void AddPermanentSouls(int amount)
    {
        if (amount <= 0) return;
        TotalSouls += amount;
    }

    public static bool TrySpendSouls(int amount)
    {
        if (amount <= 0) return true;
        if (TotalSouls < amount) return false;
        TotalSouls -= amount;
        return true;
    }

    public static int AwardBossKillSouls(int bossWaveNumber)
    {
        int souls = 15 + Mathf.Min(5, Mathf.Max(0, bossWaveNumber - 1)) * 8;
        MatchBossSoulsEarned += souls;
        AddPermanentSouls(souls);
        return souls;
    }

    public static int ProcessEndOfMatchGoldToSouls(int totalPersonalGoldEarnedInMatch, int sharedGoldRemaining)
    {
        if (matchEndConversionDone) return MatchGoldConvertedSoulsEarned;
        matchEndConversionDone = true;

        int effectiveGoldPool = Mathf.Max(0, totalPersonalGoldEarnedInMatch) + Mathf.RoundToInt(Mathf.Max(0, sharedGoldRemaining) * 0.5f);
        int convertedSouls = Mathf.FloorToInt(effectiveGoldPool / 150f);

        if (convertedSouls > 0)
        {
            MatchGoldConvertedSoulsEarned = convertedSouls;
            AddPermanentSouls(convertedSouls);
        }
        return MatchGoldConvertedSoulsEarned;
    }

    public static string GetCharacterStableId(CharacterData data)
    {
        if (data == null) return "Default";
        string check = (data.name + " " + data.characterName + " " + data.characterNameKey).ToLowerInvariant();
        return ResolveStableIdFromString(check, data.name);
    }

    public static string ResolveStableIdFromString(string rawCheck, string fallbackName = "Warrior")
    {
        if (string.IsNullOrEmpty(rawCheck)) return fallbackName;
        string check = rawCheck.ToLowerInvariant();


        if (check.Contains("magma") || check.Contains("pyro") || check.Contains("ates") || check.Contains("ateþ"))
            return "Magma";
        if (check.Contains("alien") || check.Contains("uzay"))
            return "Alien";
        if (check.Contains("archer") || check.Contains("okcu") || check.Contains("okçu") || check.Contains("bow"))
            return "Archer";
        if (check.Contains("chimp") || check.Contains("monkey") || check.Contains("maymun") || check.Contains("muz") || check.Contains("fast"))
            return "Chimpanzee";
        if (check.Contains("knight") || check.Contains("sovalye") || check.Contains("þövalye") || check.Contains("tank"))
            return "Knight";
        if (check.Contains("diver") || check.Contains("dalgic") || check.Contains("dalgýç"))
            return "Diver";
        if (check.Contains("magic") || check.Contains("mage") || check.Contains("buyucu") || check.Contains("büyücü") || check.Contains("wizard"))
            return "Magician";
        if (check.Contains("soldier") || check.Contains("asker"))
            return "Soldier";
        if (check.Contains("arch") || check.Contains("arkeolog") || check.Contains("arcaeolog"))
            return "Archaeologist";

        return string.IsNullOrEmpty(fallbackName) ? "Warrior" : fallbackName;
    }

    public static int GetCharacterLevelById(string stableId)
    {
        if (string.IsNullOrEmpty(stableId)) return 0;
        if (Application.isPlaying && isTemporaryTestSession && tempSessionCharLevels.TryGetValue(stableId, out int tmpLvl))
        {
            return Mathf.Clamp(tmpLvl, 0, MAX_CHARACTER_MASTERY_LEVEL);
        }
        return GetPermanentCharacterLevelById(stableId);
    }

    public static int GetPermanentCharacterLevelById(string stableId)
    {
        return Mathf.Clamp(PlayerPrefs.GetInt(PREFS_CHAR_LEVEL_PREFIX + stableId, 0), 0, MAX_CHARACTER_MASTERY_LEVEL);
    }

    public static int GetCharacterLevel(CharacterData data)
    {
        if (data == null) return 0;
        return GetCharacterLevelById(GetCharacterStableId(data));
    }

    public static bool IsCharacterMaxLevel(CharacterData data)
    {
        return GetCharacterLevel(data) >= MAX_CHARACTER_MASTERY_LEVEL;
    }

    public static int GetUpgradeCostForNextLevel(CharacterData data)
    {
        int curLvl = GetCharacterLevel(data);
        if (curLvl >= MAX_CHARACTER_MASTERY_LEVEL) return 0;
        float raw = 10f * Mathf.Pow(1.28f, curLvl) + (curLvl * 5f);
        return Mathf.RoundToInt(raw);
    }

    public static bool TryUpgradeCharacter(CharacterData data)
    {
        if (data == null) return false;
        int curLvl = GetCharacterLevel(data);
        if (curLvl >= MAX_CHARACTER_MASTERY_LEVEL) return false;

        int cost = GetUpgradeCostForNextLevel(data);
        if (!TrySpendSouls(cost)) return false;

        string id = GetCharacterStableId(data);
        int nextLvl = curLvl + 1;

        if (Application.isPlaying && isTemporaryTestSession)
        {
            tempSessionCharLevels[id] = nextLvl;
        }
        else
        {
            PlayerPrefs.SetInt(PREFS_CHAR_LEVEL_PREFIX + id, nextLvl);
            PlayerPrefs.Save();
            if (Application.isPlaying)
                AchievementService.RecordUpgrade(nextLvl);
        }

        OnCharacterLevelChanged?.Invoke(id);
        return true;
    }

    public static float GetSegmentedBarFillAmount(int level)
    {
        int clamped = Mathf.Clamp(level, 0, MAX_CHARACTER_MASTERY_LEVEL);
        if (clamped <= 0) return 0f;
        if (clamped >= MAX_CHARACTER_MASTERY_LEVEL) return 1f;

        const float barStartUV = 0.046f;
        const float barEndUV = 0.954f;
        float t = clamped / (float)MAX_CHARACTER_MASTERY_LEVEL;
        return Mathf.Lerp(barStartUV, barEndUV, t);
    }

    // Karakterin doðuþtan gelen gerçek baz deðerlerini (PlayerStats ile %100 ayný) döndürür
    public static void GetCharacterInnateBaseStats(
        CharacterData data,
        out float innateMaxHp,
        out float innateMoveSpeed,
        out float innateJumpForce,
        out float innateDamageMult,
        out float innateArmor,
        out float innateCritChance)
    {
        string id = GetCharacterStableId(data);
        innateMaxHp = data != null ? data.baseMaxHealth : 100f;
        innateMoveSpeed = data != null ? data.baseMoveSpeed : 10f;
        innateJumpForce = data != null ? data.baseJumpForce : 4f;
        innateDamageMult = data != null ? data.baseDamageMultiplier : 1f;
        innateArmor = 0f;
        innateCritChance = 0f;

        switch (id)
        {
            case "Magma":
                innateMaxHp = 105f; innateMoveSpeed = 10.6f; innateDamageMult = 1.10f; innateCritChance = 10f;
                break;
            case "Alien":
                innateMaxHp = 115f; innateMoveSpeed = 11.0f; innateDamageMult = 1.15f;
                break;
            case "Archer":
                innateMaxHp = 90f; innateMoveSpeed = 11.2f; innateCritChance = 20f;
                break;
            case "Chimpanzee":
                innateMaxHp = 95f; innateMoveSpeed = 13.5f; innateJumpForce = 5.2f;
                break;
            case "Knight":
                innateMaxHp = 160f; innateMoveSpeed = 9.2f; innateArmor = 35f; innateDamageMult = 1.15f;
                break;
            case "Diver":
                innateMaxHp = 130f; innateMoveSpeed = 9.5f; innateArmor = 20f;
                break;
            case "Magician":
                innateMaxHp = 85f; innateMoveSpeed = 10.2f; innateDamageMult = 1.15f;
                break;
            case "Soldier":
                innateMaxHp = 110f; innateMoveSpeed = 10.0f; innateDamageMult = 1.20f; innateCritChance = 15f;
                break;
            case "Archaeologist":
                innateMaxHp = 105f; innateMoveSpeed = 10.5f;
                break;
        }
    }

    public static void GetUpgradedCharacterStats(
        CharacterData data,
        out int level,
        out float baseMaxHp,
        out float baseMoveSpeed,
        out float baseJumpForce,
        out float baseDamageMult,
        out float upgradedMaxHp,
        out float upgradedMoveSpeed,
        out float upgradedJumpForce,
        out float upgradedDamageMult,
        out float bonusArmor,
        out float bonusCritChance)
    {
        level = GetCharacterLevel(data);
        GetCharacterInnateBaseStats(data, out baseMaxHp, out baseMoveSpeed, out baseJumpForce, out baseDamageMult, out _, out _);

        upgradedMaxHp = Mathf.Round(baseMaxHp * (1f + (level * 0.04f)));
        upgradedMoveSpeed = baseMoveSpeed + (level * 0.15f);
        upgradedJumpForce = baseJumpForce + (level * 0.08f);
        upgradedDamageMult = baseDamageMult + (level * 0.04f);
        bonusArmor = level * 2f;
        bonusCritChance = level * 1f;
    }
}