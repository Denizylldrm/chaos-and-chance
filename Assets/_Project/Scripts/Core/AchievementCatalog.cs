using System;
using System.Collections.Generic;
using UnityEngine;

public enum AchievementMetric
{
    FirstRun = 0,
    Wins = 1,
    MapOpened = 2,
    Emotes = 3,
    Upgrade = 4,
    CharacterClass = 5,
    ClassesPlayed = 6,
    PlaytimeMinutes = 7,
    Luck = 8,
    Eliminations = 9,
    DistinctDances = 10,
    SlotSpins = 11,
    LegendarySlotHits = 12,
    UpgradesBought = 13,
    BestRunMinutes = 14,
    MapOpenings = 15,
    EmotesPlayed = 16,
    DanceRoster = 17,
    MasteryRank = 18
}

[Serializable]
public sealed class AchievementDefinition
{
    [SerializeField] private string apiId;
    [SerializeField] private string titleKey;
    [SerializeField] private string descriptionKey;
    [SerializeField] private string subjectKey;
    [SerializeField] private Sprite icon;
    [SerializeField] private bool isProgressive;
    [SerializeField, Min(1)] private int targetProgress = 1;
    [SerializeField] private AchievementMetric metric;
    [SerializeField] private string characterClass;

    public string ApiId => apiId;
    public string Title => Localize(titleKey);
    public string Description => Localize(descriptionKey);
    public Sprite Icon => icon;
    public bool IsProgressive => isProgressive;
    public int TargetProgress => targetProgress;
    public AchievementMetric Metric => metric;
    public string CharacterClass => characterClass;

    private string Localize(string key)
    {
        return string.IsNullOrEmpty(subjectKey)
            ? LocalizationManager.Get(key, targetProgress)
            : LocalizationManager.Get(key, LocalizationManager.Get(subjectKey));
    }
}

public sealed class AchievementCatalog : ScriptableObject
{
    [SerializeField] private string[] roster;
    [SerializeField] private string[] danceRoster;
    [SerializeField] private AchievementDefinition[] definitions;
    [SerializeField] private Sprite unlockToastBackground;
    [SerializeField] private AudioClip unlockSound;

    public IReadOnlyList<string> Roster => roster;
    public IReadOnlyList<string> DanceRoster => danceRoster;
    public IReadOnlyList<AchievementDefinition> Definitions => definitions;
    public Sprite UnlockToastBackground => unlockToastBackground;
    public AudioClip UnlockSound => unlockSound;
}
