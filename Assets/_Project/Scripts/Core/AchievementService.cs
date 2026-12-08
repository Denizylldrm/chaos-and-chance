using System;
using System.Collections.Generic;
using UnityEngine;

public readonly struct AchievementProgress
{
    public bool Unlocked { get; }
    public int CurrentProgress { get; }

    public AchievementProgress(bool unlocked, int currentProgress)
    {
        Unlocked = unlocked;
        CurrentProgress = currentProgress;
    }
}

public static class AchievementService
{
    private const string SaveKey = "ChaosAndChance.Achievements.v1";
    private const double CheckpointSeconds = 15;

    [Serializable]
    private sealed class SaveData
    {
        public bool startedRun;
        public bool openedMap;
        public bool usedEmote;
        public bool upgraded;
        public bool luckyResult;
        public int wins;
        public int eliminations;
        public double playtimeSeconds;
        public double bestRunSeconds;
        public int slotSpins;
        public int legendarySlotHits;
        public int upgradesBought;
        public int mapOpenings;
        public int emotesPlayed;
        public int masteryRank;
        public List<string> classes = new();
        public List<string> dances = new();
        public List<string> unlockedIds = new();
    }

    private static AchievementCatalog catalog;
    private static SaveData save;
    private static double pendingPlaytime;

    // A platform adapter can query the catalog after sign-in and recheck on changes.
    public static event Action Changed;
    public static event Action<AchievementDefinition> Unlocked;
    public static AchievementCatalog Catalog =>
        catalog != null ? catalog : catalog = Resources.Load<AchievementCatalog>("AchievementCatalog");

    private static SaveData State => save ??= Load();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ReadStartingProgress() => _ = State;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        catalog = null;
        save = null;
        pendingPlaytime = 0;
        Changed = null;
        Unlocked = null;
    }

    private static SaveData Load()
    {
        string json = PlayerPrefs.GetString(SaveKey);
        var loaded = new SaveData();
        try
        {
            if (!string.IsNullOrEmpty(json))
                JsonUtility.FromJsonOverwrite(json, loaded);
            loaded.classes ??= new List<string>();
            loaded.dances ??= new List<string>();
            loaded.unlockedIds ??= new List<string>();

            // Older saves recorded only these flags and the unique emotes.
            if (loaded.openedMap) loaded.mapOpenings = Mathf.Max(1, loaded.mapOpenings);
            if (loaded.upgraded) loaded.upgradesBought = Mathf.Max(1, loaded.upgradesBought);
            if (loaded.luckyResult) loaded.slotSpins = Mathf.Max(1, loaded.slotSpins);
            loaded.emotesPlayed = Mathf.Max(loaded.emotesPlayed, loaded.dances.Count, loaded.usedEmote ? 1 : 0);
        }
        catch (ArgumentException)
        {
            Debug.LogWarning("Could not read saved achievements.");
            loaded = new SaveData();
        }

        if (Catalog != null)
        {
            foreach (string characterClass in Catalog.Roster)
                loaded.masteryRank = Mathf.Max(loaded.masteryRank, MetaProgressionManager.GetPermanentCharacterLevelById(characterClass));

            // Existing progress may already qualify for an unlock before its ID was saved.
            foreach (AchievementDefinition definition in Catalog.Definitions)
            {
                if (GetMetricValue(definition, loaded) >= definition.TargetProgress && !loaded.unlockedIds.Contains(definition.ApiId))
                    loaded.unlockedIds.Add(definition.ApiId);
            }
        }
        return loaded;
    }

    public static AchievementProgress GetProgress(AchievementDefinition definition)
    {
        int progress = GetMetricValue(definition, State, pendingPlaytime);
        bool unlocked = progress >= definition.TargetProgress || State.unlockedIds.Contains(definition.ApiId);
        return new AchievementProgress(unlocked,
            unlocked ? definition.TargetProgress : Mathf.Clamp(progress, 0, definition.TargetProgress));
    }

    private static int GetMetricValue(AchievementDefinition definition, SaveData state, double playtime = 0) => definition.Metric switch
    {
        AchievementMetric.FirstRun => state.startedRun ? 1 : 0,
        AchievementMetric.Wins => state.wins,
        AchievementMetric.MapOpened => state.openedMap ? 1 : 0,
        AchievementMetric.Emotes => state.usedEmote ? 1 : 0,
        AchievementMetric.Upgrade => state.upgraded ? 1 : 0,
        AchievementMetric.CharacterClass => state.classes.Contains(definition.CharacterClass) ? 1 : 0,
        AchievementMetric.ClassesPlayed => state.classes.Count,
        AchievementMetric.PlaytimeMinutes => (int)((state.playtimeSeconds + playtime) / 60),
        AchievementMetric.Luck => state.luckyResult ? 1 : 0,
        AchievementMetric.Eliminations => state.eliminations,
        AchievementMetric.DistinctDances => state.dances.Count,
        AchievementMetric.SlotSpins => state.slotSpins,
        AchievementMetric.LegendarySlotHits => state.legendarySlotHits,
        AchievementMetric.UpgradesBought => state.upgradesBought,
        AchievementMetric.BestRunMinutes => (int)(state.bestRunSeconds / 60),
        AchievementMetric.MapOpenings => state.mapOpenings,
        AchievementMetric.EmotesPlayed => state.emotesPlayed,
        AchievementMetric.DanceRoster => CountRosterDances(state),
        AchievementMetric.MasteryRank => state.masteryRank,
        _ => 0
    };

    private static int CountRosterDances(SaveData state)
    {
        int count = 0;
        foreach (string danceId in Catalog.DanceRoster)
        {
            if (state.dances.Contains(danceId)) count++;
        }
        return count;
    }

    public static void RecordRunStarted(string characterClass)
    {
        bool isNewClass = false;
        if (Catalog != null && !State.classes.Contains(characterClass))
        {
            foreach (string rosterClass in Catalog.Roster)
            {
                if (rosterClass != characterClass) continue;
                State.classes.Add(characterClass);
                isNewClass = true;
                break;
            }
        }

        if (State.startedRun && !isNewClass) return;
        State.startedRun = true;
        Save();
    }

    public static void RecordPlaytime(float seconds, double runSeconds = 0)
    {
        if (seconds <= 0f) return;

        var state = State;
        double savedSeconds = state.playtimeSeconds;
        int previousBestMinutes = (int)(state.bestRunSeconds / 60);
        state.bestRunSeconds = Math.Max(state.bestRunSeconds, runSeconds);
        pendingPlaytime += seconds;
        if (pendingPlaytime >= CheckpointSeconds ||
            (int)((savedSeconds + pendingPlaytime) / 60) > (int)(savedSeconds / 60) ||
            (int)(state.bestRunSeconds / 60) > previousBestMinutes)
            Save();
    }

    public static void FlushPlaytime()
    {
        if (pendingPlaytime > 0) Save();
    }

    public static void RecordWin()
    {
        State.wins++;
        Save();
    }

    public static void RecordElimination(bool bossDefeated)
    {
        State.eliminations++;
        if (bossDefeated) State.wins++;
        Save();
    }

    public static void RecordMapOpened()
    {
        State.openedMap = true;
        State.mapOpenings++;
        Save();
    }

    public static void RecordUpgrade(int masteryRank = 0)
    {
        State.upgraded = true;
        State.upgradesBought++;
        State.masteryRank = Mathf.Max(State.masteryRank, masteryRank);
        Save();
    }

    public static void RecordSlotSpin()
    {
        State.slotSpins++;
        Save();
    }

    public static void RecordLegendarySlotHit()
    {
        State.luckyResult = true;
        State.legendarySlotHits++;
        Save();
    }

    public static void RecordLuckyResult() => SetFlag(ref State.luckyResult);

    public static void RecordEmote(string danceId)
    {
        State.usedEmote = true;
        State.emotesPlayed++;

        if (!string.IsNullOrEmpty(danceId) && !State.dances.Contains(danceId))
            State.dances.Add(danceId);

        Save();
    }

    private static void SetFlag(ref bool flag)
    {
        if (flag) return;
        flag = true;
        Save();
    }

    private static void Save()
    {
        SaveData state = State;
        state.playtimeSeconds += pendingPlaytime;
        pendingPlaytime = 0;

        List<AchievementDefinition> newlyUnlocked = null;
        if (Catalog != null)
        {
            foreach (AchievementDefinition definition in Catalog.Definitions)
            {
                if (state.unlockedIds.Contains(definition.ApiId) || GetMetricValue(definition, state) < definition.TargetProgress)
                    continue;

                state.unlockedIds.Add(definition.ApiId);
                (newlyUnlocked ??= new List<AchievementDefinition>()).Add(definition);
            }
        }

        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(state));
        PlayerPrefs.Save();
        if (newlyUnlocked != null)
        {
            foreach (AchievementDefinition definition in newlyUnlocked)
                Unlocked?.Invoke(definition);
        }
        Changed?.Invoke();
    }
}
