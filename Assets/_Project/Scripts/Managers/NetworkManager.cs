#if UNITY_EDITOR
using UnityEditor;
#endif
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

#if FUSION2_ENABLED
using Fusion;
using Fusion.Sockets;
#endif

public class NetworkManager : MonoBehaviour
#if FUSION2_ENABLED
    , INetworkRunnerCallbacks
#endif
{
    public static NetworkManager Instance;

    [Header("Ba�lant� ve Oda Durumu")]
    public bool isNetworkActive = false;
    public bool isRoomHost = true;
    public string currentRoomCode = "";
    public float syncTickRate = 20f;

    private static int nextEnemyNetId = 1;
    public static readonly Dictionary<int, Enemy> NetworkedEnemies = new Dictionary<int, Enemy>();
    private static readonly Dictionary<Enemy, int> EnemyToNetId = new Dictionary<Enemy, int>();

    private float nextPlayerSyncTime = 0f;
    private float nextEnemySyncTime = 0f;
    private readonly StringBuilder enemySyncBuilder = new StringBuilder(1024);

#if FUSION2_ENABLED
    private NetworkRunner runner;
#endif

    public class RemotePlayerState
    {
        public Vector3 targetPos;
        public Quaternion targetRot;
        public float inputX;
        public float inputY;
        public bool isGrounded = true;
        public bool hasReceivedData = false;
    }

    public static readonly Dictionary<int, RemotePlayerState> RemoteStates = new Dictionary<int, RemotePlayerState>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            for (int i = 0; i < 4; i++)
                RemoteStates[i] = new RemotePlayerState();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public static NetworkManager EnsureExists()
    {
        if (Instance == null)
        {
            GameObject netObj = new GameObject("NetworkManager_Global");
            Instance = netObj.AddComponent<NetworkManager>();
        }
        return Instance;
    }

    public static string GetLocalSteamNickname(int defaultSlot = 0)
    {
        try
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type steamManagerType = asm.GetType("SteamManager");
                Type steamFriendsType = asm.GetType("Steamworks.SteamFriends");
                if (steamFriendsType != null)
                {
                    bool initialized = true;
                    if (steamManagerType != null)
                    {
                        var initProp = steamManagerType.GetProperty("Initialized", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                        if (initProp != null) initialized = (bool)initProp.GetValue(null);
                    }
                    if (initialized)
                    {
                        var getNameMethod = steamFriendsType.GetMethod("GetPersonaName", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                        if (getNameMethod != null)
                        {
                            string steamName = getNameMethod.Invoke(null, null) as string;
                            if (!string.IsNullOrWhiteSpace(steamName))
                                return steamName;
                        }
                    }
                }
            }
        }
        catch { }

        return PlayerPrefs.GetString("CustomPlayerNickname", $"Player {defaultSlot + 1}");
    }

    public void BroadcastJackpotRewardUI(string symbolName, int rarity, bool isGlobal, int spinnerSlot)
    {
        if (!isNetworkActive) return;
        string msg = $"JPOTUI|{symbolName}|{rarity}|{(isGlobal ? 1 : 0)}|{spinnerSlot}";
        SendRawPacket(msg);
    }

    public async void StartHostRoom(string roomCode, int maxPlayers, LobbyPrivacy privacy, Action<bool> onComplete = null)
    {
        currentRoomCode = roomCode;
        isRoomHost = true;

#if FUSION2_ENABLED
        try
        {
            if (runner != null) await runner.Shutdown();

            GameObject runnerObj = new GameObject("Photon_NetworkRunner");
            DontDestroyOnLoad(runnerObj);
            runner = runnerObj.AddComponent<NetworkRunner>();
            runner.ProvideInput = true;
            runner.AddCallbacks(this);

            var sessionProps = new Dictionary<string, SessionProperty>()
            {
                { "RoomCode", roomCode },
                { "Privacy", (int)privacy },
                { "MapSeed", GameSessionManager.Instance != null ? GameSessionManager.Instance.sharedMapSeed : 12345 }
            };

            var sceneRef = SceneRef.FromIndex(SceneManager.GetActiveScene().buildIndex);

            var startArgs = new StartGameArgs()
            {
                GameMode = GameMode.Shared,
                SessionName = roomCode,
                PlayerCount = Mathf.Clamp(maxPlayers, 2, 4),
                IsVisible = (privacy == LobbyPrivacy.Public),
                IsOpen = true,
                SessionProperties = sessionProps,
                Scene = sceneRef,
                SceneManager = runner.gameObject.AddComponent<NetworkSceneManagerDefault>()
            };

            var result = await runner.StartGame(startArgs);
            isNetworkActive = result.Ok;
            onComplete?.Invoke(result.Ok);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Photon Fusion] StartHostRoom Exception: {ex.Message}");
            isNetworkActive = false;
            onComplete?.Invoke(false);
        }
#else
        isNetworkActive = false;
        onComplete?.Invoke(true);
#endif
    }

    public async void JoinRoomByCodeOrRandom(string roomCodeInput, Action<bool> onComplete = null)
    {
        isRoomHost = false;

#if FUSION2_ENABLED
        try
        {
            if (runner != null) await runner.Shutdown();

            GameObject runnerObj = new GameObject("Photon_NetworkRunner");
            DontDestroyOnLoad(runnerObj);
            runner = runnerObj.AddComponent<NetworkRunner>();
            runner.ProvideInput = true;
            runner.AddCallbacks(this);

            var sceneRef = SceneRef.FromIndex(SceneManager.GetActiveScene().buildIndex);

            StartGameArgs startArgs;
            if (!string.IsNullOrWhiteSpace(roomCodeInput))
            {
                currentRoomCode = roomCodeInput.Trim().ToUpperInvariant();
                startArgs = new StartGameArgs()
                {
                    GameMode = GameMode.Shared,
                    SessionName = currentRoomCode,
                    Scene = sceneRef,
                    SceneManager = runner.gameObject.AddComponent<NetworkSceneManagerDefault>()
                };
            }
            else
            {
                startArgs = new StartGameArgs()
                {
                    GameMode = GameMode.Shared,
                    Scene = sceneRef,
                    SceneManager = runner.gameObject.AddComponent<NetworkSceneManagerDefault>()
                };
            }

            var result = await runner.StartGame(startArgs);
            isNetworkActive = result.Ok;
            if (result.Ok && runner.SessionInfo != null)
            {
                currentRoomCode = runner.SessionInfo.Name;
                if (GameSessionManager.Instance != null)
                {
                    GameSessionManager.Instance.roomCode = currentRoomCode;
                    GameSessionManager.Instance.maxPlayers = runner.SessionInfo.MaxPlayers;
                    if (runner.SessionInfo.Properties != null && runner.SessionInfo.Properties.TryGetValue("MapSeed", out var seedProp))
                    {
                        GameSessionManager.Instance.sharedMapSeed = (int)seedProp;
                    }
                }
            }
            onComplete?.Invoke(result.Ok);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Photon Fusion] JoinRoom Exception: {ex.Message}");
            isNetworkActive = false;
            onComplete?.Invoke(false);
        }
#else
        isNetworkActive = false;
        onComplete?.Invoke(true);
#endif
    }

    public void UpdateRoomSettingsInLobby(int newMaxPlayers, LobbyPrivacy newPrivacy)
    {
#if FUSION2_ENABLED
        if (runner != null && runner.IsRunning && runner.SessionInfo != null && isRoomHost)
        {
            runner.SessionInfo.IsVisible = (newPrivacy == LobbyPrivacy.Public);
        }
#endif
        BroadcastLobbyStateToAll();
    }

    public async void LeaveRoomAndShutdown()
    {
        isNetworkActive = false;
        NetworkedEnemies.Clear();
        EnemyToNetId.Clear();
#if FUSION2_ENABLED
        if (runner != null)
        {
            GameObject rObj = runner.gameObject;
            await runner.Shutdown();
            runner = null;
            if (rObj != null) Destroy(rObj);
        }
#endif
    }

    private void Update()
    {
        if (GameSessionManager.Instance == null || !GameSessionManager.Instance.isMultiplayer) return;

        if (Time.unscaledTime >= nextPlayerSyncTime)
        {
            nextPlayerSyncTime = Time.unscaledTime + (1f / Mathf.Max(10f, syncTickRate));
            SendLocalPlayerTransformAndVitalState();
        }

        if (isRoomHost && Time.unscaledTime >= nextEnemySyncTime)
        {
            nextEnemySyncTime = Time.unscaledTime + 0.12f;
            SendHostEnemiesSync();
        }
    }

    public void BroadcastLobbyStateToAll()
    {
        if (GameSessionManager.Instance == null || !GameSessionManager.Instance.isMultiplayer) return;
        int slot = GameSessionManager.Instance.localPlayerSlotIndex;
        string pName = GameSessionManager.Instance.GetPlayerName(slot);
        string charName = GameSessionManager.Instance.selectedCharacter != null ? GameSessionManager.Instance.selectedCharacter.characterName : "";
        bool ready = GameSessionManager.Instance.GetPlayerReady(slot);
        int maxP = GameSessionManager.Instance.maxPlayers;
        int priv = (int)GameSessionManager.Instance.privacy;
        int seed = GameSessionManager.Instance.sharedMapSeed;

        string payload = $"LOBBY|{slot}|{pName}|{charName}|{(ready ? 1 : 0)}|{maxP}|{priv}|{seed}";
        SendRawPacket(payload);
    }

    public void BroadcastStartGameScene(string sceneName)
    {
        if (GameSessionManager.Instance != null)
        {
            SendRawPacket($"START|{sceneName}|{GameSessionManager.Instance.sharedMapSeed}");
        }
    }

    private void SendLocalPlayerTransformAndVitalState()
    {
        PlayerStats local = FindLocalPlayerStats();
        if (local == null) return;

        Animator anim = local.GetComponentInChildren<Animator>();
        float inX = anim != null ? anim.GetFloat("InputX") : 0f;
        float inY = anim != null ? anim.GetFloat("InputY") : 0f;
        bool grounded = anim == null || anim.GetBool("IsGrounded");

        Vector3 p = local.transform.position;
        float yaw = local.transform.eulerAngles.y;

        string msg = string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "PLR|{0}|{1:F2}|{2:F2}|{3:F2}|{4:F1}|{5:F2}|{6:F2}|{7}|{8:F0}|{9:F0}|{10}|{11}|{12}|{13}|{14:F1}",
            local.playerSlotIndex, p.x, p.y, p.z, yaw, inX, inY, grounded ? 1 : 0,
            local.currentHealth, local.maxHealth, local.killCount, local.isDead ? 1 : 0, local.personalGold,
            local.isKnockedDown ? 1 : 0, local.bleedoutTimer);

        SendRawPacket(msg);
    }

    public void BroadcastReviveProgress(int targetSlot, int reviverSlot, bool isReviving, float progress01)
    {
        if (GameSessionManager.Instance == null || !GameSessionManager.Instance.isMultiplayer) return;
        string msg = string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "REVPROG|{0}|{1}|{2}|{3:F2}", targetSlot, reviverSlot, isReviving ? 1 : 0, progress01);
        SendRawPacket(msg);
    }

    public void BroadcastReviveComplete(int targetSlot)
    {
        if (GameSessionManager.Instance == null || !GameSessionManager.Instance.isMultiplayer) return;
        SendRawPacket($"REVDONE|{targetSlot}");
    }

    public void BroadcastWeaponFire(int slotIndex, Vector3 spawnPos, Vector3 dir, float dmg, float spd, float sizeMult, float spdMult, int bounces)
    {
        if (GameSessionManager.Instance == null || !GameSessionManager.Instance.isMultiplayer) return;

        string msg = string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "FIRE|{0}|{1:F2}|{2:F2}|{3:F2}|{4:F3}|{5:F3}|{6:F3}|{7:F1}|{8:F1}|{9:F2}|{10:F2}|{11}",
            slotIndex, spawnPos.x, spawnPos.y, spawnPos.z, dir.x, dir.y, dir.z, dmg, spd, sizeMult, spdMult, bounces);

        SendRawPacket(msg);
    }

    public void BroadcastSharedGold(int newSharedGold)
    {
        if (GameSessionManager.Instance == null || !GameSessionManager.Instance.isMultiplayer) return;
        SendRawPacket($"GOLD|{newSharedGold}");
    }

    internal void RequestJackpot(Vector3 position)
    {
        if (!isNetworkActive || isRoomHost) return;
        SendRawPacket(FormattableString.Invariant($"JPOTREQ|{position.x:F2}|{position.y:F2}|{position.z:F2}"));
    }

    internal void BroadcastJackpot(string command, int index, int slot, int sequence, Vector3 position)
    {
        if (!isNetworkActive || !isRoomHost) return;
        SendRawPacket(FormattableString.Invariant(
            $"{command}|{position.x:F2}|{position.y:F2}|{position.z:F2}|{index}|{slot}|{sequence}|{BossClock:R}"));
    }

    private void ProcessJackpot(string[] parts, int senderSlot)
    {
        var ic = System.Globalization.CultureInfo.InvariantCulture;
        if (parts.Length < 4 || !float.TryParse(parts[1], System.Globalization.NumberStyles.Float, ic, out float x) ||
            !float.TryParse(parts[2], System.Globalization.NumberStyles.Float, ic, out float y) ||
            !float.TryParse(parts[3], System.Globalization.NumberStyles.Float, ic, out float z)) return;
        var position = new Vector3(x, y, z);
        JackpotMachine target = null;
        float nearest = 4f;
        foreach (var machine in FindObjectsByType<JackpotMachine>(FindObjectsSortMode.None))
        {
            float distance = (machine.transform.position - position).sqrMagnitude;
            if (distance < nearest)
            {
                target = machine;
                nearest = distance;
            }
        }
        if (!target) return;
        if (parts[0] == "JPOTREQ")
        {
            if (isRoomHost && senderSlot >= 0) target.TryStartJackpotSpin(FindPlayerBySlot(senderSlot));
            return;
        }
        if (isRoomHost || parts.Length != 8 || !int.TryParse(parts[4], out int index) ||
            !int.TryParse(parts[5], out int slot) || !int.TryParse(parts[6], out int sequence) ||
            !float.TryParse(parts[7], System.Globalization.NumberStyles.Float, ic, out float time)) return;
        target.ReceiveJackpot(parts[0] == "JPOTSTART", index, FindPlayerBySlot(slot), sequence, time);
    }

    public void BroadcastAuraSkillEquipped(int slotIndex)
    {
        if (GameSessionManager.Instance == null || !GameSessionManager.Instance.isMultiplayer) return;
        SendRawPacket($"AURA|{slotIndex}");
    }

    public static int RegisterSpawnedEnemy(Enemy enemy, int forcedId = -1)
    {
        if (enemy == null) return -1;
        int id = forcedId > 0 ? forcedId : nextEnemyNetId++;
        if (id >= nextEnemyNetId) nextEnemyNetId = id + 1;

        NetworkedEnemies[id] = enemy;
        EnemyToNetId[enemy] = id;
        return id;
    }

    public static void UnregisterEnemy(Enemy enemy)
    {
        if (enemy == null) return;
        if (EnemyToNetId.TryGetValue(enemy, out int id))
        {
            NetworkedEnemies.Remove(id);
            EnemyToNetId.Remove(enemy);
        }
    }

    public static int GetEnemyNetId(Enemy enemy)
    {
        return (enemy != null && EnemyToNetId.TryGetValue(enemy, out int id)) ? id : -1;
    }

    public void BroadcastEnemySpawn(int enemyId, int prefabIndex, Vector3 pos, bool isElite, int diffLevel)
    {
        if (!isNetworkActive) return;
        string msg = string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "ESPAWN|{0}|{1}|{2:F2}|{3:F2}|{4:F2}|{5}|{6}",
            enemyId, prefabIndex, pos.x, pos.y, pos.z, isElite ? 1 : 0, diffLevel);
        if (NetworkedEnemies.TryGetValue(enemyId, out var enemy) && enemy && enemy.Flight)
            msg += string.Format(System.Globalization.CultureInfo.InvariantCulture, "|{0:R}|{1:R}|{2:R}|{3:R}",
                enemy.maxHealth, enemy.attackDamage, enemy.armor, enemy.MoveSpeed);
        SendRawPacket(msg);
    }

    public void BroadcastBossSpawn(int enemyId, int bossPrefabIndex, Vector3 pos, int bossWave, int diffLevel, float maxHp, float dmg, float armor, float spd)
    {
        if (!isNetworkActive) return;
        string msg = string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "BSPAWN|{0}|{1}|{2:F2}|{3:F2}|{4:F2}|{5}|{6}|{7:F0}|{8:F1}|{9:F1}|{10:F2}",
            enemyId, bossPrefabIndex, pos.x, pos.y, pos.z, bossWave, diffLevel, maxHp, dmg, armor, spd);
        SendRawPacket(msg);
    }

    public void BroadcastEnemyHitOrDeath(Enemy enemy, float rawDamage, int attackerSlot, bool isCrit = false)
    {
        if (!isNetworkActive || enemy == null) return;
        int id = GetEnemyNetId(enemy);
        if (id <= 0) return;

        string msg = string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "EHIT|{0}|{1:F1}|{2}|{3}", id, rawDamage, attackerSlot, isCrit ? 1 : 0);
        SendRawPacket(msg);
    }

    internal void RequestBossAltar()
    {
        if (isNetworkActive && !isRoomHost) SendRawPacket("BALTARREQUEST");
    }

    internal void BroadcastAltarBoss(int id, Vector3 position, float yaw)
    {
        if (!isNetworkActive || !isRoomHost || id < 1) return;
        SendRawPacket(string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "BALTAR|{0}|{1:R}|{2:R}|{3:R}|{4:R}", id, position.x, position.y, position.z, yaw));
    }

    internal float BossClock
    {
        get
        {
#if FUSION2_ENABLED
            if (runner != null && runner.IsRunning) return runner.SimulationTime;
#endif
            return Time.time;
        }
    }

    internal void BroadcastBossAttack(Enemy boss, int sequence, BossAttack.Event phase, float time, Vector3 point)
    {
        if (!isNetworkActive || !isRoomHost) return;
        int id = GetEnemyNetId(boss);
        if (id < 1) return;
        var ic = System.Globalization.CultureInfo.InvariantCulture;
        string packet = string.Format(ic, "BATTACK|{0}|{1}|{2}|{3:R}|{4:R}|{5:R}|{6:R}",
            id, sequence, (int)phase, time, point.x, point.y, point.z);
        if (phase == BossAttack.Event.Start)
        {
            Vector3 pos = boss.transform.position;
            packet += string.Format(ic, "|{0:R}|{1:R}|{2:R}", pos.x, pos.y, pos.z);
        }
        SendRawPacket(packet);
    }

    private int flightRequestSequence;

    internal void BroadcastFlight(Enemy enemy, int sequence, FlyingEnemy.Signal signal, float time, Vector3 point)
    {
        int id = GetEnemyNetId(enemy);
        if (!isRoomHost || id < 1) return;
        SendRawPacket(string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "FLIGHT|{0}|{1}|{2}|{3:R}|{4:R}|{5:R}|{6:R}", id, sequence, (int)signal, time, point.x, point.y, point.z));
    }

    internal void SendFlyingDamage(Enemy enemy, float damage, int slot, bool crit)
    {
        int id = GetEnemyNetId(enemy);
        if (id < 1 || enemy.IsDead || !float.IsFinite(damage) || damage <= 0f) return;
        var ic = System.Globalization.CultureInfo.InvariantCulture;
        if (!isRoomHost)
        {
            SendRawPacket(string.Format(ic, "FREQ|{0}|{1}|{2:R}|{3}|{4}", id, ++flightRequestSequence, damage, slot, crit ? 1 : 0));
            return;
        }

        int revision = ++enemy.Flight.DamageSequence;
        SendRawPacket(string.Format(ic, "FDAMAGE|{0}|{1}|{2:R}|{3}|{4}", id, revision, damage, slot, crit ? 1 : 0));
        enemy.ApplyNetworkDamage(damage, FindPlayerBySlot(slot), crit);
    }

    private void ProcessFlight(string[] parts, int senderSlot)
    {
        var ic = System.Globalization.CultureInfo.InvariantCulture;
        if (parts.Length < 6 || !int.TryParse(parts[1], out int id) ||
            !NetworkedEnemies.TryGetValue(id, out Enemy enemy) || !enemy || !enemy.Flight || enemy.IsDead ||
            !int.TryParse(parts[2], out int sequence) || sequence <= 0) return;

        if (parts[0] == "FLIGHT")
        {
            if (isRoomHost || parts.Length != 8 || !int.TryParse(parts[3], out int action) ||
                action < 0 || action > (int)FlyingEnemy.Signal.PlayerHit) return;
            if (!float.TryParse(parts[4], System.Globalization.NumberStyles.Float, ic, out float time) ||
                !float.TryParse(parts[5], System.Globalization.NumberStyles.Float, ic, out float x) ||
                !float.TryParse(parts[6], System.Globalization.NumberStyles.Float, ic, out float y) ||
                !float.TryParse(parts[7], System.Globalization.NumberStyles.Float, ic, out float z) ||
                !float.IsFinite(time) || !float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(z)) return;
            enemy.Flight.Receive(sequence, (FlyingEnemy.Signal)action, time, new Vector3(x, y, z));
            return;
        }

        if (parts.Length != 6 || !int.TryParse(parts[4], out int slot) || slot < 0 || slot >= 4 ||
            !float.TryParse(parts[3], System.Globalization.NumberStyles.Float, ic, out float damage) ||
            !float.IsFinite(damage) || damage <= 0f) return;
        bool crit = parts[5] == "1";
        if (parts[0] == "FREQ")
        {
            if (!isRoomHost || senderSlot != slot || sequence <= enemy.Flight.LastRequests[slot]) return;
            var attacker = FindPlayerBySlot(slot);
            if (!attacker || attacker.IsIncapacitated || attacker.isInSafeZone) return;
            enemy.Flight.LastRequests[slot] = sequence;
            SendFlyingDamage(enemy, damage, slot, crit);
        }
        else if (!isRoomHost && sequence > enemy.Flight.DamageSequence)
        {
            enemy.Flight.DamageSequence = sequence;
            enemy.ApplyNetworkDamage(damage, FindPlayerBySlot(slot), crit);
        }
    }

    private void SendHostEnemiesSync()
    {
        if (!isNetworkActive || !isRoomHost || NetworkedEnemies.Count == 0) return;

        var ic = System.Globalization.CultureInfo.InvariantCulture;
        enemySyncBuilder.Clear();
        enemySyncBuilder.Append("ESYNC");

        int count = 0;
        foreach (var kvp in NetworkedEnemies)
        {
            Enemy e = kvp.Value;
            if (e == null) continue;

            if (!e.Flight && count >= 25) continue;
            Vector3 p = e.transform.position;
            if (e.Flight)
            {
                enemySyncBuilder.AppendFormat(ic, "|{0};{1:F2};{2:F2};{3:F2};{4:F1};{5:F1}", kvp.Key,
                    p.x, p.y, p.z, e.currentHealth, e.transform.eulerAngles.y);
                continue;
            }
            enemySyncBuilder.AppendFormat(ic, "|{0};{1:F1};{2:F1};{3:F1};{4:F0}", kvp.Key, p.x, p.y, p.z, e.currentHealth);
            count++;

        }

        if (enemySyncBuilder.Length > 5)
        {
            SendRawPacket(enemySyncBuilder.ToString());
        }
    }

    private PlayerStats FindLocalPlayerStats()
    {
        for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
        {
            PlayerStats p = PlayerStats.ActivePlayers[i];
            if (p != null && p.isLocalPlayer) return p;
        }
        return null;
    }

    private PlayerStats FindPlayerBySlot(int slotIndex)
    {
        for (int i = 0; i < PlayerStats.ActivePlayers.Count; i++)
        {
            PlayerStats p = PlayerStats.ActivePlayers[i];
            if (p != null && p.playerSlotIndex == slotIndex) return p;
        }
        return null;
    }

    private void SendRawPacket(string packet)
    {
#if FUSION2_ENABLED
        if (runner != null && runner.IsRunning)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(packet);
            foreach (var playerRef in runner.ActivePlayers)
            {
                if (playerRef != runner.LocalPlayer)
                {
                    runner.SendReliableDataToPlayer(playerRef, ReliableKey.FromInts(1, 0, 0, 0), bytes);
                }
            }
        }
#endif
    }

    private void ProcessReceivedPacket(string packet)
    {
        if (string.IsNullOrEmpty(packet)) return;
        string[] parts = packet.Split('|');
        if (parts.Length == 0) return;

        var ic = System.Globalization.CultureInfo.InvariantCulture;
        string cmd = parts[0];

        switch (cmd)
        {
            case "LOBBY":
                if (parts.Length >= 8 && GameSessionManager.Instance != null)
                {
                    int slot = int.Parse(parts[1], ic);
                    string pName = parts[2];
                    string charName = parts[3];
                    bool ready = parts[4] == "1";
                    int maxP = int.Parse(parts[5], ic);
                    LobbyPrivacy priv = (LobbyPrivacy)int.Parse(parts[6], ic);
                    int seed = int.Parse(parts[7], ic);

                    GameSessionManager.Instance.SetPlayerName(slot, pName);
                    GameSessionManager.Instance.SetPlayerReady(slot, ready, false);

                    if (!isRoomHost)
                    {
                        GameSessionManager.Instance.maxPlayers = maxP;
                        GameSessionManager.Instance.privacy = priv;
                        GameSessionManager.Instance.sharedMapSeed = seed;
                    }

                    MainMenuController menu = FindFirstObjectByType<MainMenuController>();
                    if (menu != null)
                    {
                        menu.ApplyRemoteLobbyCharacterAndRefresh(slot, charName);
                    }
                }
                break;

            case "START":
                if (parts.Length >= 3)
                {
                    string sceneToLoad = parts[1];
                    int seed = int.Parse(parts[2], ic);
                    if (GameSessionManager.Instance != null)
                        GameSessionManager.Instance.sharedMapSeed = seed;

                    SceneManager.LoadScene(sceneToLoad);
                }
                break;

            case "PLR":
                if (parts.Length >= 11)
                {
                    int slot = int.Parse(parts[1], ic);
                    PlayerStats p = FindPlayerBySlot(slot);
                    if (p != null && !p.isLocalPlayer)
                    {
                        float x = float.Parse(parts[2], ic);
                        float y = float.Parse(parts[3], ic);
                        float z = float.Parse(parts[4], ic);
                        float yaw = float.Parse(parts[5], ic);
                        float inX = float.Parse(parts[6], ic);
                        float inY = float.Parse(parts[7], ic);
                        bool grounded = parts[8] == "1";
                        float curHp = float.Parse(parts[9], ic);
                        float maxHp = float.Parse(parts[10], ic);
                        int kills = int.Parse(parts[11], ic);
                        bool dead = parts.Length >= 13 && parts[12] == "1";
                        int pGold = parts.Length >= 14 ? int.Parse(parts[13], ic) : p.personalGold;

                        if (RemoteStates.TryGetValue(slot, out RemotePlayerState st))
                        {
                            st.targetPos = new Vector3(x, y, z);
                            st.targetRot = Quaternion.Euler(0f, yaw, 0f);
                            st.inputX = inX;
                            st.inputY = inY;
                            st.isGrounded = grounded;
                            st.hasReceivedData = true;
                        }

                        p.currentHealth = curHp;
                        p.maxHealth = maxHp;
                        p.killCount = kills;
                        p.isDead = dead;
                        p.personalGold = pGold;

                         bool knocked = parts.Length >= 15 && parts[13] == "1";
                        float bleedTimer = parts.Length >= 16 ? float.Parse(parts[14], ic) : p.bleedoutTimer;
                        if (knocked && !p.isKnockedDown)
                        {
                            p.isKnockedDown = true;
                            PlayerMovement pm = p.GetComponent<PlayerMovement>();
                            if (pm != null) pm.PlayKnockdownAnimation();
                        }
                        p.isKnockedDown = knocked;
                        p.bleedoutTimer = bleedTimer;
                    }
                }
                break;

            case "REVPROG":
                if (parts.Length >= 5)
                {
                    int targetSlot = int.Parse(parts[1], ic);
                    int reviverSlot = int.Parse(parts[2], ic);
                    bool reviving = parts[3] == "1";
                    float prog = float.Parse(parts[4], ic);

                    PlayerStats targetP = FindPlayerBySlot(targetSlot);
                    if (targetP != null)
                    {
                        targetP.isBeingRevived = reviving;
                        targetP.reviverSlotIndex = reviving ? reviverSlot : -1;
                        targetP.currentReviveProgress = prog * targetP.reviveDuration;
                    }
                }
                break;

            case "REVDONE":
                if (parts.Length >= 2)
                {
                    int targetSlot = int.Parse(parts[1], ic);
                    PlayerStats targetP = FindPlayerBySlot(targetSlot);
                    if (targetP != null)
                    {
                        targetP.RevivePlayer(0.50f);
                        if (targetP.isLocalPlayer && GameManager.Instance != null)
                        {
                            GameManager.Instance.RestoreLocalPlayerCamera(targetP.playerSlotIndex);
                        }
                    }
                }
                break;

            case "FIRE":
                if (parts.Length >= 12)
                {
                    int slot = int.Parse(parts[1], ic);
                    PlayerStats shooter = FindPlayerBySlot(slot);
                    if (shooter != null && !shooter.isLocalPlayer)
                    {
                        Weapon w = shooter.GetComponentInChildren<Weapon>(true);
                        if (w != null)
                        {
                            Vector3 pos = new Vector3(float.Parse(parts[2], ic), float.Parse(parts[3], ic), float.Parse(parts[4], ic));
                            Vector3 dir = new Vector3(float.Parse(parts[5], ic), float.Parse(parts[6], ic), float.Parse(parts[7], ic));
                            float dmg = float.Parse(parts[8], ic);
                            float spd = float.Parse(parts[9], ic);
                            float sz = float.Parse(parts[10], ic);
                            float sm = float.Parse(parts[11], ic);
                            int bnc = int.Parse(parts[12], ic);
                            w.SpawnNetworkProjectileVisual(pos, dir, dmg, spd, sz, sm, bnc);
                        }
                    }
                }
                break;

            case "AURA":
                if (parts.Length >= 2)
                {
                    int slot = int.Parse(parts[1], ic);
                    PlayerStats targetPlayer = FindPlayerBySlot(slot);
                    if (targetPlayer != null && !targetPlayer.isLocalPlayer)
                    {
                        InGameStore[] stores = FindObjectsByType<InGameStore>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                        foreach (var st in stores)
                        {
                            if (st != null && st.upgradeType == StoreUpgradeType.ExtraSkillPrefab && st.skillPrefabToGive != null)
                            {
                                OrbitSkill existing = targetPlayer.GetComponentInChildren<OrbitSkill>();
                                if (existing != null)
                                {
                                    existing.damage += 12f;
                                    existing.rotationSpeed += 25f;
                                }
                                else
                                {
                                    Instantiate(st.skillPrefabToGive, targetPlayer.transform.position, Quaternion.identity, targetPlayer.transform);
                                }
                                break;
                            }
                        }
                    }
                }
                break;

            case "GOLD":
                if (parts.Length >= 2 && GameManager.Instance != null)
                {
                    GameManager.Instance.sharedGold = int.Parse(parts[1], ic);
                }
                break;

            case "ESPAWN":
                if (parts.Length >= 8 && !isRoomHost)
                {
                    int eId = int.Parse(parts[1], ic);
                    int prefabIdx = int.Parse(parts[2], ic);
                    Vector3 pos = new Vector3(float.Parse(parts[3], ic), float.Parse(parts[4], ic), float.Parse(parts[5], ic));
                    bool elite = parts[6] == "1";
                    int diff = int.Parse(parts[7], ic);

                    EnemySpawner spawner = FindFirstObjectByType<EnemySpawner>();
                    if (spawner != null)
                    {
                        if (NetworkedEnemies.ContainsKey(eId)) break;
                        spawner.SpawnNetworkEnemyFromHost(eId, prefabIdx, pos, elite, diff);
                        if (parts.Length == 12 && NetworkedEnemies.TryGetValue(eId, out var flying) && flying.Flight)
                        {
                            flying.maxHealth = flying.currentHealth = float.Parse(parts[8], ic);
                            flying.attackDamage = float.Parse(parts[9], ic);
                            flying.armor = float.Parse(parts[10], ic);
                            flying.MoveSpeed = float.Parse(parts[11], ic);
                            flying.transform.position = pos;
                        }
                    }
                }
                break;

            case "BALTAR":
                if (!isRoomHost && BossAltar.ActiveInstance != null && parts.Length == 6 &&
                    int.TryParse(parts[1], out int altarId) && altarId > 0)
                {
                    var pos = new Vector3(float.Parse(parts[2], ic), float.Parse(parts[3], ic), float.Parse(parts[4], ic));
                    BossAltar.ActiveInstance.SpawnNetworkBoss(altarId, pos, float.Parse(parts[5], ic));
                }
                break;

            case "BATTACK":
            {
                if (!isRoomHost && parts.Length >= 8 &&
                    int.TryParse(parts[1], out int bossId) && NetworkedEnemies.TryGetValue(bossId, out Enemy boss) &&
                    boss != null && boss.SpecialAttack != null &&
                    int.TryParse(parts[2], out int sequence) && sequence > 0 &&
                    int.TryParse(parts[3], out int phase) && phase >= 0 && phase <= (int)BossAttack.Event.Melee &&
                    float.TryParse(parts[4], System.Globalization.NumberStyles.Float, ic, out float time) &&
                    float.TryParse(parts[5], System.Globalization.NumberStyles.Float, ic, out float x) &&
                    float.TryParse(parts[6], System.Globalization.NumberStyles.Float, ic, out float y) &&
                    float.TryParse(parts[7], System.Globalization.NumberStyles.Float, ic, out float z) &&
                    float.IsFinite(time) && float.IsFinite(x) && float.IsFinite(y) && float.IsFinite(z))
                {
                    Vector3 position = default;
                    if (phase == (int)BossAttack.Event.Start)
                    {
                        if (parts.Length != 11 ||
                            !float.TryParse(parts[8], System.Globalization.NumberStyles.Float, ic, out float px) ||
                            !float.TryParse(parts[9], System.Globalization.NumberStyles.Float, ic, out float py) ||
                            !float.TryParse(parts[10], System.Globalization.NumberStyles.Float, ic, out float pz) ||
                            !float.IsFinite(px) || !float.IsFinite(py) || !float.IsFinite(pz)) break;
                        position = new Vector3(px, py, pz);
                    }
                    boss.SpecialAttack.Receive(sequence, (BossAttack.Event)phase, time, new Vector3(x, y, z), position);
                }
                break;
            }

            case "BSPAWN":
                if (parts.Length >= 12 && !isRoomHost)
                {
                    int eId = int.Parse(parts[1], ic);
                    int bossIdx = int.Parse(parts[2], ic);
                    Vector3 pos = new Vector3(float.Parse(parts[3], ic), float.Parse(parts[4], ic), float.Parse(parts[5], ic));
                    int bossWave = int.Parse(parts[6], ic);
                    int diff = int.Parse(parts[7], ic);
                    float maxHp = float.Parse(parts[8], ic);
                    float dmg = float.Parse(parts[9], ic);
                    float armor = float.Parse(parts[10], ic);
                    float spd = float.Parse(parts[11], ic);

                    EnemySpawner spawner = FindFirstObjectByType<EnemySpawner>();
                    if (spawner != null)
                    {
                        spawner.SpawnNetworkBossFromHost(eId, bossIdx, pos, bossWave, diff, maxHp, dmg, armor, spd);
                    }
                }
                break;

            case "EHIT":
                if (parts.Length >= 4)
                {
                    int eId = int.Parse(parts[1], ic);
                    float rawDmg = float.Parse(parts[2], ic);
                    int attackerSlot = int.Parse(parts[3], ic);
                    bool isCrit = parts.Length >= 5 && parts[4] == "1";

                    if (NetworkedEnemies.TryGetValue(eId, out Enemy targetEnemy) && targetEnemy != null)
                    {
                        PlayerStats attacker = FindPlayerBySlot(attackerSlot);
                        if (!targetEnemy.Flight) targetEnemy.ApplyNetworkDamage(rawDmg, attacker, isCrit);
                    }
                }
                break;

            case "ESYNC":
                if (!isRoomHost && parts.Length > 1)
                {
                    for (int i = 1; i < parts.Length; i++)
                    {
                        string[] sub = parts[i].Split(';');
                        if (sub.Length >= 5)
                        {
                            int eId = int.Parse(sub[0], ic);
                            if (NetworkedEnemies.TryGetValue(eId, out Enemy enemy) && enemy != null)
                            {
                                Vector3 syncPos = new Vector3(float.Parse(sub[1], ic), float.Parse(sub[2], ic), float.Parse(sub[3], ic));
                                float syncHp = float.Parse(sub[4], ic);
                                if (enemy.Flight)
                                {
                                    if (sub.Length == 6) enemy.Flight.Sync(syncPos, float.Parse(sub[5], ic));
                                }
                                else enemy.ApplyNetworkSync(syncPos, syncHp);
                            }
                        }
                    }
                }
                break;

            case "JPOTUI":
                if (parts.Length >= 5)
                {
                    string symName = parts[1];
                    JackpotRarity r = (JackpotRarity)int.Parse(parts[2], ic);
                    bool isGlob = parts[3] == "1";
                    int spSlot = int.Parse(parts[4], ic);

                    // E�er �zellik tak�ma verildiyse VEYA �zelli�i �eken ki�i yerel oyuncuysa (sadece ona verildiyse) ekranda g�ster!
                    if (isGlob || (GameSessionManager.Instance != null && GameSessionManager.Instance.localPlayerSlotIndex == spSlot))
                    {
                        UIManager.ShowJackpotRewardUI(symName, r);
                    }
                }
                break;

            case "EMOTE":
                if (parts.Length >= 3)
                {
                    int slot = int.Parse(parts[1], ic);
                    int emoteIdx = int.Parse(parts[2], ic);
                    if (EmoteWheelManager.Instance != null)
                    {
                        EmoteWheelManager.Instance.PlayRemotePlayerDance(slot, emoteIdx);
                    }
                }
                break;
        }
    }

#if FUSION2_ENABLED
    private void RecalculateDeterministicSlots(NetworkRunner runner)
    {
        if (GameSessionManager.Instance == null || runner == null) return;

        List<PlayerRef> sortedPlayers = new List<PlayerRef>(runner.ActivePlayers);
        sortedPlayers.Sort((a, b) => a.RawEncoded.CompareTo(b.RawEncoded));

        int activeCount = sortedPlayers.Count;
        isRoomHost = runner.IsSharedModeMasterClient;

        for (int i = 0; i < 4; i++)
        {
            GameSessionManager.Instance.lobbySlotConnected[i] = (i < activeCount);
        }

        int mySlot = sortedPlayers.IndexOf(runner.LocalPlayer);
        if (mySlot >= 0 && mySlot < 4)
        {
            GameSessionManager.Instance.localPlayerSlotIndex = mySlot;
            string mySteamName = GetLocalSteamNickname(mySlot);
            GameSessionManager.Instance.SetPlayerName(mySlot, mySteamName);
        }

        MainMenuController menu = FindFirstObjectByType<MainMenuController>();
        if (menu != null)
        {
            menu.SyncConnectedPlayerCountFromNetwork(activeCount);
        }

        BroadcastLobbyStateToAll();
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player) => RecalculateDeterministicSlots(runner);
    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player) => RecalculateDeterministicSlots(runner);

    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data)
    {
        string packet = Encoding.UTF8.GetString(data);
        if (packet.StartsWith("JPOTREQ|", StringComparison.Ordinal))
        {
            if (!isRoomHost) return;
            int slot = 0;
            foreach (var peer in runner.ActivePlayers)
                if (peer.RawEncoded < player.RawEncoded) slot++;
            ProcessJackpot(packet.Split('|'), slot);
            return;
        }
        if (packet.StartsWith("JPOT|", StringComparison.Ordinal) || packet.StartsWith("JPOTSTART|", StringComparison.Ordinal))
        {
            if (player == runner.GetMasterClient()) ProcessJackpot(packet.Split('|'), -1);
            return;
        }
        if (packet.StartsWith("FREQ|", StringComparison.Ordinal))
        {
            if (!isRoomHost) return;
            int slot = 0;
            foreach (var peer in runner.ActivePlayers)
                if (peer.RawEncoded < player.RawEncoded) slot++;
            ProcessFlight(packet.Split('|'), slot);
            return;
        }
        if (packet.StartsWith("FLIGHT|", StringComparison.Ordinal) || packet.StartsWith("FDAMAGE|", StringComparison.Ordinal))
        {
            if (player == runner.GetMasterClient()) ProcessFlight(packet.Split('|'), -1);
            return;
        }
        if (packet == "BALTARREQUEST")
        {
            if (isRoomHost && BossAltar.ActiveInstance != null)
            {
                var players = new List<PlayerRef>(runner.ActivePlayers);
                players.Sort((a, b) => a.RawEncoded.CompareTo(b.RawEncoded));
                int slot = players.IndexOf(player);
                if (slot >= 0 && slot < 4) BossAltar.ActiveInstance.TryUseAltar(FindPlayerBySlot(slot));
            }
            return;
        }

        if ((packet.StartsWith("BATTACK|", StringComparison.Ordinal) ||
             packet.StartsWith("BALTAR|", StringComparison.Ordinal) ||
             packet.StartsWith("BSPAWN|", StringComparison.Ordinal) ||
             packet.StartsWith("ESPAWN|", StringComparison.Ordinal) ||
             packet.StartsWith("ESYNC|", StringComparison.Ordinal)) && player != runner.GetMasterClient())
            return;
        ProcessReceivedPacket(packet);
    }

    public void BroadcastEmotePlayed(int slotIndex, int emoteIndex)
    {
        if (GameSessionManager.Instance == null || !GameSessionManager.Instance.isMultiplayer) return;
        SendRawPacket($"EMOTE|{slotIndex}|{emoteIndex}");
    }

    public void OnInput(NetworkRunner runner, NetworkInput input) { }
    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) { isNetworkActive = false; }
    public void OnConnectedToServer(NetworkRunner runner) { }
    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnSceneLoadDone(NetworkRunner runner) { }
    public void OnSceneLoadStart(NetworkRunner runner) { }
#endif
}

#if UNITY_EDITOR
[CustomEditor(typeof(NetworkManager))]
public class NetworkManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space(12);
#if !FUSION2_ENABLED
        EditorGUILayout.HelpBox("Photon Fusion 2 paketi Unity'ye import edildikten sonra a�a��daki ye�il butona t�klayarak Online Altyap�y� aktif edebilirsin.", MessageType.Info);
        GUI.backgroundColor = new Color(0.2f, 0.85f, 0.35f);
        if (GUILayout.Button("PHOTON FUSION 2 ONLINE ALTYAPISINI AKT�F ET", GUILayout.Height(38)))
        {
            var targetGroup = EditorUserBuildSettings.selectedBuildTargetGroup;
            var namedTarget = UnityEditor.Build.NamedBuildTarget.FromBuildTargetGroup(targetGroup);
            string defines = PlayerSettings.GetScriptingDefineSymbols(namedTarget);
            if (!defines.Contains("FUSION2_ENABLED"))
            {
                defines = string.IsNullOrEmpty(defines) ? "FUSION2_ENABLED" : defines + ";FUSION2_ENABLED";
                PlayerSettings.SetScriptingDefineSymbols(namedTarget, defines);
                Debug.Log("[NetworkManager] FUSION2_ENABLED sembol� eklendi! Photon Fusion 2 Online Altyap�s� aktif edildi.");
            }
        }
        GUI.backgroundColor = Color.white;
#else
        EditorGUILayout.HelpBox("PHOTON FUSION 2 ONLINE ALTYAPISI AKT�F!", MessageType.None);
#endif
    }
}
#endif