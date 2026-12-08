using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class AchievementsPanel : MonoBehaviour
{
    [Serializable]
    private sealed class PanelArt
    {
        public Sprite lockedSingle;
        public Sprite unlockedSingle;
        public Sprite lockedProgressive;
        public Sprite unlockedProgressive;
        public Sprite lockedSocket;
        public Sprite unlockedSocket;
        public Sprite lockedBadge;
        public Sprite earnedBadge;

        public Sprite RowSprite(bool progressive, bool unlocked)
        {
            return progressive
                ? (unlocked ? unlockedProgressive : lockedProgressive)
                : (unlocked ? unlockedSingle : lockedSingle);
        }
    }

    [SerializeField] private GameObject mainPanel;
    [SerializeField] private Button openButton;
    [SerializeField] private TMP_Text openLabel;
    [SerializeField] private PanelArt art;

    private static readonly Color Gold = new(1f, 0.89f, 0.62f);
    private static readonly Color Muted = new(0.76f, 0.82f, 0.89f);
    private static readonly Color LockedText = new(0.65f, 0.70f, 0.77f);

    [Serializable]
    private sealed class Row
    {
        public string apiId;
        [NonSerialized] public AchievementDefinition definition;
        public Image card;
        public Image socket;
        public Image icon;
        public Image badge;
        public TMP_Text title;
        public TMP_Text description;
        public TMP_Text status;
        public TMP_Text counter;
        public Image fill;
    }

    [SerializeField] private RectTransform overlay;
    [SerializeField] private Button closeButton;
    [SerializeField] private TMP_Text header;
    [SerializeField] private TMP_Text summary;
    [SerializeField] private ScrollRect scroll;
    [SerializeField] private List<Row> rows = new();

    internal Button CloseButton => closeButton;

    private bool rowsBound;

    private void Awake()
    {
        if (overlay != null) overlay.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += RefreshLocalizedText;
        RefreshLocalizedText();
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= RefreshLocalizedText;
        Close();
    }

    public void Open()
    {
        if (!isActiveAndEnabled || !mainPanel.activeInHierarchy) return;
        if (overlay == null || (!rowsBound && !BindRows())) return;

        RefreshLocalizedText();
        mainPanel.SetActive(false);
        overlay.SetAsLastSibling();
        overlay.gameObject.SetActive(true);
        Canvas.ForceUpdateCanvases();
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = 1;
        // Pointer hover can show the hover sprite when the Close button is not selected.
        if (Input.GetMouseButtonUp(0))
            EventSystem.current?.SetSelectedGameObject(null);
        else
            closeButton.Select();
        AchievementService.Changed += RefreshRows;
    }

    public void Close()
    {
        if (overlay == null || !overlay.gameObject.activeSelf) return;
        AchievementService.Changed -= RefreshRows;
        overlay.gameObject.SetActive(false);
        mainPanel.SetActive(true);
        openButton.Select();
    }

    private void Update()
    {
        if (overlay != null && overlay.gameObject.activeSelf && Input.GetKeyDown(KeyCode.Escape))
            Close();
    }

    private bool BindRows()
    {
        AchievementCatalog catalog = AchievementService.Catalog;
        if (catalog == null)
        {
            Debug.LogError("AchievementCatalog is missing.");
            return false;
        }

        var definitions = new Dictionary<string, AchievementDefinition>(StringComparer.Ordinal);
        foreach (AchievementDefinition definition in catalog.Definitions)
            definitions.Add(definition.ApiId, definition);

        foreach (Row row in rows)
        {
            if (!definitions.TryGetValue(row.apiId, out row.definition))
            {
                Debug.LogError($"Achievement definition '{row.apiId}' is missing.", this);
                return false;
            }
        }

        foreach (TMP_Text label in overlay.GetComponentsInChildren<TMP_Text>(true))
            LocalizationManager.EnsureFontSupportForText(label);

        rowsBound = true;
        return true;
    }

    private void RefreshLocalizedText()
    {
        if (openLabel != null)
        {
            LocalizationManager.EnsureFontSupportForText(openLabel);
            openLabel.text = LocalizationManager.Get("BTN_ACHIEVEMENTS");
        }

        if (!rowsBound) return;
        header.text = LocalizationManager.Get("ACH_UI_NAME");
        foreach (Row row in rows)
        {
            row.title.text = row.definition.Title;
            row.description.text = row.definition.Description;
        }
        RefreshRows();
    }

    private void RefreshRows()
    {
        int earned = 0;
        string earnedText = LocalizationManager.Get("ACH_UI_EARNED");
        string lockedText = LocalizationManager.Get("ACH_UI_LOCKED");
        foreach (Row row in rows)
        {
            AchievementProgress progress = AchievementService.GetProgress(row.definition);
            bool unlocked = progress.Unlocked;
            if (unlocked) earned++;

            row.card.sprite = art.RowSprite(row.definition.IsProgressive, unlocked);
            row.socket.sprite = unlocked ? art.unlockedSocket : art.lockedSocket;
            row.badge.sprite = unlocked ? art.earnedBadge : art.lockedBadge;
            row.icon.color = unlocked ? Color.white : new Color(0.45f, 0.49f, 0.55f, 0.70f);
            row.title.color = unlocked ? Color.white : LockedText;
            row.description.color = unlocked ? Muted : LockedText;
            row.status.text = unlocked ? earnedText : lockedText;
            row.status.color = unlocked ? Gold : Muted;
            if (row.counter == null) continue;

            int target = row.definition.TargetProgress;
            bool timeBased = row.definition.Metric is AchievementMetric.PlaytimeMinutes or AchievementMetric.BestRunMinutes;
            row.counter.text = LocalizationManager.Get(timeBased ? "ACH_UI_MINUTES" : "ACH_UI_PROGRESS", progress.CurrentProgress, target);
            row.fill.fillAmount = progress.CurrentProgress / (float)target;
        }
        summary.text = LocalizationManager.Get("ACH_UI_SUMMARY", earned, rows.Count);
    }
}
