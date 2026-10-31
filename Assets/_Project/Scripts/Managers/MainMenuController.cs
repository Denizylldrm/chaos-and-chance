using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class MainMenuController : MonoBehaviour
{
    [Header("Sahne Ayarý")]
    public string gameSceneName = "Scene_Deniz";

    [Header("Paneller (Ekranlar)")]
    public GameObject mainPanel;
    public GameObject lobbyPanel;
    public GameObject settingsPanel;
    public GameObject multiplayerTopBar;

    [Header("Ayarlar - Dil Seçici (< DÝL >)")]
    public TextMeshProUGUI currentLanguageNameText;

    [Header("Karakter Veri Listesi")]
    public CharacterData[] availableCharacters;

    [Header("1. Karakter Seçim Izgarasý (Küçük Kare Çerçeveler)")]
    public Button[] characterFrameButtons;

    [Header("2. 3D Karakter Ön Ýnceleme Paneli (Týklanýnca Açýlan Panel)")]
    public GameObject characterInspectPanel;
    public RawImage preview3DRawImage;
    public TextMeshProUGUI selectedCharacterText;
    public Button confirmCharacterButton;

    [Header("3. Oyuncu Ýsimlerinin Altýndaki Seçilen Karakter Çerçeveleri")]
    public Image[] playerSlotPortraitImages;

    [Header("--- KADRAJ AYARLARI (CANLI TEST) ---")]
    [Tooltip("Ayarlarýný deðiþtirmek istediðin karakterin sýrasý (0 = Ýlk Karakter, 1 = Ýkinci)")]
    public int editingCharacterIndex = 0;

    [Header("Büyük Panel (3D Vitrin) Ayarlarý")]
    [Range(0.1f, 1.2f)] public float liveHeightRatio = 0.52f;
    [Range(0.4f, 3.0f)] public float liveDistanceMultiplier = 1.35f;
    [Range(-25f, 25f)] public float liveCameraPitch = 4f;

    [Header("Küçük Kare Fotoðraf (2D Portre) Ayarlarý")]
    [Range(0.1f, 1.2f)] public float portraitHeightRatio = 0.78f;
    [Range(0.25f, 2.5f)] public float portraitDistanceMultiplier = 0.55f;
    [Range(-25f, 25f)] public float portraitCameraPitch = 6f;

    [Header("Genel Kontroller")]
    public float previewRotateSpeed = 120f;

    [Header("Çok Oyunculu Oda & Lobi UI")]
    public TextMeshProUGUI lobbyStatusText;
    public Button startGameButton;
    public Button readyButton;
    public TextMeshProUGUI readyButtonText;

    [Header("Steam Test Modu")]
    public bool testSimulateFriendJoin = true;

    private int previewingCharacterIndex = -1;
    private int confirmedCharacterIndex = -1;
    private int currentPlayersInLobby = 1;
    private bool isLocalPlayerReady = false;

    // 3D Önizleme Stüdyosu Deðiþkenleri
    private GameObject studioRoot;
    private Camera studioCamera;
    private Transform previewSpawnPoint;
    private GameObject current3DPreviewInstance;
    private RenderTexture livePreviewRT;
    private Sprite[] generatedPortraits;

    private float currentModelMinY = 0f;
    private float currentModelHeight = 2f;

    // Canlý kaydýrýcý deðiþimi takibi
    private int lastEditingIndex = -1;
    private float lastLiveH, lastLiveD, lastLiveP;
    private float lastPortH, lastPortD, lastPortP;

    private void Awake()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (GameSessionManager.Instance == null)
        {
            GameObject sessionObj = new GameObject("GameSessionManager");
            sessionObj.AddComponent<GameSessionManager>();
        }

        Setup3DPreviewStudio();
        AutoBindSceneButtons();
    }

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += RefreshAllDynamicTexts;
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= RefreshAllDynamicTexts;
    }

    private void OnDestroy()
    {
        if (livePreviewRT != null)
        {
            livePreviewRT.Release();
            Destroy(livePreviewRT);
        }
        if (studioRoot != null)
        {
            Destroy(studioRoot);
        }
    }

    private void Start()
    {
        lastEditingIndex = -1; // Update metodunda ilk karede tetiklenmesini saðlar

        GenerateStatic3DPortraitsAndSetupGrid();
        ClearPlayerSlotPortraits();

        if (characterInspectPanel != null)
            characterInspectPanel.SetActive(false);

        ShowMainMenu();
        UpdateLanguageSelectorUI();
    }

    private void Update()
    {
        if (availableCharacters == null || availableCharacters.Length == 0) return;

        // editingCharacterIndex deðerini dizinin sýnýrlarý içinde güvenli tut
        editingCharacterIndex = Mathf.Clamp(editingCharacterIndex, 0, availableCharacters.Length - 1);
        CharacterData activeData = availableCharacters[editingCharacterIndex];

        // Inspector'dan baþka karaktere geçildiyse, slider'larý o karakterin mevcut ayarýna eþitle
        if (lastEditingIndex != editingCharacterIndex)
        {
            liveHeightRatio = activeData.customLiveHeightRatio;
            liveDistanceMultiplier = activeData.customLiveDistanceMult;
            liveCameraPitch = activeData.customLivePitch;

            portraitHeightRatio = activeData.customPortraitHeightRatio;
            portraitDistanceMultiplier = activeData.customPortraitDistanceMult;
            portraitCameraPitch = activeData.customPortraitPitch;

            lastLiveH = liveHeightRatio; lastLiveD = liveDistanceMultiplier; lastLiveP = liveCameraPitch;
            lastPortH = portraitHeightRatio; lastPortD = portraitDistanceMultiplier; lastPortP = portraitCameraPitch;

            lastEditingIndex = editingCharacterIndex;
        }

        // --- 1. KAYDIRICI (SLIDER) KONTROLLERÝ ---
        // Artýk bu blok panelin açýk olup olmamasýndan BAÐIMSIZ olarak her zaman çalýþýr!
        bool liveChanged = false;
        if (Mathf.Abs(lastLiveH - liveHeightRatio) > 0.001f ||
            Mathf.Abs(lastLiveD - liveDistanceMultiplier) > 0.001f ||
            Mathf.Abs(lastLiveP - liveCameraPitch) > 0.001f)
        {
            activeData.customLiveHeightRatio = liveHeightRatio;
            activeData.customLiveDistanceMult = liveDistanceMultiplier;
            activeData.customLivePitch = liveCameraPitch;

            lastLiveH = liveHeightRatio; lastLiveD = liveDistanceMultiplier; lastLiveP = liveCameraPitch;
            liveChanged = true;
        }

        bool portChanged = false;
        if (Mathf.Abs(lastPortH - portraitHeightRatio) > 0.001f ||
            Mathf.Abs(lastPortD - portraitDistanceMultiplier) > 0.001f ||
            Mathf.Abs(lastPortP - portraitCameraPitch) > 0.001f)
        {
            activeData.customPortraitHeightRatio = portraitHeightRatio;
            activeData.customPortraitDistanceMult = portraitDistanceMultiplier;
            activeData.customPortraitPitch = portraitCameraPitch;

            lastPortH = portraitHeightRatio; lastPortD = portraitDistanceMultiplier; lastPortP = portraitCameraPitch;
            portChanged = true;
        }

        // 2D Portre ayarý deðiþtiyse UI fotoðraflarýný yeniden çek
        if (portChanged)
        {
            GenerateStatic3DPortraitsAndSetupGrid();
            if (confirmedCharacterIndex >= 0)
            {
                UpdateLocalPlayerSlotPortrait(confirmedCharacterIndex);
            }
        }

        // --- 2. SADECE 3D PANEL AÇIKSA YAPILACAKLAR ---
        if (characterInspectPanel != null && characterInspectPanel.activeSelf && current3DPreviewInstance != null)
        {
            if (liveChanged && previewingCharacterIndex == editingCharacterIndex)
            {
                ApplyLiveCameraTransform(activeData);
            }

            if (Input.GetMouseButton(0))
            {
                float rotX = Input.GetAxis("Mouse X") * previewRotateSpeed * Time.deltaTime;
                current3DPreviewInstance.transform.Rotate(Vector3.up, -rotX, Space.World);
            }
        }
    }

    private void Setup3DPreviewStudio()
    {
        studioRoot = new GameObject("3D_CharacterPreviewStudio");
        studioRoot.transform.position = new Vector3(500f, -500f, 500f);

        previewSpawnPoint = new GameObject("PreviewSpawnPoint").transform;
        previewSpawnPoint.SetParent(studioRoot.transform, false);
        previewSpawnPoint.localPosition = Vector3.zero;
        previewSpawnPoint.localRotation = Quaternion.identity;

        GameObject camObj = new GameObject("StudioPreviewCamera");
        camObj.transform.SetParent(studioRoot.transform, false);

        studioCamera = camObj.AddComponent<Camera>();
        studioCamera.clearFlags = CameraClearFlags.SolidColor;
        studioCamera.backgroundColor = new Color(0.11f, 0.13f, 0.17f, 1f);
        studioCamera.fieldOfView = 40f;
        studioCamera.nearClipPlane = 0.05f;
        studioCamera.farClipPlane = 25f;
        studioCamera.enabled = false;

        livePreviewRT = new RenderTexture(1024, 1024, 24, RenderTextureFormat.ARGB32);
        livePreviewRT.antiAliasing = 4;
        livePreviewRT.Create();

        studioCamera.targetTexture = livePreviewRT;

        if (preview3DRawImage != null)
        {
            preview3DRawImage.texture = livePreviewRT;
        }
    }

    private void MeasureCharacterHeight(GameObject modelObj, out float minY, out float height)
    {
        Renderer[] renderers = modelObj.GetComponentsInChildren<Renderer>(true);
        if (renderers == null || renderers.Length == 0)
        {
            minY = 0f;
            height = 2f;
            return;
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        minY = bounds.min.y - previewSpawnPoint.position.y;
        height = Mathf.Max(0.5f, bounds.size.y);
    }

    private void ApplyLiveCameraTransform(CharacterData data)
    {
        if (studioCamera == null || data == null) return;

        float targetY = currentModelMinY + (currentModelHeight * data.customLiveHeightRatio);
        float distance = currentModelHeight * data.customLiveDistanceMult;

        studioCamera.transform.localPosition = new Vector3(0f, targetY, distance);
        studioCamera.transform.localEulerAngles = new Vector3(data.customLivePitch, 180f, 0f);
    }

    public void GenerateStatic3DPortraitsAndSetupGrid()
    {
        if (availableCharacters == null) return;

        bool wasLiveActive = current3DPreviewInstance != null && current3DPreviewInstance.activeSelf;
        if (wasLiveActive) current3DPreviewInstance.SetActive(false);

        generatedPortraits = new Sprite[availableCharacters.Length];

        for (int i = 0; i < availableCharacters.Length; i++)
        {
            CharacterData data = availableCharacters[i];
            if (data == null) continue;

            if (data.characterIcon != null)
            {
                generatedPortraits[i] = data.characterIcon;
            }
            else if (data.characterPrefab != null)
            {
                generatedPortraits[i] = CaptureStatic3DPortrait(data);
            }

            if (characterFrameButtons != null && i < characterFrameButtons.Length && characterFrameButtons[i] != null)
            {
                int capturedIndex = i;
                Button btn = characterFrameButtons[i];

                Image iconImage = FindPortraitImageOnButton(btn);
                if (iconImage != null && generatedPortraits[i] != null)
                {
                    iconImage.sprite = generatedPortraits[i];
                    iconImage.preserveAspect = true;
                    iconImage.color = Color.white;
                }

                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => OnClickCharacterFrame(capturedIndex));
            }
        }

        if (wasLiveActive)
        {
            current3DPreviewInstance.SetActive(true);

            // Paneli geri açarken sadece previewingCharacterIndex sýnýrlarý içindeyse uygula
            if (previewingCharacterIndex >= 0 && previewingCharacterIndex < availableCharacters.Length)
            {
                ApplyLiveCameraTransform(availableCharacters[previewingCharacterIndex]);
            }
        }
    }

    private Sprite CaptureStatic3DPortrait(CharacterData data)
    {
        GameObject tempModel = Instantiate(data.characterPrefab, previewSpawnPoint);
        tempModel.transform.localPosition = data.previewPositionOffset;
        tempModel.transform.localRotation = Quaternion.identity;
        tempModel.transform.localScale = Vector3.one * data.previewScale;

        StripGameplayComponentsForPreview(tempModel);

        Animator anim = tempModel.GetComponentInChildren<Animator>();
        if (anim != null)
        {
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            anim.SetBool("IsGrounded", true);
            anim.Update(0.1f);
        }

        MeasureCharacterHeight(tempModel, out float modelMinY, out float modelHeight);
        float targetY = modelMinY + (modelHeight * data.customPortraitHeightRatio);
        float distance = modelHeight * data.customPortraitDistanceMult;

        RenderTexture tempRT = RenderTexture.GetTemporary(512, 512, 24, RenderTextureFormat.ARGB32);
        studioCamera.transform.localPosition = new Vector3(0f, targetY, distance);
        studioCamera.transform.localEulerAngles = new Vector3(data.customPortraitPitch, 180f, 0f);
        studioCamera.targetTexture = tempRT;

        studioCamera.Render();

        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = tempRT;

        Texture2D snapshot = new Texture2D(512, 512, TextureFormat.RGB24, false);
        snapshot.ReadPixels(new Rect(0, 0, 512, 512), 0, 0);
        snapshot.Apply();

        RenderTexture.active = previous;

        studioCamera.targetTexture = livePreviewRT;
        RenderTexture.ReleaseTemporary(tempRT);

        DestroyImmediate(tempModel);

        return Sprite.Create(snapshot, new Rect(0, 0, snapshot.width, snapshot.height), new Vector2(0.5f, 0.5f));
    }

    private Image FindPortraitImageOnButton(Button btn)
    {
        Image[] images = btn.GetComponentsInChildren<Image>(true);
        foreach (Image img in images)
        {
            if (img.gameObject != btn.gameObject)
                return img;
        }
        return btn.GetComponent<Image>();
    }

    private void StripGameplayComponentsForPreview(GameObject modelObj)
    {
        modelObj.tag = "Untagged";

        MonoBehaviour[] scripts = modelObj.GetComponentsInChildren<MonoBehaviour>(true);
        foreach (MonoBehaviour script in scripts)
        {
            if (script == null) continue;
            if (script is PlayerMovement || script is PlayerStats || script is Weapon || script is OrbitSkill)
            {
                script.enabled = false;
            }
        }

        CharacterController cc = modelObj.GetComponentInChildren<CharacterController>();
        if (cc != null) cc.enabled = false;

        Rigidbody[] rbs = modelObj.GetComponentsInChildren<Rigidbody>(true);
        foreach (Rigidbody rb in rbs)
        {
            rb.useGravity = false;
            rb.isKinematic = true;
        }
    }

    public void OnClickCharacterFrame(int index)
    {
        if (isLocalPlayerReady) return;
        if (availableCharacters == null || index < 0 || index >= availableCharacters.Length) return;

        previewingCharacterIndex = index;
        editingCharacterIndex = index; // Bir karaktere týklandýðýnda ayar modunu otomatik ona geçirir

        CharacterData chosen = availableCharacters[previewingCharacterIndex];

        if (characterInspectPanel != null)
        {
            characterInspectPanel.SetActive(true);
        }

        SpawnLive3DPreviewModel(chosen);
        UpdateInspectPanelTexts(chosen);
    }

    public void SelectCharacter(int index) => OnClickCharacterFrame(index);

    private void SpawnLive3DPreviewModel(CharacterData data)
    {
        ClearLive3DPreviewModel();

        if (data == null || data.characterPrefab == null) return;

        current3DPreviewInstance = Instantiate(data.characterPrefab, previewSpawnPoint);
        current3DPreviewInstance.transform.localPosition = data.previewPositionOffset;
        current3DPreviewInstance.transform.localRotation = Quaternion.identity;
        current3DPreviewInstance.transform.localScale = Vector3.one * data.previewScale;

        StripGameplayComponentsForPreview(current3DPreviewInstance);

        Animator anim = current3DPreviewInstance.GetComponentInChildren<Animator>();
        if (anim != null)
        {
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            anim.SetFloat("InputX", 0f);
            anim.SetFloat("InputY", 0f);
            anim.SetBool("IsGrounded", true);
            anim.Update(0.05f);
        }

        MeasureCharacterHeight(current3DPreviewInstance, out currentModelMinY, out currentModelHeight);
        ApplyLiveCameraTransform(data);

        if (studioCamera != null) studioCamera.enabled = true;
        if (preview3DRawImage != null)
        {
            preview3DRawImage.texture = livePreviewRT;
            preview3DRawImage.enabled = true;
        }
    }

    private void ClearLive3DPreviewModel()
    {
        if (current3DPreviewInstance != null)
        {
            Destroy(current3DPreviewInstance);
            current3DPreviewInstance = null;
        }
        if (studioCamera != null) studioCamera.enabled = false;
    }

    private void UpdateInspectPanelTexts(CharacterData chosen)
    {
        if (selectedCharacterText == null || chosen == null) return;

        selectedCharacterText.text = LocalizationManager.Get(
            "CHAR_INFO_FORMAT",
            chosen.GetLocalizedName().ToUpper(),
            chosen.GetLocalizedDescription(),
            chosen.baseMaxHealth,
            chosen.baseMoveSpeed,
            chosen.baseJumpForce,
            chosen.baseDamageMultiplier
        );
    }

    public void OnClickConfirmCharacter()
    {
        if (isLocalPlayerReady) return;
        if (previewingCharacterIndex < 0 || previewingCharacterIndex >= availableCharacters.Length) return;

        confirmedCharacterIndex = previewingCharacterIndex;
        CharacterData confirmedData = availableCharacters[confirmedCharacterIndex];

        GameSessionManager.Instance.selectedCharacter = confirmedData;
        UpdateLocalPlayerSlotPortrait(confirmedCharacterIndex);
        OnClickCloseInspectPanel();
        UpdateLobbyUI();
    }

    public void OnClickCloseInspectPanel()
    {
        if (characterInspectPanel != null) characterInspectPanel.SetActive(false);
        ClearLive3DPreviewModel();
        previewingCharacterIndex = -1;
    }

    private void UpdateLocalPlayerSlotPortrait(int charIndex)
    {
        if (playerSlotPortraitImages == null || playerSlotPortraitImages.Length == 0) return;
        if (playerSlotPortraitImages[0] == null) return;

        if (charIndex >= 0 && generatedPortraits != null && charIndex < generatedPortraits.Length && generatedPortraits[charIndex] != null)
        {
            playerSlotPortraitImages[0].sprite = generatedPortraits[charIndex];
            playerSlotPortraitImages[0].preserveAspect = true;
            playerSlotPortraitImages[0].color = Color.white;
            playerSlotPortraitImages[0].enabled = true;
        }
    }

    private void ClearPlayerSlotPortraits()
    {
        if (playerSlotPortraitImages == null) return;
        foreach (Image slotImg in playerSlotPortraitImages)
        {
            if (slotImg != null)
            {
                slotImg.sprite = null;
                slotImg.color = new Color(1f, 1f, 1f, 0.15f);
            }
        }
    }

    private void AutoBindSceneButtons()
    {
        Dictionary<string, string> textToKeyMap = new Dictionary<string, string>()
        {
            { "TEK OYUNCULU", "BTN_SINGLEPLAYER" },
            { "ÇOK OYUNCULU", "BTN_MULTIPLAYER" },
            { "AYARLAR", "BTN_SETTINGS" },
            { "DÝL", "LBL_LANGUAGE" },
            { "DÝLÝ", "LBL_LANGUAGE" },
            { "DÝL:", "LBL_LANGUAGE" },
            { "ÇIKIÞ", "BTN_QUIT" },
            { "2 KÝÞÝ", "BTN_2PLAYERS" },
            { "3 KÝÞÝ", "BTN_3PLAYERS" },
            { "4 KÝÞÝ", "BTN_4PLAYERS" },
            { "GÝZLÝLÝK DEÐÝÞTÝR", "BTN_PRIVACY" },
            { "GÝZLÝLÝK", "BTN_PRIVACY" },
            { "PRIVACY", "BTN_PRIVACY" },
            { "+ ARKADAÞ DAVET ET", "BTN_INVITE" },
            { "ARKADAÞ DAVET ET", "BTN_INVITE" },
            { "+ INVITE FRIEND", "BTN_INVITE" },
            { "HIZLI SEÇ", "BTN_CHAR_FAST" },
            { "TANK SEÇ", "BTN_CHAR_TANK" },
            { "SEÇ", "BTN_CONFIRM_CHAR" },
            { "KAPAT", "BTN_CLOSE_PREVIEW" },
            { "OYUNU BAÞLAT", "BTN_START_GAME" },
            { "GERÝ DÖN", "BTN_BACK" }
        };

        TMP_Text[] allTexts = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (TMP_Text tmp in allTexts)
        {
            if (tmp == selectedCharacterText || tmp == lobbyStatusText ||
                tmp == readyButtonText || tmp == currentLanguageNameText)
                continue;

            LocalizedText loc = tmp.GetComponent<LocalizedText>();
            if (loc != null && !string.IsNullOrEmpty(loc.translationKey))
                continue;

            string cleanText = tmp.text.Trim().ToUpperInvariant();
            if (textToKeyMap.TryGetValue(cleanText, out string matchedKey))
            {
                if (loc == null) loc = tmp.gameObject.AddComponent<LocalizedText>();
                loc.SetKey(matchedKey);
            }
        }
    }

    private void RefreshAllDynamicTexts()
    {
        if (previewingCharacterIndex >= 0 && previewingCharacterIndex < availableCharacters.Length)
        {
            UpdateInspectPanelTexts(availableCharacters[previewingCharacterIndex]);
        }
        UpdateLobbyUI();
        UpdateLanguageSelectorUI();
    }

    private void UpdateLanguageSelectorUI()
    {
        if (currentLanguageNameText != null)
        {
            currentLanguageNameText.text = LocalizationManager.Get("LANG_NAME");
        }
    }

    public void OnClickOpenSettings()
    {
        OnClickCloseInspectPanel();
        mainPanel.SetActive(false);
        lobbyPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(true);
        UpdateLanguageSelectorUI();
    }

    public void OnClickNextLanguage() => LocalizationManager.NextLanguage();
    public void OnClickPreviousLanguage() => LocalizationManager.PreviousLanguage();
    public void OnClickToggleLanguage() => LocalizationManager.NextLanguage();
    public void OnClickSetLanguage(string langCode) => LocalizationManager.SetLanguage(langCode);

    public void ShowMainMenu()
    {
        OnClickCloseInspectPanel();
        mainPanel.SetActive(true);
        lobbyPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    public void OnClickSingleplayer()
    {
        GameSessionManager.Instance.ConfigureSingleplayer();
        currentPlayersInLobby = 1;
        isLocalPlayerReady = false;

        ResetLobbySelectionState();

        mainPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        lobbyPanel.SetActive(true);
        if (multiplayerTopBar != null) multiplayerTopBar.SetActive(false);

        UpdateLobbyUI();
    }

    public void OnClickMultiplayer()
    {
        GameSessionManager.Instance.ConfigureMultiplayer(2, LobbyPrivacy.FriendsOnly);
        currentPlayersInLobby = 1;
        isLocalPlayerReady = false;

        ResetLobbySelectionState();

        mainPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        lobbyPanel.SetActive(true);
        if (multiplayerTopBar != null) multiplayerTopBar.SetActive(true);

        UpdateLobbyUI();
    }

    private void ResetLobbySelectionState()
    {
        OnClickCloseInspectPanel();
        confirmedCharacterIndex = -1;
        GameSessionManager.Instance.selectedCharacter = null;
        ClearPlayerSlotPortraits();
    }

    public void OnClickQuit() => Application.Quit();

    public void SetRoomCapacity(int capacity)
    {
        GameSessionManager.Instance.ConfigureMultiplayer(capacity, GameSessionManager.Instance.privacy);
        if (currentPlayersInLobby > capacity) currentPlayersInLobby = capacity;
        isLocalPlayerReady = false;
        UpdateLobbyUI();
    }

    public void ToggleRoomPrivacy()
    {
        LobbyPrivacy newPrivacy = (GameSessionManager.Instance.privacy == LobbyPrivacy.FriendsOnly)
            ? LobbyPrivacy.Public
            : LobbyPrivacy.FriendsOnly;

        GameSessionManager.Instance.ConfigureMultiplayer(GameSessionManager.Instance.maxPlayers, newPrivacy);
        UpdateLobbyUI();
    }

    public void OnClickInviteFriend()
    {
        int max = GameSessionManager.Instance.maxPlayers;
        if (currentPlayersInLobby >= max) return;
        if (testSimulateFriendJoin) OnPlayerJoinedLobby();
    }

    public void OnPlayerJoinedLobby()
    {
        int max = GameSessionManager.Instance.maxPlayers;
        if (currentPlayersInLobby < max)
        {
            currentPlayersInLobby++;
            isLocalPlayerReady = false;
            UpdateLobbyUI();
        }
    }

    public void OnPlayerLeftLobby()
    {
        if (currentPlayersInLobby > 1)
        {
            currentPlayersInLobby--;
            isLocalPlayerReady = false;
            UpdateLobbyUI();
        }
    }

    public void OnClickToggleReady()
    {
        if (confirmedCharacterIndex < 0 && !isLocalPlayerReady) return;
        isLocalPlayerReady = !isLocalPlayerReady;
        if (isLocalPlayerReady) OnClickCloseInspectPanel();
        UpdateLobbyUI();
    }

    public void OnClickStartGame()
    {
        if (confirmedCharacterIndex < 0 || GameSessionManager.Instance.selectedCharacter == null) return;

        if (GameSessionManager.Instance.isMultiplayer)
        {
            int max = GameSessionManager.Instance.maxPlayers;
            if (currentPlayersInLobby < max || !isLocalPlayerReady) return;
        }

        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);

        OnClickCloseInspectPanel();
        SceneManager.LoadScene(gameSceneName);
    }

    private void UpdateLobbyUI()
    {
        int max = GameSessionManager.Instance.maxPlayers;
        bool isRoomFull = (currentPlayersInLobby >= max);
        bool hasSelectedCharacter = (confirmedCharacterIndex >= 0 && GameSessionManager.Instance.selectedCharacter != null);

        if (characterFrameButtons != null)
        {
            foreach (Button btn in characterFrameButtons)
            {
                if (btn != null) btn.interactable = !isLocalPlayerReady;
            }
        }

        if (readyButton != null) readyButton.interactable = hasSelectedCharacter;

        if (lobbyStatusText != null)
        {
            string charWarning = !hasSelectedCharacter ? "\n" + LocalizationManager.Get("LOBBY_SELECT_CHAR_PROMPT") : "";

            if (!GameSessionManager.Instance.isMultiplayer)
            {
                lobbyStatusText.text = LocalizationManager.Get("LOBBY_SINGLEPLAYER_INFO") + charWarning;
            }
            else
            {
                string privacyStr = (GameSessionManager.Instance.privacy == LobbyPrivacy.FriendsOnly)
                    ? LocalizationManager.Get("PRIVACY_FRIENDS")
                    : LocalizationManager.Get("PRIVACY_PUBLIC");

                string roomRequirementMsg = isRoomFull
                    ? LocalizationManager.Get("LOBBY_ROOM_FULL")
                    : LocalizationManager.Get("LOBBY_WAITING_PLAYERS", max - currentPlayersInLobby);

                lobbyStatusText.text = LocalizationManager.Get(
                    "LOBBY_STATUS_FORMAT",
                    max,
                    privacyStr,
                    currentPlayersInLobby,
                    roomRequirementMsg
                ) + charWarning;
            }
        }

        if (readyButtonText != null)
        {
            readyButtonText.text = isLocalPlayerReady
                ? LocalizationManager.Get("BTN_READY_CANCEL")
                : LocalizationManager.Get("BTN_READY");
        }

        if (startGameButton != null)
        {
            if (!GameSessionManager.Instance.isMultiplayer)
            {
                startGameButton.interactable = hasSelectedCharacter;
            }
            else
            {
                startGameButton.interactable = isRoomFull && isLocalPlayerReady && hasSelectedCharacter;
            }
        }
    }
}