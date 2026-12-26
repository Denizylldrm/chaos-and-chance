using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public static class GameSettingsManager
{
    public static bool IsInitialized = false;

    // Varsayýlan (Default) Deðerler - Yüksek kayýtlarý dengelemek için daha yumuþak baþlatýlýr
    public const float DEFAULT_MASTER_VOL = 0.70f;
    public const float DEFAULT_MUSIC_VOL = 0.45f;
    public const float DEFAULT_SFX_VOL = 0.65f;
    public const bool DEFAULT_MANUAL_AIM = false; // Varsayýlan: Auto Aim (Otomatik Ateþ)
    public const float DEFAULT_CAM_SENS = 3.0f;
    public const float DEFAULT_CAM_DIST = 6.5f;
    public const int DEFAULT_HERTZ_INDEX = 2; // 144 Hz

    // Aktif Ayarlar
    public static int ResolutionIndex = 0;
    public static int HertzIndex = DEFAULT_HERTZ_INDEX;
    public static int MonitorIndex = 0;
    public static bool IsFullscreen = true;
    public static float MasterVolume = DEFAULT_MASTER_VOL;
    public static float MusicVolume = DEFAULT_MUSIC_VOL;
    public static float SfxVolume = DEFAULT_SFX_VOL;
    public static bool IsManualAim = DEFAULT_MANUAL_AIM;
    public static float CameraSensitivity = DEFAULT_CAM_SENS;
    public static float CameraDistance = DEFAULT_CAM_DIST;

    public static readonly int[] SupportedHertz = { 60, 120, 144, 165, 240, 360 };
    public static List<Vector2Int> AvailableResolutions = new List<Vector2Int>();

    public static Action OnSettingsChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Init()
    {
        if (IsInitialized) return;
        IsInitialized = true;

        BuildResolutionList();
        LoadFromPrefs();
        ApplyAllSettings();
    }

    public static void BuildResolutionList()
    {
        AvailableResolutions.Clear();
        Resolution[] unityRes = Screen.resolutions;
        if (unityRes != null && unityRes.Length > 0)
        {
            for (int i = 0; i < unityRes.Length; i++)
            {
                Vector2Int candidate = new Vector2Int(unityRes[i].width, unityRes[i].height);
                if (candidate.x < 1024 || candidate.y < 720) continue;
                if (!AvailableResolutions.Contains(candidate))
                    AvailableResolutions.Add(candidate);
            }
        }

        if (AvailableResolutions.Count == 0)
        {
            AvailableResolutions.Add(new Vector2Int(1280, 720));
            AvailableResolutions.Add(new Vector2Int(1600, 900));
            AvailableResolutions.Add(new Vector2Int(1920, 1080));
            AvailableResolutions.Add(new Vector2Int(2560, 1440));
            AvailableResolutions.Add(new Vector2Int(3840, 2160));
        }
    }

    public static void LoadFromPrefs()
    {
        if (AvailableResolutions.Count == 0) BuildResolutionList();

        int defaultResIdx = AvailableResolutions.Count - 1;
        for (int i = 0; i < AvailableResolutions.Count; i++)
        {
            if (AvailableResolutions[i].x == Screen.currentResolution.width &&
                AvailableResolutions[i].y == Screen.currentResolution.height)
            {
                defaultResIdx = i;
                break;
            }
        }

        ResolutionIndex = Mathf.Clamp(PlayerPrefs.GetInt("Set_ResIdx", defaultResIdx), 0, Mathf.Max(0, AvailableResolutions.Count - 1));
        HertzIndex = Mathf.Clamp(PlayerPrefs.GetInt("Set_HzIdx", DEFAULT_HERTZ_INDEX), 0, SupportedHertz.Length - 1);
        MonitorIndex = Mathf.Clamp(PlayerPrefs.GetInt("Set_MonIdx", 0), 0, Mathf.Max(0, Display.displays.Length - 1));
        IsFullscreen = PlayerPrefs.GetInt("Set_Fullscreen", 1) == 1;

        if (PlayerPrefs.GetInt("Set_VolMigrated_v2", 0) == 0)
        {
            PlayerPrefs.SetInt("Set_VolMigrated_v2", 1);
            PlayerPrefs.SetFloat("Set_MasterVol", DEFAULT_MASTER_VOL);
            PlayerPrefs.SetFloat("Set_MusicVol", DEFAULT_MUSIC_VOL);
            PlayerPrefs.SetFloat("Set_SfxVol", DEFAULT_SFX_VOL);
            PlayerPrefs.Save();
        }

        MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("Set_MasterVol", DEFAULT_MASTER_VOL));
        MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("Set_MusicVol", DEFAULT_MUSIC_VOL));
        SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("Set_SfxVol", DEFAULT_SFX_VOL));

        IsManualAim = PlayerPrefs.GetInt("Set_ManualAim", DEFAULT_MANUAL_AIM ? 1 : 0) == 1;
        CameraSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("Set_CamSens", DEFAULT_CAM_SENS), 0.5f, 10.0f);
        CameraDistance = Mathf.Clamp(PlayerPrefs.GetFloat("Set_CamDist", DEFAULT_CAM_DIST), 3.5f, 11.0f);
    }

    public static void SaveToPrefs()
    {
        PlayerPrefs.SetInt("Set_ResIdx", ResolutionIndex);
        PlayerPrefs.SetInt("Set_HzIdx", HertzIndex);
        PlayerPrefs.SetInt("Set_MonIdx", MonitorIndex);
        PlayerPrefs.SetInt("Set_Fullscreen", IsFullscreen ? 1 : 0);

        PlayerPrefs.SetFloat("Set_MasterVol", MasterVolume);
        PlayerPrefs.SetFloat("Set_MusicVol", MusicVolume);
        PlayerPrefs.SetFloat("Set_SfxVol", SfxVolume);

        PlayerPrefs.SetInt("Set_ManualAim", IsManualAim ? 1 : 0);
        PlayerPrefs.SetFloat("Set_CamSens", CameraSensitivity);
        PlayerPrefs.SetFloat("Set_CamDist", CameraDistance);
        PlayerPrefs.Save();
    }

    public static void ResetToDefaults()
    {
        if (AvailableResolutions.Count == 0) BuildResolutionList();
        ResolutionIndex = Mathf.Max(0, AvailableResolutions.Count - 1);
        HertzIndex = DEFAULT_HERTZ_INDEX;
        MonitorIndex = 0;
        IsFullscreen = true;

        MasterVolume = DEFAULT_MASTER_VOL;
        MusicVolume = DEFAULT_MUSIC_VOL;
        SfxVolume = DEFAULT_SFX_VOL;

        IsManualAim = DEFAULT_MANUAL_AIM;
        CameraSensitivity = DEFAULT_CAM_SENS;
        CameraDistance = DEFAULT_CAM_DIST;

        SaveToPrefs();
        ApplyAllSettings();
    }

    public static void ApplyAllSettings()
    {
        if (!Application.isPlaying) return;

        // 1. Çözünürlük, Tam Ekran ve Hertz
        if (AvailableResolutions.Count == 0) BuildResolutionList();
        ResolutionIndex = Mathf.Clamp(ResolutionIndex, 0, AvailableResolutions.Count - 1);
        Vector2Int res = AvailableResolutions[ResolutionIndex];
        int targetHz = SupportedHertz[Mathf.Clamp(HertzIndex, 0, SupportedHertz.Length - 1)];

        FullScreenMode fsMode = IsFullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        RefreshRate rr = new RefreshRate() { numerator = (uint)targetHz, denominator = 1u };
        Screen.SetResolution(res.x, res.y, fsMode, rr);
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = targetHz;

        // 2. Çoklu Monitör Geçiþi
        try
        {
            List<DisplayInfo> displayLayout = new List<DisplayInfo>();
            Screen.GetDisplayLayout(displayLayout);
            if (displayLayout.Count > 1 && MonitorIndex >= 0 && MonitorIndex < displayLayout.Count)
            {
                DisplayInfo targetDisplay = displayLayout[MonitorIndex];
                Screen.MoveMainWindowTo(in targetDisplay, new Vector2Int(targetDisplay.width / 2, targetDisplay.height / 2));
            }
        }
        catch { }

        // 3. Genel Ses, Müzik ve SFX Ses Seviyeleri (Birbirinden Baðýmsýz Ayrýþtýrýlmýþ)
        AudioListener.volume = 1f;
        ApplyAudioVolumesToSceneSources();
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.RefreshVolumes();
        }

        // 4. Sahnedeki Aktif Kameralar ve Silahlar
        CameraController[] cams = UnityEngine.Object.FindObjectsByType<CameraController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < cams.Length; i++)
        {
            if (cams[i] != null)
            {
                cams[i].mouseSensitivity = CameraSensitivity;
                cams[i].distance = CameraDistance;
            }
        }

        Weapon[] weapons = UnityEngine.Object.FindObjectsByType<Weapon>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < weapons.Length; i++)
        {
            if (weapons[i] != null)
            {
                weapons[i].autoAimAndFire = !IsManualAim;
            }
        }

        OnSettingsChanged?.Invoke();
    }

    public static void ApplyAudioVolumesToSceneSources()
    {
        if (!Application.isPlaying) return;
        AudioSource[] sources = UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < sources.Length; i++)
        {
            AudioSource src = sources[i];
            if (src == null) continue;
            string n = src.gameObject.name.ToLowerInvariant();
            bool isMusic = src.loop || n.Contains("music") || n.Contains("bgm") || n.Contains("muzik") || n.Contains("müzik") || n.Contains("ambient");
            src.volume = isMusic ? (MusicVolume * MasterVolume) : (SfxVolume * MasterVolume);
        }
    }

    public static void BuildOrUpdateSettingsPanelUI(GameObject settingsPanelRoot, bool includeLanguageRow, UnityEngine.Events.UnityAction onCloseClicked)
    {
        if (settingsPanelRoot == null) return;
        Init();

        RectTransform rootRT = settingsPanelRoot.GetComponent<RectTransform>();
        if (rootRT == null) rootRT = settingsPanelRoot.AddComponent<RectTransform>();

         rootRT.localScale = Vector3.one;

         if (rootRT.sizeDelta.x < 100f || rootRT.sizeDelta.y < 100f)
        {
            rootRT.anchorMin = new Vector2(0.5f, 0.5f);
            rootRT.anchorMax = new Vector2(0.5f, 0.5f);
            rootRT.pivot = new Vector2(0.5f, 0.5f);
            rootRT.anchoredPosition = Vector2.zero;
            rootRT.sizeDelta = new Vector2(1020f, 760f);
        }

        Image rootBg = settingsPanelRoot.GetComponent<Image>();
        if (rootBg == null) rootBg = settingsPanelRoot.AddComponent<Image>();
        rootBg.color = new Color(0.08f, 0.11f, 0.16f, 0.97f);

        Transform contentContainer = settingsPanelRoot.transform.Find("ModernSettings_Content");
        if (contentContainer == null)
        {
            for (int i = 0; i < settingsPanelRoot.transform.childCount; i++)
            {
                Transform ch = settingsPanelRoot.transform.GetChild(i);
                if (ch != null && ch.name != "ModernSettings_Content")
                    ch.gameObject.SetActive(false);
            }

            GameObject containerObj = new GameObject("ModernSettings_Content");
            containerObj.transform.SetParent(settingsPanelRoot.transform, false);
            RectTransform cRT = containerObj.AddComponent<RectTransform>();
            cRT.anchorMin = Vector2.zero;
            cRT.anchorMax = Vector2.one;
            cRT.offsetMin = Vector2.zero;
            cRT.offsetMax = Vector2.zero;
            contentContainer = containerObj.transform;
        }
        else
        {
            for (int i = contentContainer.childCount - 1; i >= 0; i--)
            {
                GameObject chObj = contentContainer.GetChild(i).gameObject;
                if (Application.isPlaying) UnityEngine.Object.Destroy(chObj);
                else UnityEngine.Object.DestroyImmediate(chObj);
            }
        }

        TextMeshProUGUI headerTxt = CreateText(contentContainer, "Header_Title", LocalizationManager.Get("BTN_SETTINGS"), Vector2.zero, new Vector2(600f, 40f), 26f, new Color(0.48f, 0.91f, 1f, 1f), TextAlignmentOptions.Center);
        // Center of the title plaque in the settings panel sprite.
        Vector2 plaqueCenter = new Vector2(0.5f, 0.9285f);
        headerTxt.rectTransform.anchorMin = plaqueCenter;
        headerTxt.rectTransform.anchorMax = plaqueCenter;
        AddLocalizedKey(headerTxt, "BTN_SETTINGS");

        float curY = 232f;
        float rowStep = 44f;

        TextMeshProUGUI langValTxt = null;
        if (includeLanguageRow)
        {
            CreateSelectorRow(contentContainer, "Row_Language", "LBL_LANGUAGE", curY,
                out langValTxt,
                () => { LocalizationManager.PreviousLanguage(); },
                () => { LocalizationManager.NextLanguage(); });
            curY -= rowStep;
        }

        CreateSelectorRow(contentContainer, "Row_Resolution", "SET_RESOLUTION", curY,
            out TextMeshProUGUI resValTxt,
            () => {
                if (AvailableResolutions.Count == 0) BuildResolutionList();
                ResolutionIndex = (ResolutionIndex - 1 + AvailableResolutions.Count) % AvailableResolutions.Count;
                SaveToPrefs(); ApplyAllSettings();
            },
            () => {
                if (AvailableResolutions.Count == 0) BuildResolutionList();
                ResolutionIndex = (ResolutionIndex + 1) % AvailableResolutions.Count;
                SaveToPrefs(); ApplyAllSettings();
            });
        curY -= rowStep;

        CreateSelectorRow(contentContainer, "Row_Hertz", "SET_HERTZ", curY,
            out TextMeshProUGUI hzValTxt,
            () => {
                HertzIndex = (HertzIndex - 1 + SupportedHertz.Length) % SupportedHertz.Length;
                SaveToPrefs(); ApplyAllSettings();
            },
            () => {
                HertzIndex = (HertzIndex + 1) % SupportedHertz.Length;
                SaveToPrefs(); ApplyAllSettings();
            });
        curY -= rowStep;

        CreateSelectorRow(contentContainer, "Row_Fullscreen", "SET_FULLSCREEN", curY,
            out TextMeshProUGUI fsValTxt,
            () => { IsFullscreen = !IsFullscreen; SaveToPrefs(); ApplyAllSettings(); },
            () => { IsFullscreen = !IsFullscreen; SaveToPrefs(); ApplyAllSettings(); });
        curY -= rowStep;

        CreateSelectorRow(contentContainer, "Row_Monitor", "SET_MONITOR", curY,
            out TextMeshProUGUI monValTxt,
            () => {
                int maxMon = Mathf.Max(1, Display.displays.Length);
                MonitorIndex = (MonitorIndex - 1 + maxMon) % maxMon;
                SaveToPrefs(); ApplyAllSettings();
            },
            () => {
                int maxMon = Mathf.Max(1, Display.displays.Length);
                MonitorIndex = (MonitorIndex + 1) % maxMon;
                SaveToPrefs(); ApplyAllSettings();
            });
        curY -= rowStep;

        CreateSelectorRow(contentContainer, "Row_AimMode", "SET_AIM_MODE", curY,
            out TextMeshProUGUI aimValTxt,
            () => { IsManualAim = !IsManualAim; SaveToPrefs(); ApplyAllSettings(); },
            () => { IsManualAim = !IsManualAim; SaveToPrefs(); ApplyAllSettings(); });
        curY -= rowStep;

        Slider masterSlider = CreateSliderRow(contentContainer, "Row_MasterVol", "SET_MASTER_VOL", curY, 0f, 1f, MasterVolume,
            out TextMeshProUGUI masterValTxt,
            (val) => { MasterVolume = val; SaveToPrefs(); ApplyAllSettings(); });
        curY -= rowStep;

        Slider musicSlider = CreateSliderRow(contentContainer, "Row_MusicVol", "SET_MUSIC_VOL", curY, 0f, 1f, MusicVolume,
            out TextMeshProUGUI musicValTxt,
            (val) => { MusicVolume = val; SaveToPrefs(); ApplyAllSettings(); });
        curY -= rowStep;

        Slider sfxSlider = CreateSliderRow(contentContainer, "Row_SfxVol", "SET_SFX_VOL", curY, 0f, 1f, SfxVolume,
            out TextMeshProUGUI sfxValTxt,
            (val) => { SfxVolume = val; SaveToPrefs(); ApplyAllSettings(); });
        curY -= rowStep;

        Slider sensSlider = CreateSliderRow(contentContainer, "Row_CamSens", "SET_CAM_SENS", curY, 0.5f, 10.0f, CameraSensitivity,
            out TextMeshProUGUI sensValTxt,
            (val) => { CameraSensitivity = val; SaveToPrefs(); ApplyAllSettings(); });
        curY -= rowStep;

        Slider distSlider = CreateSliderRow(contentContainer, "Row_CamDist", "SET_CAM_DIST", curY, 3.5f, 11.0f, CameraDistance,
            out TextMeshProUGUI distValTxt,
            (val) => { CameraDistance = val; SaveToPrefs(); ApplyAllSettings(); });

        Button resetBtn = CreateActionBtn(contentContainer, "Btn_ResetDefaults", "BTN_RESET_DEFAULTS", new Vector2(-135f, -276f), new Vector2(240f, 42f), new Color(0.22f, 0.28f, 0.36f, 1f), Color.white);
        Button closeBtn = CreateActionBtn(contentContainer, "Btn_CloseSettings", "BTN_BACK", new Vector2(135f, -276f), new Vector2(210f, 42f), new Color(0.20f, 0.78f, 0.42f, 1f), Color.white);

        void RefreshVisualLabels()
        {
            if (AvailableResolutions.Count == 0) BuildResolutionList();
            if (langValTxt != null)
            {
                LocalizationManager.EnsureFontSupportForText(langValTxt);
                langValTxt.text = LocalizationManager.Get("LANG_NAME");
            }
            if (resValTxt != null && AvailableResolutions.Count > 0)
            {
                Vector2Int r = AvailableResolutions[Mathf.Clamp(ResolutionIndex, 0, AvailableResolutions.Count - 1)];
                resValTxt.text = $"{r.x} x {r.y}";
            }
            if (hzValTxt != null)
            {
                int hz = SupportedHertz[Mathf.Clamp(HertzIndex, 0, SupportedHertz.Length - 1)];
                hzValTxt.text = $"{hz} Hz";
            }
            if (fsValTxt != null)
            {
                LocalizationManager.EnsureFontSupportForText(fsValTxt);
                fsValTxt.text = IsFullscreen ? LocalizationManager.Get("MODE_FULLSCREEN") : LocalizationManager.Get("MODE_WINDOWED");
            }
            if (monValTxt != null)
            {
                int totalMon = Mathf.Max(1, Display.displays.Length);
                monValTxt.text = $"Display {Mathf.Clamp(MonitorIndex + 1, 1, totalMon)} / {totalMon}";
            }
            if (aimValTxt != null)
            {
                LocalizationManager.EnsureFontSupportForText(aimValTxt);
                aimValTxt.text = IsManualAim ? LocalizationManager.Get("AIM_MANUAL") : LocalizationManager.Get("AIM_AUTO");
                aimValTxt.color = IsManualAim ? new Color(1f, 0.86f, 0.28f, 1f) : new Color(0.45f, 1f, 0.58f, 1f);
            }
            if (masterValTxt != null) masterValTxt.text = $"%{Mathf.RoundToInt(MasterVolume * 100f)}";
            if (musicValTxt != null) musicValTxt.text = $"%{Mathf.RoundToInt(MusicVolume * 100f)}";
            if (sfxValTxt != null) sfxValTxt.text = $"%{Mathf.RoundToInt(SfxVolume * 100f)}";
            if (sensValTxt != null) sensValTxt.text = $"{CameraSensitivity:0.0}";
            if (distValTxt != null) distValTxt.text = $"{CameraDistance:0.0}m";

            if (masterSlider != null) masterSlider.SetValueWithoutNotify(MasterVolume);
            if (musicSlider != null) musicSlider.SetValueWithoutNotify(MusicVolume);
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(SfxVolume);
            if (sensSlider != null) sensSlider.SetValueWithoutNotify(CameraSensitivity);
            if (distSlider != null) distSlider.SetValueWithoutNotify(CameraDistance);
        }

        resetBtn.onClick.AddListener(() => {
            ResetToDefaults();
            RefreshVisualLabels();
        });

        if (onCloseClicked != null)
            closeBtn.onClick.AddListener(onCloseClicked);

        OnSettingsChanged -= RefreshVisualLabels;
        OnSettingsChanged += RefreshVisualLabels;
        LocalizationManager.OnLanguageChanged -= RefreshVisualLabels;
        LocalizationManager.OnLanguageChanged += RefreshVisualLabels;

        RefreshVisualLabels();
        UIJuiceAnimator.AnimatePanelOpen(settingsPanelRoot);
    }

    private static void CreateSelectorRow(Transform parent, string rowName, string labelKey, float posY, out TextMeshProUGUI valueText, UnityEngine.Events.UnityAction onPrev, UnityEngine.Events.UnityAction onNext)
    {
        GameObject rowObj = new GameObject(rowName);
        rowObj.transform.SetParent(parent, false);
        RectTransform rt = rowObj.AddComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(0f, posY);
        rt.sizeDelta = new Vector2(740f, 38f);

        Image rowBg = rowObj.AddComponent<Image>();
        rowBg.color = new Color(0.12f, 0.16f, 0.23f, 0.88f);

        TextMeshProUGUI lbl = CreateText(rowObj.transform, "Label", LocalizationManager.Get(labelKey), new Vector2(-180f, 0f), new Vector2(340f, 34f), 17f, Color.white, TextAlignmentOptions.Left);
        AddLocalizedKey(lbl, labelKey);

        Button prevBtn = CreateActionBtn(rowObj.transform, "Btn_Prev", "<", new Vector2(35f, 0f), new Vector2(40f, 32f), new Color(0.20f, 0.27f, 0.38f, 1f), Color.white);
        valueText = CreateText(rowObj.transform, "ValueText", "-", new Vector2(185f, 0f), new Vector2(240f, 34f), 16.5f, new Color(1f, 0.90f, 0.40f, 1f), TextAlignmentOptions.Center);
        Button nextBtn = CreateActionBtn(rowObj.transform, "Btn_Next", ">", new Vector2(335f, 0f), new Vector2(40f, 32f), new Color(0.20f, 0.27f, 0.38f, 1f), Color.white);

        prevBtn.onClick.AddListener(onPrev);
        nextBtn.onClick.AddListener(onNext);
    }

    private static Slider CreateSliderRow(Transform parent, string rowName, string labelKey, float posY, float minVal, float maxVal, float curVal, out TextMeshProUGUI valueText, UnityEngine.Events.UnityAction<float> onValueChanged)
    {
        GameObject rowObj = new GameObject(rowName);
        rowObj.transform.SetParent(parent, false);
        RectTransform rt = rowObj.AddComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(0f, posY);
        rt.sizeDelta = new Vector2(740f, 38f);

        Image rowBg = rowObj.AddComponent<Image>();
        rowBg.color = new Color(0.12f, 0.16f, 0.23f, 0.88f);

        TextMeshProUGUI lbl = CreateText(rowObj.transform, "Label", LocalizationManager.Get(labelKey), new Vector2(-180f, 0f), new Vector2(340f, 34f), 17f, Color.white, TextAlignmentOptions.Left);
        AddLocalizedKey(lbl, labelKey);

        GameObject sliderObj = new GameObject("Slider");
        sliderObj.transform.SetParent(rowObj.transform, false);
        RectTransform sRT = sliderObj.AddComponent<RectTransform>();
        sRT.anchoredPosition = new Vector2(145f, 0f);
        sRT.sizeDelta = new Vector2(240f, 18f);

        Image sBg = sliderObj.AddComponent<Image>();
        sBg.color = new Color(0.06f, 0.08f, 0.12f, 1f);

        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderObj.transform, false);
        RectTransform faRT = fillArea.AddComponent<RectTransform>();
        faRT.anchorMin = Vector2.zero; faRT.anchorMax = Vector2.one;
        faRT.offsetMin = new Vector2(2f, 2f); faRT.offsetMax = new Vector2(-2f, -2f);

        GameObject fillObj = new GameObject("Fill");
        fillObj.transform.SetParent(fillArea.transform, false);
        RectTransform fRT = fillObj.AddComponent<RectTransform>();
        fRT.anchorMin = Vector2.zero; fRT.anchorMax = Vector2.one;
        fRT.offsetMin = Vector2.zero; fRT.offsetMax = Vector2.zero;
        Image fillImg = fillObj.AddComponent<Image>();
        fillImg.color = new Color(0.22f, 0.82f, 0.98f, 1f);

        GameObject handleObj = new GameObject("Handle");
        handleObj.transform.SetParent(sliderObj.transform, false);
        RectTransform hRT = handleObj.AddComponent<RectTransform>();
        hRT.sizeDelta = new Vector2(18f, 26f);
        Image handleImg = handleObj.AddComponent<Image>();
        handleImg.color = Color.white;

        Slider slider = sliderObj.AddComponent<Slider>();
        slider.fillRect = fRT;
        slider.handleRect = hRT;
        slider.targetGraphic = handleImg;
        slider.minValue = minVal;
        slider.maxValue = maxVal;
        slider.value = curVal;

        valueText = CreateText(rowObj.transform, "ValueText", "", new Vector2(315f, 0f), new Vector2(80f, 34f), 16f, new Color(0.48f, 0.91f, 1f, 1f), TextAlignmentOptions.Right);

        slider.onValueChanged.AddListener(onValueChanged);
        return slider;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, string content, Vector2 pos, Vector2 size, float fontSize, Color color, TextAlignmentOptions align)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        LocalizationManager.EnsureFontSupportForText(tmp);
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.alignment = align;
        return tmp;
    }

    private static Button CreateActionBtn(Transform parent, string name, string labelOrKey, Vector2 pos, Vector2 size, Color bgColor, Color txtColor)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent, false);
        RectTransform rt = btnObj.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = btnObj.AddComponent<Image>();
        img.color = bgColor;

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = img;

        GameObject txtObj = new GameObject("Text (TMP)");
        txtObj.transform.SetParent(btnObj.transform, false);
        RectTransform txtRT = txtObj.AddComponent<RectTransform>();
        txtRT.anchorMin = Vector2.zero; txtRT.anchorMax = Vector2.one;
        txtRT.offsetMin = Vector2.zero; txtRT.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
        LocalizationManager.EnsureFontSupportForText(tmp);
        tmp.fontSize = 15.5f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = txtColor;
        tmp.alignment = TextAlignmentOptions.Center;

        if (labelOrKey.StartsWith("BTN_") || labelOrKey.StartsWith("SET_"))
        {
            tmp.text = LocalizationManager.Get(labelOrKey);
            AddLocalizedKey(tmp, labelOrKey);
        }
        else
        {
            tmp.text = labelOrKey;
        }

        if (btn.GetComponent<UIButtonJuice>() == null)
            btn.gameObject.AddComponent<UIButtonJuice>();

        return btn;
    }

    private static void AddLocalizedKey(TextMeshProUGUI tmp, string key)
    {
        if (tmp == null || string.IsNullOrEmpty(key)) return;
        LocalizedText loc = tmp.GetComponent<LocalizedText>();
        if (loc == null) loc = tmp.gameObject.AddComponent<LocalizedText>();
        loc.SetKey(key);
    }
}

// ====================================================================================================
// PROFESYONEL UI ANÝMASYON VE SES SÝSTEMÝ (HOVER / CLICK SESÝ VE YAYLANMA EFEKTÝ)
// ====================================================================================================
public class UIButtonJuice : MonoBehaviour,
    UnityEngine.EventSystems.IPointerEnterHandler,
    UnityEngine.EventSystems.IPointerExitHandler,
    UnityEngine.EventSystems.IPointerDownHandler,
    UnityEngine.EventSystems.IPointerUpHandler
{
    public float hoverScale = 1.07f;
    public float pressScale = 0.93f;
    public float smoothSpeed = 16f;

    private Vector3 baseScale = Vector3.one;
    private float targetMultiplier = 1f;
    private bool isHovered = false;
    private bool initialized = false;
    private Button btn;

    private void Awake()
    {
        InitScale();
    }

    private void InitScale()
    {
        if (initialized) return;
        initialized = true;
        baseScale = transform.localScale;
        if (baseScale.sqrMagnitude < 0.001f) baseScale = Vector3.one;
        btn = GetComponent<Button>();
    }

    private void OnEnable()
    {
        InitScale();
        targetMultiplier = 1f;
        isHovered = false;
        transform.localScale = baseScale;
    }

    private void OnDisable()
    {
        if (initialized)
            transform.localScale = baseScale;
    }

    private void Update()
    {
        if (btn != null && !btn.interactable)
        {
            targetMultiplier = 1f;
        }
        Vector3 desired = baseScale * targetMultiplier;
        transform.localScale = Vector3.Lerp(transform.localScale, desired, Time.unscaledDeltaTime * smoothSpeed);
    }

    public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData eventData)
    {
        if (btn != null && !btn.interactable) return;
        isHovered = true;
        targetMultiplier = hoverScale;
        AudioManager.PlayUIHover();
    }

    public void OnPointerExit(UnityEngine.EventSystems.PointerEventData eventData)
    {
        isHovered = false;
        targetMultiplier = 1f;
    }

    public void OnPointerDown(UnityEngine.EventSystems.PointerEventData eventData)
    {
        if (btn != null && !btn.interactable) return;
        targetMultiplier = pressScale;
        AudioManager.PlayUIClick();
    }

    public void OnPointerUp(UnityEngine.EventSystems.PointerEventData eventData)
    {
        if (btn != null && !btn.interactable) return;
        targetMultiplier = isHovered ? hoverScale : 1f;
    }
}

public class UIPanelPopAnimator : MonoBehaviour
{
    private Vector3 baseScale = Vector3.one;
    private CanvasGroup canvasGroup;
    private float animTimer = 0f;
    private const float ANIM_DURATION = 0.20f;
    private bool isAnimating = false;
    private bool initialized = false;

    private void Awake()
    {
        UIPanelPopAnimator[] allAnims = GetComponents<UIPanelPopAnimator>();
        if (allAnims.Length > 1 && allAnims[0] != this)
        {
            Destroy(this);
            return;
        }
        Init();
    }

    private void Init()
    {
        if (initialized) return;
        initialized = true;

        // SENÝN EDÝTÖRDE VERDÝÐÝN SCALE DEÐERÝNÝ KORUR! (Sadece 0 ise 1 yapar)
        baseScale = transform.localScale;
        if (baseScale.sqrMagnitude < 0.001f)
        {
            baseScale = Vector3.one;
            transform.localScale = baseScale;
        }

        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    private void OnEnable()
    {
        PlayPopOpen();
    }

    private void OnDisable()
    {
        isAnimating = false;
        if (initialized)
            transform.localScale = baseScale;
        if (canvasGroup != null) canvasGroup.alpha = 1f;
    }

    public void PlayPopOpen()
    {
        Init();
        animTimer = 0f;
        isAnimating = true;
        transform.localScale = baseScale * 0.88f;
        if (canvasGroup != null) canvasGroup.alpha = 0f;
    }

    private void Update()
    {
        if (!isAnimating) return;

        animTimer += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(animTimer / ANIM_DURATION);

        float c1 = 1.70158f;
        float c3 = c1 + 1f;
        float scaleT = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);

        transform.localScale = Vector3.LerpUnclamped(baseScale * 0.88f, baseScale, scaleT);
        if (canvasGroup != null)
            canvasGroup.alpha = Mathf.Clamp01(t * 1.4f);

        if (t >= 1f)
        {
            transform.localScale = baseScale;
            if (canvasGroup != null) canvasGroup.alpha = 1f;
            isAnimating = false;
        }
    }
}

public static class UIJuiceAnimator
{
    public static void AttachHoverJuiceToAllButtons(UnityEngine.SceneManagement.Scene scene)
    {
        Button[] buttons = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button b = buttons[i];
            if (b == null) continue;
            if (b.GetComponent<UIButtonJuice>() == null)
            {
                b.gameObject.AddComponent<UIButtonJuice>();
            }
        }
    }

    public static void AnimatePanelOpen(GameObject panelObj)
    {
        if (panelObj == null) return;
        UIPanelPopAnimator pop = panelObj.GetComponent<UIPanelPopAnimator>();
        if (pop == null) pop = panelObj.AddComponent<UIPanelPopAnimator>();
        pop.PlayPopOpen();
        AttachHoverJuiceToAllButtons(panelObj.scene);
    }
}