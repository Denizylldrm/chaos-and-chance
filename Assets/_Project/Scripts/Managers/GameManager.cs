using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Ortak Kasa (Tüm Oyuncular İçin)")]
    public int sharedGold = 0;

    [Header("Oyun Sayacı")]
    public float survivalTime = 0f;
    public bool isTimerRunning = true;

    [Header("Spawn Noktaları (Haritada İstediğin Yere Koy)")]
    [Tooltip("Sahnede karakterlerin doğacağı noktalar. Boş bırakırsan otomatik oluşturulur.")]
    public Transform[] spawnPoints = new Transform[4];
    public float defaultSpawnSpacing = 3.5f;

    [Header("Test / Çoklu Oyuncu Yedek Karakter Listesi")]
    [Tooltip("Lobide diğer oyuncuların karakteri seçilmediyse test için buradan sırayla karakter atanır.")]
    public CharacterData[] fallbackCharacters;

    [Header("Kamera ve Kontrol Testi (Play Modunda Değiştirilebilir)")]
    [Tooltip("0 = Player1, 1 = Player2, 2 = Player3, 3 = Player4 kamerası ve kontrolü")]
    [Range(0, 3)] public int activeLocalPlayerSlot = 0;
    private int lastActiveSlot = -1;
    private PlayerStats achievementPlayer;
    private double achievementRunSeconds;

    private readonly List<PlayerStats> spawnedPlayers = new List<PlayerStats>();
    private readonly List<CameraController> playerCameras = new List<CameraController>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        JackpotEffects.Reset();
        EnsureSpawnPointsExist();
        SpawnSessionPlayers();
    }

    private IEnumerator Start()
    {
        // ArenaGenerator.Start() haritayı oluşturduktan hemen sonra SADECE 1 KEZ
        // oyuncuları doğdukları каronun (Kat 0, 1, 2, 3) zemin yüzeyine oturtur.
        // Oyun başladıktan sonra karakterin hareketine veya fiziğine ASLA müdahale etmez!
        yield return new WaitForFixedUpdate();
        Physics.SyncTransforms();
        PlacePlayersOnInitialGroundOnce();
    }

    private void PlacePlayersOnInitialGroundOnce()
    {
        for (int i = 0; i < spawnedPlayers.Count; i++)
        {
            PlayerStats p = spawnedPlayers[i];
            if (p == null) continue;

            Vector3 pos = p.transform.position;
            if (TryFindInitialFloorPosition(pos, out Vector3 safeFloorPos))
            {
                CharacterController cc = p.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                p.transform.position = safeFloorPos;
                if (cc != null) cc.enabled = true;

                if (spawnPoints != null && i < spawnPoints.Length && spawnPoints[i] != null)
                {
                    spawnPoints[i].position = safeFloorPos;
                }
            }
        }
    }

    private bool TryFindInitialFloorPosition(Vector3 origin, out Vector3 safeFloorPos)
    {
        safeFloorPos = origin;

        for (int attempt = 0; attempt < 16; attempt++)
        {
            float tx = origin.x;
            float tz = origin.z;

            if (attempt > 0)
            {
                float angle = attempt * 45f * Mathf.Deg2Rad;
                float dist = 1.5f + (attempt * 1.2f);
                tx += Mathf.Cos(angle) * dist;
                tz += Mathf.Sin(angle) * dist;
            }

            // En üst kat 12m olduğu için 22m'den aşağıya sadece düz zemin/rampa arıyoruz
            RaycastHit[] hits = Physics.RaycastAll(new Vector3(tx, 22f, tz), Vector3.down, 30f, ~0, QueryTriggerInteraction.Ignore);
            float bestFloorY = -999f;
            Collider floorCol = null;

            for (int h = 0; h < hits.Length; h++)
            {
                Collider c = hits[h].collider;
                if (c == null || c.isTrigger) continue;
                if (c.GetComponentInParent<PlayerStats>() != null) continue;
                if (c.GetComponentInParent<Enemy>() != null) continue;
                if (c.GetComponentInParent<MountainWallGenerator>() != null) continue;

                // Sadece düz yürünebilir zemin ve rampaları kabul et (duvar ve çitleri reddet)
                if (hits[h].normal.y >= 0.78f && hits[h].point.y > bestFloorY && hits[h].point.y <= 13.5f)
                {
                    bestFloorY = hits[h].point.y;
                    floorCol = c;
                }
            }

            if (floorCol == null) continue;

            Vector3 candidatePos = new Vector3(tx, bestFloorY + 0.08f, tz);

            // Doğacağı noktada ağaç, kaya veya duvar var mı kontrol et
            Collider[] overlaps = Physics.OverlapSphere(candidatePos + Vector3.up * 1.0f, 0.55f, ~0, QueryTriggerInteraction.Ignore);
            bool blockedByWallOrProp = false;
            for (int k = 0; k < overlaps.Length; k++)
            {
                Collider c = overlaps[k];
                if (c == null || c == floorCol || c.isTrigger) continue;
                if (c.GetComponentInParent<PlayerStats>() != null) continue;
                if (c.GetComponentInParent<Enemy>() != null) continue;
                blockedByWallOrProp = true;
                break;
            }

            if (!blockedByWallOrProp)
            {
                safeFloorPos = candidatePos;
                return true;
            }
        }

        return false;
    }

    private void Update()
    {
        JackpotEffects.Tick();
        if (isTimerRunning)
        {
            survivalTime += Time.deltaTime;
        }

        if (lastActiveSlot != activeLocalPlayerSlot && spawnedPlayers.Count > 0)
        {
            SetActiveLocalPlayer(Mathf.Clamp(activeLocalPlayerSlot, 0, spawnedPlayers.Count - 1));
        }

        TrackAchievementPlaytime();
    }

    private void TrackAchievementPlaytime()
    {
        if (!isTimerRunning || UIManager.IsGamePausedOrModalOpen || Time.timeScale <= 0f || !Application.isFocused)
            return;

        if (achievementPlayer == null || !achievementPlayer.isLocalPlayer)
        {
            achievementPlayer = PlayerStats.ActivePlayers.Find(player =>
                player != null && player.isLocalPlayer && player.gameObject.scene == gameObject.scene);
            if (achievementPlayer == null) return;
            achievementRunSeconds = 0;

            CharacterData data = achievementPlayer.assignedCharacterData;
            string characterClass = data != null
                ? MetaProgressionManager.GetCharacterStableId(data)
                : MetaProgressionManager.ResolveStableIdFromString(achievementPlayer.gameObject.name);
            AchievementService.RecordRunStarted(characterClass);
        }

        if (achievementPlayer.isDead)
        {
            achievementRunSeconds = 0;
            return;
        }

        if (achievementPlayer.isActiveAndEnabled)
        {
            float seconds = Time.unscaledDeltaTime;
            achievementRunSeconds += seconds;
            AchievementService.RecordPlaytime(seconds, achievementRunSeconds);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) JackpotEffects.Reset();
    }

    private void OnDisable() => AchievementService.FlushPlaytime();

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) AchievementService.FlushPlaytime();
    }

    [ContextMenu("Sahneye 4 Spawn Noktası Oluştur")]
    public void EnsureSpawnPointsExist()
    {
        Transform container = transform.Find("SpawnPoints_Container");
        if (container == null)
        {
            GameObject existingContainer = GameObject.Find("SpawnPoints_Container");
            if (existingContainer != null)
            {
                container = existingContainer.transform;
            }
            else
            {
                GameObject newContainer = new GameObject("SpawnPoints_Container");
                container = newContainer.transform;
            }
        }

        if (spawnPoints == null || spawnPoints.Length != 4)
        {
            spawnPoints = new Transform[4];
        }

        Vector3[] defaultOffsets = new Vector3[]
        {
            new Vector3(-defaultSpawnSpacing, 1f, 0f),
            new Vector3(defaultSpawnSpacing, 1f, 0f),
            new Vector3(0f, 1f, -defaultSpawnSpacing),
            new Vector3(0f, 1f, defaultSpawnSpacing)
        };

        for (int i = 0; i < 4; i++)
        {
            if (spawnPoints[i] == null)
            {
                Transform existingPoint = container.Find($"SpawnPoint_{i + 1}");
                if (existingPoint != null)
                {
                    spawnPoints[i] = existingPoint;
                }
                else
                {
                    GameObject spObj = new GameObject($"SpawnPoint_{i + 1}");
                    spObj.transform.SetParent(container);
                    spObj.transform.position = defaultOffsets[i];
                    spObj.transform.rotation = Quaternion.identity;
                    spawnPoints[i] = spObj.transform;
                }
            }
        }
    }

    private void SpawnSessionPlayers()
    {
        if (GameSessionManager.Instance == null || GameSessionManager.Instance.selectedCharacter == null)
        {
            Debug.LogWarning("[GameManager] Seçili karakter verisi yok! Sahnedeki mevcut karakter kullanılıyor.");
            return;
        }

        int playerCountToSpawn = GameSessionManager.Instance.isMultiplayer
            ? Mathf.Clamp(GameSessionManager.Instance.maxPlayers, 1, 4)
            : 1;

        activeLocalPlayerSlot = Mathf.Clamp(GameSessionManager.Instance.localPlayerSlotIndex, 0, playerCountToSpawn - 1);

        for (int i = 0; i < spawnPoints.Length; i++)
        {
            if (spawnPoints[i] != null)
            {
                spawnPoints[i].gameObject.SetActive(i < playerCountToSpawn);
            }
        }

        CameraController sceneMainCam = FindFirstObjectByType<CameraController>();

        for (int i = 0; i < playerCountToSpawn; i++)
        {
            CharacterData charData = GetCharacterDataForSlot(i);
            if (charData == null || charData.characterPrefab == null) continue;

            Transform sp = (spawnPoints != null && i < spawnPoints.Length && spawnPoints[i] != null)
                ? spawnPoints[i]
                : transform;

            GameObject spawnedPlayerObj = Instantiate(charData.characterPrefab, sp.position, sp.rotation);
            spawnedPlayerObj.name = $"Player_{i + 1}_{charData.characterName}";

            PlayerStats stats = spawnedPlayerObj.GetComponent<PlayerStats>();
            if (stats == null) stats = spawnedPlayerObj.AddComponent<PlayerStats>();

            bool isLocal = (i == activeLocalPlayerSlot);
            stats.InitializeForSlot(charData, i, isLocal);
            spawnedPlayers.Add(stats);

            CameraController playerCam = CreateOrAssignCameraForPlayer(spawnedPlayerObj, i, sceneMainCam);
            playerCameras.Add(playerCam);
        }

        SetActiveLocalPlayer(activeLocalPlayerSlot);
    }

    private CharacterData GetCharacterDataForSlot(int slotIndex)
    {
        if (GameSessionManager.Instance != null)
        {
            CharacterData slotData = GameSessionManager.Instance.lobbyPlayerCharacters != null &&
                                     slotIndex < GameSessionManager.Instance.lobbyPlayerCharacters.Length
                ? GameSessionManager.Instance.lobbyPlayerCharacters[slotIndex]
                : null;

            if (slotData != null) return slotData;

            if (slotIndex == 0 && GameSessionManager.Instance.selectedCharacter != null)
                return GameSessionManager.Instance.selectedCharacter;
        }

        if (fallbackCharacters != null && fallbackCharacters.Length > 0)
        {
            return fallbackCharacters[slotIndex % fallbackCharacters.Length];
        }

        return GameSessionManager.Instance != null ? GameSessionManager.Instance.selectedCharacter : null;
    }

    private CameraController CreateOrAssignCameraForPlayer(GameObject playerObj, int slotIndex, CameraController templateCam)
    {
        Transform camTarget = playerObj.transform.Find("CameraTarget");
        Transform targetToFollow = camTarget != null ? camTarget : playerObj.transform;

        CameraController camCtrl = null;

        if (slotIndex == 0 && templateCam != null)
        {
            camCtrl = templateCam;
            camCtrl.gameObject.name = "Camera_Player_1";
        }
        else if (templateCam != null)
        {
            GameObject newCamObj = Instantiate(templateCam.gameObject);
            newCamObj.name = $"Camera_Player_{slotIndex + 1}";
            camCtrl = newCamObj.GetComponent<CameraController>();
        }
        else
        {
            GameObject newCamObj = new GameObject($"Camera_Player_{slotIndex + 1}");
            Camera cam = newCamObj.AddComponent<Camera>();
            newCamObj.AddComponent<AudioListener>();
            camCtrl = newCamObj.AddComponent<CameraController>();
        }

        camCtrl.target = targetToFollow;

        PlayerMovement movement = playerObj.GetComponent<PlayerMovement>();
        if (movement != null)
        {
            movement.cameraTransform = camCtrl.transform;
        }

        return camCtrl;
    }

    public void SetActiveLocalPlayer(int slotIndex)
    {
        if (spawnedPlayers.Count == 0) return;

        activeLocalPlayerSlot = Mathf.Clamp(slotIndex, 0, spawnedPlayers.Count - 1);
        lastActiveSlot = activeLocalPlayerSlot;

        for (int i = 0; i < spawnedPlayers.Count; i++)
        {
            bool isLocal = (i == activeLocalPlayerSlot);

            if (spawnedPlayers[i] != null)
            {
                spawnedPlayers[i].isLocalPlayer = isLocal;
            }

            if (i < playerCameras.Count && playerCameras[i] != null)
            {
                Camera cam = playerCameras[i].GetComponent<Camera>();
                AudioListener listener = playerCameras[i].GetComponent<AudioListener>();

                if (cam != null) cam.enabled = isLocal;
                if (listener != null) listener.enabled = isLocal;
                playerCameras[i].enabled = isLocal;
                playerCameras[i].gameObject.tag = isLocal ? "MainCamera" : "Untagged";
            }
        }
    }

    public void AddSharedGold(int amount)
    {
        sharedGold += amount;
        if (NetworkManager.Instance != null)
            NetworkManager.Instance.BroadcastSharedGold(sharedGold);
    }

    public bool TrySpendSharedGold(int amount, string reason = "Bilinmeyen İşlem")
    {
        if (sharedGold >= amount)
        {
            sharedGold -= amount;
            if (NetworkManager.Instance != null)
                NetworkManager.Instance.BroadcastSharedGold(sharedGold);
            Debug.Log($"[ORTAK KASA] '{reason}' işlemi için {amount} altın harcandı! Kalan: {sharedGold}");
            return true;
        }
        return false;
    }

    private int currentSpectatedSlot = -1;

    public PlayerStats CycleOrMaintainSpectatorTarget(PlayerStats localDeadPlayer, bool cycleNext)
    {
        if (spawnedPlayers.Count == 0) return null;

        List<PlayerStats> livingTeammates = new List<PlayerStats>();
        for (int i = 0; i < spawnedPlayers.Count; i++)
        {
            PlayerStats p = spawnedPlayers[i];
            if (p != null && !p.isDead && p != localDeadPlayer)
            {
                livingTeammates.Add(p);
            }
        }

        if (livingTeammates.Count == 0) return null;

        if (cycleNext || currentSpectatedSlot < 0)
        {
            int currentIdx = livingTeammates.FindIndex(x => x.playerSlotIndex == currentSpectatedSlot);
            int nextIdx = (currentIdx + 1) % livingTeammates.Count;
            currentSpectatedSlot = livingTeammates[nextIdx].playerSlotIndex;
        }
        else
        {
            bool stillAlive = livingTeammates.Exists(x => x.playerSlotIndex == currentSpectatedSlot);
            if (!stillAlive)
                currentSpectatedSlot = livingTeammates[0].playerSlotIndex;
        }

        for (int i = 0; i < playerCameras.Count; i++)
        {
            if (playerCameras[i] == null) continue;
            bool shouldEnableCam = (i == currentSpectatedSlot);
            Camera cam = playerCameras[i].GetComponent<Camera>();
            AudioListener listener = playerCameras[i].GetComponent<AudioListener>();
            if (cam != null) cam.enabled = shouldEnableCam;
            if (listener != null) listener.enabled = shouldEnableCam;
            playerCameras[i].enabled = shouldEnableCam;
            playerCameras[i].gameObject.tag = shouldEnableCam ? "MainCamera" : "Untagged";
        }

        return spawnedPlayers[currentSpectatedSlot];
    }

    public void RestoreLocalPlayerCamera(int localSlot)
    {
        currentSpectatedSlot = -1;
        SetActiveLocalPlayer(localSlot);
    }

    public static bool AreAllPlayersPermanentlyDead()
    {
        if (PlayerStats.ActivePlayers.Count == 0) return false;
        for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
        {
            PlayerStats p = PlayerStats.ActivePlayers[i];
            if (p != null && !p.isDead)
                return false;
        }
        return true;
    }

    private void OnDrawGizmos()
    {
        if (spawnPoints == null) return;

        Color[] slotColors = { Color.green, Color.cyan, Color.yellow, Color.magenta };

        for (int i = 0; i < spawnPoints.Length; i++)
        {
            if (spawnPoints[i] == null || !spawnPoints[i].gameObject.activeInHierarchy) continue;

            Gizmos.color = slotColors[i % slotColors.Length];
            Gizmos.DrawWireSphere(spawnPoints[i].position, 0.75f);
            Gizmos.DrawLine(spawnPoints[i].position, spawnPoints[i].position + spawnPoints[i].forward * 1.5f);
        }
    }
}