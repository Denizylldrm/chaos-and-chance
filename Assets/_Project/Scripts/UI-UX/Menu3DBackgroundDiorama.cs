#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Menu3DBackgroundDiorama : MonoBehaviour
{
    public static Menu3DBackgroundDiorama Instance;

    [Header("1. Kamera Sað-Sol Sinematik Salýným (Sway) Ayarlarý")]
    [Tooltip("Ana menüyü çeken 3D arka plan kamerasý")]
    public Camera backgroundCamera;
    [Tooltip("Kameranýn saða-sola gezinme merkez noktasý")]
    public Transform cameraCenterAnchor;
    [Tooltip("Kamera saða-sola giderken nereye baksýn?")]
    public Transform cameraLookAtTarget;
    [Range(0.2f, 8.0f)] public float horizontalSwayAmount = 2.2f;
    [Range(0.0f, 1.5f)] public float verticalBobAmount = 0.25f;
    [Range(0.05f, 2.0f)] public float swaySpeed = 0.38f;
    [Range(0f, 1f)] public float lookAtWeight = 0.85f;

    [Header("2. Sahne Dekorasyon Noktalarý")]
    public Transform stageEnvironmentRoot;
    public Transform jackpotSpot;
    public Transform[] characterSpots = new Transform[4];

    [Header("3. Otomatik Sahne Kurulum Prefablarý ve Oyun Ýçi Zemin/Dað Materyalleri")]
    public GameObject flatGroundPrefab;
    public GameObject mountainEdgePrefab;
    public GameObject jackpotMachinePrefab;
    [Tooltip("Oyun içindeki ArenaGenerator'da kullanýlan zemin materyali (Örn: rocky_terrain_02)")]
    public Material groundSurfaceMaterial;
    [Tooltip("Daðlarýn kaya materyali")]
    public Material mountainRockMaterial;
    [Tooltip("Daðlarýn kar materyali")]
    public Material mountainSnowMaterial;

    [Header("4. Panel Alfa (Saydamlýk) Ayarlarý (0-255 Cinsinden)")]
    [Tooltip("Açýksa LobbyPanel'in senin Inspector'da ayarladýðýn Image alfasýný ASLA ezmez!")]
    public bool respectManualLobbyPanelAlpha = false;
    [Tooltip("Ana Menü (Ýlk Ekran) arka plan alfasý (0 = Tam Þeffaf, 3D Dünya Net Görünür)")]
    [Range(0, 255)] public int mainPanelAlpha255 = 0;
    [Tooltip("Lobby Panel arka plan alfasý (185 = Arkadaki 3D karakterleri karartýr, menü hiç karýþmaz!)")]
    [Range(0, 255)] public int lobbyPanelAlpha255 = 185;

    [Header("5. Tüm Butonlarý 'Ayarlar' Butonu Stiline Çevir")]
    [Tooltip("Açýksa sahnedeki tüm beyaz/taþan butonlarý Ayarlar menüsündeki þýk koyu lacivert tasarýma çevirir")]
    public bool styleAllButtonsLikeSettings = true;

    private float swayTimer = 0f;

    private void Awake()
    {
        Instance = this;
        SetupCamerasForMenu();
        ApplyInGameGroundAndMountainMaterials();
        ApplyPanelBackdropAlphas();
        if (styleAllButtonsLikeSettings)
        {
            UpgradeAllMenuButtonsToSettingsStyle();
        }
        SanitizeAllStageObjectsForMenu();
    }

    private void Start()
    {
        ApplyInGameGroundAndMountainMaterials();
        ApplyPanelBackdropAlphas();
        if (styleAllButtonsLikeSettings)
        {
            UpgradeAllMenuButtonsToSettingsStyle();
        }
    }

    private void Update()
    {
        if (backgroundCamera == null || cameraCenterAnchor == null) return;

        swayTimer += Time.unscaledDeltaTime * swaySpeed;

        float offsetX = Mathf.Sin(swayTimer) * horizontalSwayAmount;
        float offsetY = Mathf.Cos(swayTimer * 1.7f) * verticalBobAmount;

        Vector3 targetPos = cameraCenterAnchor.position
                            + (cameraCenterAnchor.right * offsetX)
                            + (cameraCenterAnchor.up * offsetY);

        backgroundCamera.transform.position = targetPos;

        if (cameraLookAtTarget != null)
        {
            Vector3 dir = cameraLookAtTarget.position - backgroundCamera.transform.position;
            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion lookRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                backgroundCamera.transform.rotation = Quaternion.Slerp(cameraCenterAnchor.rotation, lookRot, lookAtWeight);
            }
        }
        else
        {
            backgroundCamera.transform.rotation = cameraCenterAnchor.rotation;
        }
    }

    // Ana menüdeki zeminin düz gri kalmasýný ve daðlarýn mor görünmesini %100 çözen metod!
    [ContextMenu("Zemin ve Dað Materyallerini Oyun Ýçi Materyallerle Þimdi Eþitle")]
    public void ApplyInGameGroundAndMountainMaterials()
    {
#if UNITY_EDITOR
        if (groundSurfaceMaterial == null)
            groundSurfaceMaterial = FindMaterialByKeyword("rocky_terrain", "terrain", "ground", "floor", "grass");
        if (mountainRockMaterial == null)
            mountainRockMaterial = FindMaterialByKeyword("rocks_ground", "rock", "cliff", "stone") ?? groundSurfaceMaterial;
        if (mountainSnowMaterial == null)
            mountainSnowMaterial = FindMaterialByKeyword("snow", "kar", "ice", "white");
#endif

        if (stageEnvironmentRoot == null)
        {
            GameObject existingStage = GameObject.Find("Menu_3D_Background_Stage");
            if (existingStage != null) stageEnvironmentRoot = existingStage.transform;
        }

        if (stageEnvironmentRoot == null) return;

        // 1. Sahnedeki tüm daðlara kaya ve kar materyallerini ata ve mesh'lerini yenile
        MountainWallGenerator[] mountains = stageEnvironmentRoot.GetComponentsInChildren<MountainWallGenerator>(true);
        foreach (MountainWallGenerator mGen in mountains)
        {
            if (mGen == null) continue;
            mGen.SetMaterialsExplicitly(mountainRockMaterial, mountainSnowMaterial);
        }

        // 2. Zemin karosuna ve daðlarýn düz tabanlarýna oyun içindeki gerçek zemin materyalini (groundSurfaceMaterial) uygula!
        if (groundSurfaceMaterial != null)
        {
            Transform envRoot = stageEnvironmentRoot.Find("Environment_GroundAndMountains");
            Transform searchRoot = envRoot != null ? envRoot : stageEnvironmentRoot;

            MeshRenderer[] renderers = searchRoot.GetComponentsInChildren<MeshRenderer>(true);
            foreach (MeshRenderer mr in renderers)
            {
                if (mr == null) continue;
                // Dað duvarýnýn kendisine, karakterlere ve Jackpot makinesine dokunma
                if (mr.GetComponent<MountainWallGenerator>() != null) continue;
                if (mr.GetComponentInParent<JackpotMachine>() != null) continue;
                if (mr.GetComponentInParent<Animator>() != null) continue;

                string n = mr.gameObject.name.ToLowerInvariant();
                if (n.Contains("plane010") || n.Contains("slot") || n.Contains("lever") ||
                    n.Contains("parachute") || n.Contains("psphere") || n.Contains("untitled"))
                    continue;

                mr.sharedMaterials = new Material[] { groundSurfaceMaterial };
            }
        }

        // 3. Ana menüdeki Jackpot prop'unun altýnda ekstra zemin karosu varsa gizle (Zaten Diorama_Ground var)
        if (jackpotSpot != null)
        {
            MeshRenderer[] jpRends = jackpotSpot.GetComponentsInChildren<MeshRenderer>(true);
            foreach (MeshRenderer mr in jpRends)
            {
                if (mr == null) continue;
                string n = mr.gameObject.name.ToLowerInvariant();
                if (n.Contains("plane010") || n.Contains("slot") || n.Contains("lever") ||
                    n.Contains("jackpotreels") || n.Contains("parachute") || n.Contains("psphere") || n.Contains("untitled"))
                    continue;

                if (mr.bounds.size.x > 12f || mr.bounds.size.z > 12f || n.Contains("tile") || n.Contains("ground") || n.Contains("cube"))
                {
                    mr.enabled = false;
                }
            }
        }
    }

    private void SetupCamerasForMenu()
    {
        if (backgroundCamera == null) backgroundCamera = Camera.main;

        Camera[] allCams = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Camera c in allCams)
        {
            if (c == null) continue;
            if (c.gameObject.name.Contains("StudioPreviewCamera") || c.targetTexture != null)
                continue;

            if (backgroundCamera == null) backgroundCamera = c;

            if (c != backgroundCamera)
            {
                c.enabled = false;
                AudioListener al = c.GetComponent<AudioListener>();
                if (al != null) al.enabled = false;
            }
        }

        if (backgroundCamera != null)
        {
            backgroundCamera.enabled = true;
            backgroundCamera.clearFlags = CameraClearFlags.Skybox;
            backgroundCamera.fieldOfView = 42f;
            backgroundCamera.nearClipPlane = 0.1f;
            backgroundCamera.farClipPlane = 400f;
            backgroundCamera.tag = "MainCamera";
        }
    }

    public void ApplyPanelBackdropAlphas()
    {
        MainMenuController menuCtrl = FindFirstObjectByType<MainMenuController>();
        if (menuCtrl == null) return;

        if (menuCtrl.mainPanel != null)
        {
            Image mainImg = menuCtrl.mainPanel.GetComponent<Image>();
            if (mainImg != null)
            {
                float a = Mathf.Clamp01(mainPanelAlpha255 / 255f);
                mainImg.color = new Color(0.06f, 0.08f, 0.12f, a);
            }
        }

        if (menuCtrl.lobbyPanel != null)
        {
            Image lobbyImg = menuCtrl.lobbyPanel.GetComponent<Image>();
            if (lobbyImg == null) lobbyImg = menuCtrl.lobbyPanel.AddComponent<Image>();

            if (!respectManualLobbyPanelAlpha)
            {
                float a = Mathf.Clamp01(lobbyPanelAlpha255 / 255f);
                lobbyImg.color = new Color(0.06f, 0.09f, 0.14f, a);
            }
            else if (lobbyImg.color.r > 0.5f && lobbyImg.color.g > 0.5f)
            {
                float manualAlpha = lobbyImg.color.a;
                lobbyImg.color = new Color(0.06f, 0.09f, 0.14f, manualAlpha);
            }
        }
    }

    [ContextMenu("Tüm Butonlarý Ayarlar Butonu Stiline Þimdi Çevir")]
    public void UpgradeAllMenuButtonsToSettingsStyle()
    {
        // Eðer sahnede ChaosChanceUIThemeInstaller varsa, Figma buton spritelarýný ezmemek için çýk
        if (FindFirstObjectByType<ChaosChanceUIThemeInstaller>() != null) return;

        MainMenuController menuCtrl = FindFirstObjectByType<MainMenuController>();
        if (menuCtrl == null) return;

        HashSet<Button> characterGridButtons = new HashSet<Button>();
        if (menuCtrl.characterFrameButtons != null)
        {
            foreach (Button b in menuCtrl.characterFrameButtons)
            {
                if (b != null) characterGridButtons.Add(b);
            }
        }

        Color settingsBlueBg = new Color(0.16f, 0.23f, 0.34f, 0.96f);
        Color actionGreenBg = new Color(0.18f, 0.72f, 0.38f, 0.98f);
        Color dangerRedBg = new Color(0.68f, 0.20f, 0.24f, 0.96f);

        Canvas rootCanvas = menuCtrl.GetComponentInParent<Canvas>();
        if (rootCanvas == null) rootCanvas = FindFirstObjectByType<Canvas>();
        if (rootCanvas == null) return;

        Button[] allButtons = rootCanvas.GetComponentsInChildren<Button>(true);
        foreach (Button btn in allButtons)
        {
            if (btn == null || characterGridButtons.Contains(btn)) continue;
            if (menuCtrl.settingsPanel != null && btn.transform.IsChildOf(menuCtrl.settingsPanel.transform))
                continue;

            RectTransform btnRT = btn.GetComponent<RectTransform>();
            Image btnImg = btn.GetComponent<Image>();
            TMP_Text txt = btn.GetComponentInChildren<TMP_Text>(true);

            string btnName = btn.gameObject.name.ToLowerInvariant();
            string rawText = txt != null && txt.text != null ? txt.text.Trim().ToUpperInvariant() : "";

            if (btnImg != null)
            {
                bool isPrimaryAction = btn == menuCtrl.startGameButton ||
                                       btn == menuCtrl.readyButton ||
                                       btn == menuCtrl.confirmCharacterButton ||
                                       btn == menuCtrl.confirmRoomSetupButton ||
                                       btn == menuCtrl.joinByCodeButton ||
                                       btnName.Contains("start") || btnName.Contains("ready") ||
                                       rawText.Contains("BAÞLAT") || rawText.Contains("START") || rawText.Contains("HAZIR");

                bool isDangerOrExit = btnName.Contains("quit") || btnName.Contains("exit") ||
                                      rawText.Contains("ÇIKIÞ") || rawText.Contains("QUIT");

                btnImg.color = isPrimaryAction ? actionGreenBg : (isDangerOrExit ? dangerRedBg : settingsBlueBg);

                Outline outline = btn.GetComponent<Outline>();
                if (outline == null) outline = btn.gameObject.AddComponent<Outline>();
                outline.effectColor = isPrimaryAction
                    ? new Color(0.45f, 1f, 0.65f, 0.65f)
                    : new Color(0.42f, 0.82f, 1f, 0.45f);
                outline.effectDistance = new Vector2(1.5f, -1.5f);
            }

            if (btnRT != null)
            {
                if (menuCtrl.mainPanel != null && btn.transform.parent == menuCtrl.mainPanel.transform)
                {
                    btnRT.sizeDelta = new Vector2(Mathf.Max(250f, btnRT.sizeDelta.x), Mathf.Max(46f, btnRT.sizeDelta.y));
                }
                else if (menuCtrl.lobbyRoomCodeBar != null && btn.transform.IsChildOf(menuCtrl.lobbyRoomCodeBar.transform))
                {
                    if (btn == menuCtrl.openRoomSettingsInLobbyButton)
                        btnRT.sizeDelta = new Vector2(Mathf.Max(260f, btnRT.sizeDelta.x), 38f);
                    else
                        btnRT.sizeDelta = new Vector2(Mathf.Max(135f, btnRT.sizeDelta.x), 36f);
                }
                else if (menuCtrl.lobbyPanel != null && btn.transform.IsChildOf(menuCtrl.lobbyPanel.transform))
                {
                    if (btnRT.sizeDelta.x < 195f)
                        btnRT.sizeDelta = new Vector2(205f, Mathf.Max(44f, btnRT.sizeDelta.y));
                    else if (btnRT.sizeDelta.y < 42f)
                        btnRT.sizeDelta = new Vector2(btnRT.sizeDelta.x, 44f);
                }
            }

            if (txt != null)
            {
                LocalizationManager.EnsureFontSupportForText(txt);
                txt.color = Color.white;
                txt.fontStyle = FontStyles.Bold;
                txt.alignment = TextAlignmentOptions.Center;
                txt.textWrappingMode = TextWrappingModes.NoWrap;
                txt.overflowMode = TextOverflowModes.Overflow;
                txt.enableAutoSizing = true;
                txt.fontSizeMin = 11f;
                txt.fontSizeMax = 18f;

                RectTransform txtRT = txt.GetComponent<RectTransform>();
                if (txtRT != null)
                {
                    txtRT.anchorMin = Vector2.zero;
                    txtRT.anchorMax = Vector2.one;
                    txtRT.offsetMin = new Vector2(10f, 4f);
                    txtRT.offsetMax = new Vector2(-10f, -4f);
                }
            }

            if (btn.GetComponent<UIButtonJuice>() == null)
                btn.gameObject.AddComponent<UIButtonJuice>();
        }

        if (menuCtrl.roomCodeValueText != null)
        {
            menuCtrl.roomCodeValueText.color = new Color(0.48f, 0.91f, 1f, 1f);
            menuCtrl.roomCodeValueText.textWrappingMode = TextWrappingModes.NoWrap;
        }

        if (menuCtrl.playerSlotNameTexts != null)
        {
            foreach (var nameTxt in menuCtrl.playerSlotNameTexts)
            {
                if (nameTxt != null)
                {
                    nameTxt.color = Color.white;
                }
            }
        }

        SpaceOutMainMenuButtons(menuCtrl);
    }

    private void SpaceOutMainMenuButtons(MainMenuController menuCtrl)
    {
        if (menuCtrl == null || menuCtrl.mainPanel == null) return;

        List<RectTransform> mainButtons = new List<RectTransform>();
        for (int i = 0; i < menuCtrl.mainPanel.transform.childCount; i++)
        {
            Transform ch = menuCtrl.mainPanel.transform.GetChild(i);
            if (ch != null && ch.GetComponent<Button>() != null)
            {
                mainButtons.Add(ch.GetComponent<RectTransform>());
            }
        }

        if (mainButtons.Count >= 3)
        {
            mainButtons.Sort((a, b) => b.anchoredPosition.y.CompareTo(a.anchoredPosition.y));
            float startY = mainButtons[0].anchoredPosition.y;
            float xPos = mainButtons[0].anchoredPosition.x;

            for (int i = 0; i < mainButtons.Count; i++)
            {
                mainButtons[i].anchoredPosition = new Vector2(xPos, startY - (i * 58f));
            }
        }
    }

    public void SanitizeAllStageObjectsForMenu()
    {
        if (stageEnvironmentRoot == null) return;

        MonoBehaviour[] allScripts = stageEnvironmentRoot.GetComponentsInChildren<MonoBehaviour>(true);
        foreach (MonoBehaviour s in allScripts)
        {
            if (s == null || s == this) continue;
            if (s is MountainWallGenerator || s is SmoothRampGenerator) continue;

            if (s is PlayerMovement || s is PlayerStats || s is Weapon ||
                s is PassiveAuraSkill || s is ShooterCameraSync || s is JackpotMachine ||
                s is Enemy || s is EnemySpawner || s is MarketSafeZone || s is InGameStore)
            {
                s.enabled = false;
            }
        }

        CharacterController[] ccs = stageEnvironmentRoot.GetComponentsInChildren<CharacterController>(true);
        foreach (var cc in ccs)
        {
            if (cc != null) cc.enabled = false;
        }

        Rigidbody[] rbs = stageEnvironmentRoot.GetComponentsInChildren<Rigidbody>(true);
        foreach (var rb in rbs)
        {
            if (rb != null)
            {
                rb.useGravity = false;
                rb.isKinematic = true;
            }
        }

        Animator[] anims = stageEnvironmentRoot.GetComponentsInChildren<Animator>(true);
        for (int i = 0; i < anims.Length; i++)
        {
            Animator anim = anims[i];
            if (anim == null) continue;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            anim.applyRootMotion = false;
            anim.SetFloat("InputX", 0f);
            anim.SetFloat("InputY", 0f);
            anim.SetBool("IsGrounded", true);
            anim.speed = Random.Range(0.92f, 1.08f);
        }
    }

#if UNITY_EDITOR
    [MenuItem("Tools/ChaosAndChance/1. Ana Menüye Canlý 3D Arka Plan Sahnesi (Diorama) Kur", false, 10)]
    public static void EditorCreateOrRebuildDiorama()
    {
        Menu3DBackgroundDiorama diorama = FindFirstObjectByType<Menu3DBackgroundDiorama>();
        if (diorama == null)
        {
            GameObject go = new GameObject("Menu3DBackground_Manager");
            diorama = go.AddComponent<Menu3DBackgroundDiorama>();
        }
        diorama.BuildDioramaStageInScene();
        Selection.activeGameObject = diorama.gameObject;
    }

    [ContextMenu("3D ARKA PLAN SAHNESÝNÝ (DIORAMA) ÞÝMDÝ OLUÞTUR / GÜNCELLE")]
    public void BuildDioramaStageInScene()
    {
        if (flatGroundPrefab == null) flatGroundPrefab = FindAssetPrefabByName("Flat");
        if (mountainEdgePrefab == null) mountainEdgePrefab = FindAssetPrefabByName("Edge");
        if (jackpotMachinePrefab == null) jackpotMachinePrefab = FindAssetPrefabByName("Jackpot");

        if (groundSurfaceMaterial == null)
            groundSurfaceMaterial = FindMaterialByKeyword("rocky_terrain", "terrain", "ground", "floor");
        if (mountainRockMaterial == null)
            mountainRockMaterial = FindMaterialByKeyword("rocks_ground", "rock", "cliff", "stone") ?? groundSurfaceMaterial;
        if (mountainSnowMaterial == null)
            mountainSnowMaterial = FindMaterialByKeyword("snow", "kar", "ice", "white");

        if (stageEnvironmentRoot == null)
        {
            GameObject existingStage = GameObject.Find("Menu_3D_Background_Stage");
            if (existingStage != null) stageEnvironmentRoot = existingStage.transform;
        }
        if (stageEnvironmentRoot == null)
        {
            GameObject stageObj = new GameObject("Menu_3D_Background_Stage");
            stageObj.transform.position = Vector3.zero;
            stageEnvironmentRoot = stageObj.transform;
        }

        if (cameraCenterAnchor == null)
        {
            Transform ex = stageEnvironmentRoot.Find("Camera_Center_Anchor");
            if (ex != null) cameraCenterAnchor = ex;
            else
            {
                GameObject anchorObj = new GameObject("Camera_Center_Anchor");
                anchorObj.transform.SetParent(stageEnvironmentRoot, false);
                anchorObj.transform.localPosition = new Vector3(0f, 2.35f, -7.8f);
                anchorObj.transform.localEulerAngles = new Vector3(6f, 0f, 0f);
                cameraCenterAnchor = anchorObj.transform;
            }
        }

        if (cameraLookAtTarget == null)
        {
            Transform ex = stageEnvironmentRoot.Find("Camera_LookAt_Target");
            if (ex != null) cameraLookAtTarget = ex;
            else
            {
                GameObject lookObj = new GameObject("Camera_LookAt_Target");
                lookObj.transform.SetParent(stageEnvironmentRoot, false);
                lookObj.transform.localPosition = new Vector3(0f, 1.45f, 1.5f);
                cameraLookAtTarget = lookObj.transform;
            }
        }

        if (backgroundCamera == null) backgroundCamera = Camera.main;
        if (backgroundCamera == null)
        {
            GameObject camObj = new GameObject("Menu_3D_Background_Camera");
            camObj.tag = "MainCamera";
            backgroundCamera = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
        }

        backgroundCamera.transform.position = cameraCenterAnchor.position;
        backgroundCamera.transform.rotation = cameraCenterAnchor.rotation;

        Transform envDecor = stageEnvironmentRoot.Find("Environment_GroundAndMountains");
        if (envDecor == null)
        {
            GameObject envObj = new GameObject("Environment_GroundAndMountains");
            envObj.transform.SetParent(stageEnvironmentRoot, false);
            envDecor = envObj.transform;

            if (flatGroundPrefab != null)
            {
                GameObject ground = (GameObject)PrefabUtility.InstantiatePrefab(flatGroundPrefab, envDecor);
                ground.name = "Diorama_Ground";
                ground.transform.localPosition = Vector3.zero;
            }
            else
            {
                GameObject fallbackGround = GameObject.CreatePrimitive(PrimitiveType.Plane);
                fallbackGround.name = "Diorama_Ground";
                fallbackGround.transform.SetParent(envDecor, false);
                fallbackGround.transform.localScale = new Vector3(6f, 1f, 6f);
            }

            if (mountainEdgePrefab != null)
            {
                GameObject mCenter = (GameObject)PrefabUtility.InstantiatePrefab(mountainEdgePrefab, envDecor);
                mCenter.name = "Backdrop_Mountain_Center";
                mCenter.transform.localPosition = new Vector3(0f, 0f, 22f);
                mCenter.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);

                GameObject mLeft = (GameObject)PrefabUtility.InstantiatePrefab(mountainEdgePrefab, envDecor);
                mLeft.name = "Backdrop_Mountain_Left";
                mLeft.transform.localPosition = new Vector3(-36f, 0f, 18f);
                mLeft.transform.localRotation = Quaternion.Euler(0f, -25f, 0f);

                GameObject mRight = (GameObject)PrefabUtility.InstantiatePrefab(mountainEdgePrefab, envDecor);
                mRight.name = "Backdrop_Mountain_Right";
                mRight.transform.localPosition = new Vector3(36f, 0f, 18f);
                mRight.transform.localRotation = Quaternion.Euler(0f, 25f, 0f);
            }
        }

        if (jackpotSpot == null)
        {
            Transform ex = stageEnvironmentRoot.Find("Spot_JackpotMachine");
            if (ex != null) jackpotSpot = ex;
            else
            {
                GameObject jSpot = new GameObject("Spot_JackpotMachine");
                jSpot.transform.SetParent(stageEnvironmentRoot, false);
                jSpot.transform.localPosition = new Vector3(0f, 0f, 3.8f);
                jSpot.transform.localEulerAngles = new Vector3(0f, 180f, 0f);
                jackpotSpot = jSpot.transform;

                if (jackpotMachinePrefab != null)
                {
                    GameObject jm = (GameObject)PrefabUtility.InstantiatePrefab(jackpotMachinePrefab, jackpotSpot);
                    jm.name = "Menu_JackpotMachine_Prop";
                    jm.transform.localPosition = Vector3.zero;
                    jm.transform.localRotation = Quaternion.identity;
                }
            }
        }

        Vector3[] charPositions = new Vector3[]
        {
            new Vector3(-2.6f, 0f, -1.2f),
            new Vector3(-1.1f, 0f, -0.3f),
            new Vector3( 1.2f, 0f, -0.3f),
            new Vector3( 2.7f, 0f, -1.2f)
        };
        float[] charYaws = new float[] { 155f, 168f, 192f, 205f };

        MainMenuController menuCtrl = FindFirstObjectByType<MainMenuController>();
        CharacterData[] chars = menuCtrl != null ? menuCtrl.availableCharacters : null;

        if (characterSpots == null || characterSpots.Length != 4)
            characterSpots = new Transform[4];

        for (int i = 0; i < 4; i++)
        {
            if (characterSpots[i] == null)
            {
                Transform ex = stageEnvironmentRoot.Find($"Spot_Character_{i + 1}");
                if (ex != null) characterSpots[i] = ex;
                else
                {
                    GameObject cSpot = new GameObject($"Spot_Character_{i + 1}");
                    cSpot.transform.SetParent(stageEnvironmentRoot, false);
                    cSpot.transform.localPosition = charPositions[i];
                    cSpot.transform.localEulerAngles = new Vector3(0f, charYaws[i], 0f);
                    characterSpots[i] = cSpot.transform;
                }
            }

            if (characterSpots[i].childCount == 0 && chars != null && i < chars.Length && chars[i] != null && chars[i].characterPrefab != null)
            {
                GameObject cModel = (GameObject)PrefabUtility.InstantiatePrefab(chars[i].characterPrefab, characterSpots[i]);
                cModel.name = $"MenuProp_{chars[i].characterName}";
                cModel.transform.localPosition = Vector3.zero;
                cModel.transform.localRotation = Quaternion.identity;
            }
        }

        if (FindFirstObjectByType<Light>() == null)
        {
            GameObject lightObj = new GameObject("Diorama_DirectionalLight");
            lightObj.transform.SetParent(stageEnvironmentRoot, false);
            lightObj.transform.localEulerAngles = new Vector3(38f, -35f, 0f);
            Light l = lightObj.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1.25f;
            l.color = new Color(1f, 0.96f, 0.90f, 1f);
            l.shadows = LightShadows.Soft;
        }

        ApplyInGameGroundAndMountainMaterials();
        SanitizeAllStageObjectsForMenu();
        ApplyPanelBackdropAlphas();
        if (styleAllButtonsLikeSettings)
        {
            UpgradeAllMenuButtonsToSettingsStyle();
        }

        EditorUtility.SetDirty(this);
        EditorSceneManager.MarkSceneDirty(gameObject.scene);
        Debug.Log("[Menu3DBackgroundDiorama] Oyun içi zemin materyali ve daðlarýn kaya/kar materyalleri Ana Menü 3D sahnesine baþarýyla uygulandý!");
    }

    private GameObject FindAssetPrefabByName(string keyword)
    {
        string[] guids = AssetDatabase.FindAssets($"{keyword} t:Prefab");
        foreach (string g in guids)
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            GameObject obj = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            if (obj != null) return obj;
        }
        return null;
    }

    private Material FindMaterialByKeyword(params string[] keywords)
    {
        string[] guids = AssetDatabase.FindAssets("t:Material");
        foreach (string kw in keywords)
        {
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                string fileName = System.IO.Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                if (fileName.Contains(kw.ToLowerInvariant()))
                {
                    Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (m != null && m.shader != null && m.shader.isSupported && !m.shader.name.Contains("InternalError"))
                    {
                        return m;
                    }
                }
            }
        }
        return null;
    }
#endif

    private void OnDrawGizmos()
    {
        if (cameraCenterAnchor == null) return;

        Gizmos.color = Color.cyan;
        Vector3 leftPt = cameraCenterAnchor.position - (cameraCenterAnchor.right * horizontalSwayAmount);
        Vector3 rightPt = cameraCenterAnchor.position + (cameraCenterAnchor.right * horizontalSwayAmount);
        Gizmos.DrawLine(leftPt, rightPt);
        Gizmos.DrawWireSphere(leftPt, 0.25f);
        Gizmos.DrawWireSphere(rightPt, 0.25f);
        Gizmos.DrawWireSphere(cameraCenterAnchor.position, 0.35f);

        if (cameraLookAtTarget != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(cameraLookAtTarget.position, 0.4f);
            Gizmos.DrawLine(cameraCenterAnchor.position, cameraLookAtTarget.position);
        }
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(Menu3DBackgroundDiorama))]
public class Menu3DBackgroundDioramaEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        Menu3DBackgroundDiorama script = (Menu3DBackgroundDiorama)target;

        EditorGUILayout.Space(12);
        GUI.backgroundColor = new Color(0.2f, 0.85f, 0.35f);
        if (GUILayout.Button("1. ZEMÝN VE DAÐ MATERYALLERÝNÝ OYUN ÝÇÝYLE EÞÝTLE & GÜNCELLE", GUILayout.Height(38)))
        {
            script.ApplyInGameGroundAndMountainMaterials();
            script.ApplyPanelBackdropAlphas();
            script.SanitizeAllStageObjectsForMenu();
            EditorSceneManager.MarkSceneDirty(script.gameObject.scene);
        }

        GUI.backgroundColor = new Color(0.35f, 0.78f, 1f);
        if (GUILayout.Button("2. YENÝ EKLENEN OBJELERÝN OYUN KODLARINI DONDUR (SADECE IDLE KALSIN)", GUILayout.Height(32)))
        {
            script.SanitizeAllStageObjectsForMenu();
            EditorSceneManager.MarkSceneDirty(script.gameObject.scene);
        }
        GUI.backgroundColor = Color.white;
    }
}
#endif