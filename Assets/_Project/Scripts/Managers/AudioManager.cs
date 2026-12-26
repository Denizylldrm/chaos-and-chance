#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("1. Arayüz & Maðaza Sesleri (5 Adet)")]
    public AudioClip uiHoverTickClip;       // 1. UI button hover tick
    public AudioClip uiButtonClickClip;     // 2. UI button click
    public AudioClip storePurchaseClip;     // 3. store purchase sound
    public AudioClip personalGoldClip;      // 4. collect Gold_Personal
    public AudioClip sharedGoldClip;        // 5. ortak kasa altýný Gold_Shared

    [Header("2. Karakterlere Özel Silah Sesleri (7 Adet)")]
    public AudioClip archaeologistBoneClip; // 6. Kemik atma
    public AudioClip archerArrowClip;       // 7. Ok atma
    public AudioClip chimpanzeeBananaClip;  // 8. Muz atma
    public AudioClip diverClamClip;         // 9. Midye atma
    public AudioClip knightSwordClip;       // 10. Kýlýç savurma
    public AudioClip magicianCardClip;      // 11. Ýskambil kartý atma
    public AudioClip soldierBulletClip;     // 12. Mermi gitmesi
    public AudioClip alienStaffShootClip;       // Alien asa ateþ sesi
    public AudioClip alienPlasmaExplosionClip;  // Alien plazma alan patlama sesi
    public AudioClip magmaStaffShootClip;       // Magma asa ateþ sesi
    public AudioClip magmaFireExplosionClip;
    private float lastAreaExplosionSoundTime = 0f;

    [Header("3. Vuruþ, Hasar ve Ölüm Sesleri (5 Adet)")]
    public AudioClip enemyHitNormalClip;    // 13. Normal vuruþ
    public AudioClip enemyHitCritClip;      // 14. Kritik vuruþ
    public AudioClip enemyHitArmorClip;     // 15. Armor hit (Zýrhlý/Elit vuruþ)
    public AudioClip enemyDeathPuffClip;    // 16. Düþman ölüm puff sesi
    public AudioClip playerHurtClip;        // 17. Oyuncunun hasar almasý

    [Header("4. Karakter Hareket Sesleri (3 Adet)")]
    public AudioClip footstepClip;          // 18. Koþma ve adým sesi (Sað/Sol ayak animasyon senkronlu)
    public AudioClip jumpClip;              // 19. Zýplama sesi
    public AudioClip landClip;              // 20. Yere düþme / iniþ sesi

    [Header("5. Ekosuz Oyun Müzikleri (Ana Menü & Oyun Ýçi)")]
    public AudioClip mainMenuMusicClip;     // Ana menüde çalacak tek müzik
    [Tooltip("Oyun içinde rastgele çalmasýný istediðin tüm müzikleri bu listeye ekle")]
    public AudioClip[] inGameMusicClips;    // Oyun içinde rastgele çalacak müzik listesi

    [Header("6. Yüksek Kayýt Dengeleyici (0 dB Tavan Korumasý)")]
    [Tooltip("Yapay zekadan gelen çok yüksek sesli müzikleri kulak yormayacak seviyeye (0.25) çeker")]
    [Range(0.05f, 1f)] public float musicMasterDampener = 0.25f;
    [Tooltip("Yapay zekadan gelen çok yüksek sesli efektleri ideal oyun seviyesine (0.45) çeker")]
    [Range(0.05f, 1f)] public float sfxMasterDampener = 0.45f;

    [Header("7. Ses Dalgalanmasý (Pitch) & Pavlov Altýn Ayarlarý")]
    [Range(0.02f, 0.20f)] public float weaponPitchRandomness = 0.08f;
    public float goldComboPitchStep = 0.055f;
    public float goldComboResetWindow = 1.35f;
    public int maxGoldComboSteps = 10;

    private AudioSource musicSource;
    private AudioSource bossMusicSource;
    private const float BossFadeSeconds = 1.5f;
    private float bossMix;
    private bool bossActive;
    private bool normalMusicPaused;
    private bool inMenu;
    private readonly List<AudioSource> sfxPool = new List<AudioSource>();
    private const int SFX_POOL_SIZE = 20;
    private int poolIndex = 0;

    private int lastPlayedInGameMusicIndex = -1;
    private float lastGoldCollectTime = -10f;
    private int currentGoldCombo = 0;

    private float lastWeaponSoundTime = 0f;
    private float lastEnemyHitSoundTime = 0f;
    private float lastEnemyDeathSoundTime = 0f;
    private float lastHoverSoundTime = 0f;

    public static AudioManager EnsureExists()
    {
        if (Instance != null) return Instance;

        AudioManager existing = FindFirstObjectByType<AudioManager>();
        if (existing != null)
        {
            Instance = existing;
            return Instance;
        }

        GameObject go = new GameObject("AudioManager");
        Instance = go.AddComponent<AudioManager>();
        return Instance;
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeAudioSources();
        }
        else if (Instance != this)
        {
            CopyAssignedClipsTo(Instance);
            Instance.UpdateMusicForCurrentScene();
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        UpdateMusicForCurrentScene();
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }

    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        if (mode == UnityEngine.SceneManagement.LoadSceneMode.Single)
        {
            bossMusicSource.Stop();
            bossMix = 0f;
            bossActive = false;
            normalMusicPaused = false;
            if (!inMenu) musicSource.Stop();
        }
        UpdateMusicForCurrentScene();
    }

    private void Update()
    {
        if (inMenu || musicSource == null) return;

        UpdateBossMusic(HasActiveBoss(), Time.unscaledDeltaTime);
        if (!bossActive && !AudioListener.pause && !musicSource.loop && !musicSource.isPlaying && musicSource.clip != null)
            PlayRandomInGameMusic();
    }

    private bool HasActiveBoss()
    {
        if (bossMusicSource.clip == null || GameManager.AreAllPlayersPermanentlyDead()) return false;
        foreach (Enemy boss in Enemy.ActiveBosses)
        {
            if (boss != null && boss.gameObject.activeInHierarchy && boss.currentHealth > 0f)
                return true;
        }
        return false;
    }

    private void UpdateBossMusic(bool hasBoss, float deltaTime)
    {
        if (bossActive != hasBoss)
        {
            bossActive = hasBoss;
            if (bossActive && bossMix == 0f)
                bossMusicSource.Play();
            else if (!bossActive && normalMusicPaused)
            {
                musicSource.UnPause();
                normalMusicPaused = false;
            }
        }

        float target = bossActive ? 1f : 0f;
        if (bossMix == target) return;

        bossMix = Mathf.MoveTowards(bossMix, target, deltaTime / BossFadeSeconds);
        RefreshVolumes();
        if (bossMix == 0f)
            bossMusicSource.Stop();
        else if (bossMix == 1f && musicSource.isPlaying)
        {
            musicSource.Pause();
            normalMusicPaused = true;
        }
    }

    private void CopyAssignedClipsTo(AudioManager target)
    {
        if (target == null) return;
        if (uiHoverTickClip != null) target.uiHoverTickClip = uiHoverTickClip;
        if (uiButtonClickClip != null) target.uiButtonClickClip = uiButtonClickClip;
        if (storePurchaseClip != null) target.storePurchaseClip = storePurchaseClip;
        if (personalGoldClip != null) target.personalGoldClip = personalGoldClip;
        if (sharedGoldClip != null) target.sharedGoldClip = sharedGoldClip;

        if (archaeologistBoneClip != null) target.archaeologistBoneClip = archaeologistBoneClip;
        if (archerArrowClip != null) target.archerArrowClip = archerArrowClip;
        if (chimpanzeeBananaClip != null) target.chimpanzeeBananaClip = chimpanzeeBananaClip;
        if (diverClamClip != null) target.diverClamClip = diverClamClip;
        if (knightSwordClip != null) target.knightSwordClip = knightSwordClip;
        if (magicianCardClip != null) target.magicianCardClip = magicianCardClip;
        if (soldierBulletClip != null) target.soldierBulletClip = soldierBulletClip;

        if (alienStaffShootClip != null) target.alienStaffShootClip = alienStaffShootClip;
        if (alienPlasmaExplosionClip != null) target.alienPlasmaExplosionClip = alienPlasmaExplosionClip;
        if (magmaStaffShootClip != null) target.magmaStaffShootClip = magmaStaffShootClip;
        if (magmaFireExplosionClip != null) target.magmaFireExplosionClip = magmaFireExplosionClip;

        if (enemyHitNormalClip != null) target.enemyHitNormalClip = enemyHitNormalClip;
        if (enemyHitCritClip != null) target.enemyHitCritClip = enemyHitCritClip;
        if (enemyHitArmorClip != null) target.enemyHitArmorClip = enemyHitArmorClip;
        if (enemyDeathPuffClip != null) target.enemyDeathPuffClip = enemyDeathPuffClip;
        if (playerHurtClip != null) target.playerHurtClip = playerHurtClip;

        if (footstepClip != null) target.footstepClip = footstepClip;
        if (jumpClip != null) target.jumpClip = jumpClip;
        if (landClip != null) target.landClip = landClip;

        if (mainMenuMusicClip != null) target.mainMenuMusicClip = mainMenuMusicClip;
        if (inGameMusicClips != null && inGameMusicClips.Length > 0) target.inGameMusicClips = inGameMusicClips;
    }

    private void InitializeAudioSources()
    {
        if (musicSource == null)
        {
            GameObject mObj = new GameObject("Music_Source");
            mObj.transform.SetParent(transform, false);
            musicSource = mObj.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.spatialBlend = 0f;

            GameObject bossObj = new GameObject("Boss_Music_Source");
            bossObj.transform.SetParent(transform, false);
            bossMusicSource = bossObj.AddComponent<AudioSource>();
            bossMusicSource.playOnAwake = false;
            bossMusicSource.spatialBlend = 0f;
            bossMusicSource.loop = true;
            bossMusicSource.clip = Resources.Load<AudioClip>("Boss_Battle_01");
        }

        if (sfxPool.Count == 0)
        {
            for (int i = 0; i < SFX_POOL_SIZE; i++)
            {
                GameObject sObj = new GameObject($"SFX_Pool_{i + 1}");
                sObj.transform.SetParent(transform, false);
                AudioSource src = sObj.AddComponent<AudioSource>();
                src.loop = false;
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                sfxPool.Add(src);
            }
        }

        RefreshVolumes();
    }

    public void RefreshVolumes()
    {
        float volume = GameSettingsManager.MasterVolume * GameSettingsManager.MusicVolume * musicMasterDampener;
        if (musicSource != null) musicSource.volume = volume * (1f - bossMix);
        if (bossMusicSource != null) bossMusicSource.volume = volume * bossMix;
    }

    public void UpdateMusicForCurrentScene()
    {
        if (musicSource == null) InitializeAudioSources();

        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.ToLowerInvariant();
        RefreshVolumes();
        inMenu = sceneName.Contains("menu");
        if (inMenu)
        {
            if (mainMenuMusicClip == null)
            {
                musicSource.Stop();
                musicSource.clip = null;
                return;
            }

            if (musicSource.clip != mainMenuMusicClip || !musicSource.isPlaying)
            {
                musicSource.clip = mainMenuMusicClip;
                musicSource.loop = true;
                musicSource.Play();
            }
        }
        else if (!bossActive && (musicSource.clip == null || musicSource.clip == mainMenuMusicClip || !musicSource.isPlaying))
        {
            PlayRandomInGameMusic();
        }
    }

    public void PlayRandomInGameMusic()
    {
        if (musicSource == null) InitializeAudioSources();
        if (bossActive) return;

        if (inGameMusicClips == null || inGameMusicClips.Length == 0)
        {
            musicSource.Stop();
            musicSource.clip = null;
            return;
        }

        List<int> validIndices = new List<int>();
        for (int i = 0; i < inGameMusicClips.Length; i++)
        {
            if (inGameMusicClips[i] != null)
                validIndices.Add(i);
        }

        if (validIndices.Count == 0)
        {
            musicSource.Stop();
            musicSource.clip = null;
            return;
        }

        int chosenIndex = validIndices[0];
        if (validIndices.Count > 1)
        {
            validIndices.Remove(lastPlayedInGameMusicIndex);
            chosenIndex = validIndices[Random.Range(0, validIndices.Count)];
        }

        lastPlayedInGameMusicIndex = chosenIndex;
        AudioClip selectedTrack = inGameMusicClips[chosenIndex];

        musicSource.clip = selectedTrack;
        musicSource.loop = (validIndices.Count == 1);
        RefreshVolumes();
        musicSource.Play();
    }

    private AudioSource GetNextSfxSource()
    {
        if (sfxPool.Count == 0) InitializeAudioSources();
        AudioSource src = sfxPool[poolIndex];
        poolIndex = (poolIndex + 1) % sfxPool.Count;
        return src;
    }

    private void PlaySfxInternal(AudioClip clip, float baseVolume, float minPitch, float maxPitch)
    {
        if (clip == null) return;

        float finalVol = baseVolume * GameSettingsManager.MasterVolume * GameSettingsManager.SfxVolume * sfxMasterDampener;
        if (finalVol <= 0.001f) return;

        AudioSource src = GetNextSfxSource();
        src.pitch = Random.Range(minPitch, maxPitch);
        src.volume = Mathf.Clamp01(finalVol);
        src.PlayOneShot(clip);
    }

    // =========================================================================================
    // 1. ARAYÜZ & MAÐAZA SESLERÝ
    // =========================================================================================
    public static void PlayUIHover()
    {
        if (Instance == null) EnsureExists();
        if (Time.unscaledTime - Instance.lastHoverSoundTime < 0.04f) return;
        Instance.lastHoverSoundTime = Time.unscaledTime;
        Instance.PlaySfxInternal(Instance.uiHoverTickClip, 0.45f, 0.96f, 1.04f);
    }

    public static void PlayUIClick()
    {
        if (Instance == null) EnsureExists();
        Instance.PlaySfxInternal(Instance.uiButtonClickClip, 0.70f, 0.96f, 1.04f);
    }

    public static void PlayStorePurchase()
    {
        if (Instance == null) EnsureExists();
        Instance.PlaySfxInternal(Instance.storePurchaseClip, 0.78f, 0.98f, 1.03f);
    }

    public static void PlayAchievementUnlock(AudioClip clip)
    {
        if (clip != null)
            EnsureExists().PlaySfxInternal(clip, 0.8f, 1f, 1f);
    }

    public static void PlayGoldPickup(GoldPickupType type)
    {
        if (Instance == null) EnsureExists();
        float now = Time.unscaledTime;
        if (now - Instance.lastGoldCollectTime <= Instance.goldComboResetWindow)
            Instance.currentGoldCombo = Mathf.Min(Instance.maxGoldComboSteps, Instance.currentGoldCombo + 1);
        else
            Instance.currentGoldCombo = 0;

        Instance.lastGoldCollectTime = now;

        float comboPitch = 1.0f + (Instance.currentGoldCombo * Instance.goldComboPitchStep);
        AudioClip targetClip = (type == GoldPickupType.SharedJackpotGold)
            ? Instance.sharedGoldClip
            : Instance.personalGoldClip;

        Instance.PlaySfxInternal(targetClip, 0.68f, comboPitch * 0.98f, comboPitch * 1.02f);
    }

    // =========================================================================================
    // 2. KARAKTER SÝLAH SESLERÝ (%5-%10 PITCH RANDOMIZATION ÝLE)
    // =========================================================================================
    public static void PlayWeaponAttack(WeaponCharacterPreset preset, bool isMelee)
    {
        if (Instance == null) EnsureExists();
        if (Time.time - Instance.lastWeaponSoundTime < 0.03f) return;
        Instance.lastWeaponSoundTime = Time.time;

        AudioClip clip = null;
        float baseVol = 0.65f;

        switch (preset)
        {
            case WeaponCharacterPreset.Archaeologist: clip = Instance.archaeologistBoneClip; break;
            case WeaponCharacterPreset.Archer: clip = Instance.archerArrowClip; break;
            case WeaponCharacterPreset.Chimpanzee: clip = Instance.chimpanzeeBananaClip; break;
            case WeaponCharacterPreset.Diver: clip = Instance.diverClamClip; break;
            case WeaponCharacterPreset.Knight: clip = Instance.knightSwordClip; baseVol = 0.72f; break;
            case WeaponCharacterPreset.Magician: clip = Instance.magicianCardClip; break;
            case WeaponCharacterPreset.Soldier: clip = Instance.soldierBulletClip; baseVol = 0.75f; break;
            case WeaponCharacterPreset.Alien:
                clip = Instance.alienStaffShootClip != null ? Instance.alienStaffShootClip : Instance.magicianCardClip;
                baseVol = 0.70f;
                break;
            case WeaponCharacterPreset.Magma:
                clip = Instance.magmaStaffShootClip != null ? Instance.magmaStaffShootClip : Instance.magicianCardClip;
                baseVol = 0.72f;
                break;
            default:
                clip = isMelee ? Instance.knightSwordClip : Instance.archerArrowClip;
                break;
        }

        float pVar = Instance.weaponPitchRandomness;
        Instance.PlaySfxInternal(clip, baseVol, 1f - pVar, 1f + pVar);
    }

    // =========================================================================================
    // 3. VURUÞ, HASAR VE ÖLÜM SESLERÝ
    // =========================================================================================
    public static void PlayEnemyHit(bool isCrit, float enemyArmor, bool isEliteOrBoss)
    {
        if (Instance == null) EnsureExists();
        if (!isCrit && Time.time - Instance.lastEnemyHitSoundTime < 0.045f) return;
        Instance.lastEnemyHitSoundTime = Time.time;

        if (isCrit)
        {
            Instance.PlaySfxInternal(Instance.enemyHitCritClip, 0.78f, 0.94f, 1.06f);
        }
        else if (enemyArmor >= 15f || isEliteOrBoss)
        {
            Instance.PlaySfxInternal(Instance.enemyHitArmorClip, 0.68f, 0.92f, 1.05f);
        }
        else
        {
            Instance.PlaySfxInternal(Instance.enemyHitNormalClip, 0.62f, 0.92f, 1.08f);
        }
    }

    public static void PlayEnemyDeath()
    {
        if (Instance == null) EnsureExists();
        if (Time.time - Instance.lastEnemyDeathSoundTime < 0.05f) return;
        Instance.lastEnemyDeathSoundTime = Time.time;

        Instance.PlaySfxInternal(Instance.enemyDeathPuffClip, 0.62f, 0.90f, 1.10f);
    }

    public static void PlayPlayerHurt()
    {
        if (Instance == null) EnsureExists();
        Instance.PlaySfxInternal(Instance.playerHurtClip, 0.85f, 0.95f, 1.03f);
    }

    // =========================================================================================
    // 4. HAREKET SESLERÝ (ADIM, ZIPLAMA VE YERE ÝNÝÞ)
    // =========================================================================================
    public static void PlayFootstep(bool isRightFoot = true)
    {
        if (Instance == null) EnsureExists();
        float minP = isRightFoot ? 0.93f : 1.00f;
        float maxP = isRightFoot ? 0.99f : 1.06f;
        Instance.PlaySfxInternal(Instance.footstepClip, 0.36f, minP, maxP);
    }

    public static void PlayJump()
    {
        if (Instance == null) EnsureExists();
        Instance.PlaySfxInternal(Instance.jumpClip, 0.55f, 0.95f, 1.05f);
    }

    public static void PlayLand()
    {
        if (Instance == null) EnsureExists();
        Instance.PlaySfxInternal(Instance.landClip, 0.50f, 0.92f, 1.04f);
    }

    public static void PlayAreaExplosion(bool isMagmaFire)
    {
        if (Instance == null) EnsureExists();
        if (Time.time - Instance.lastAreaExplosionSoundTime < 0.045f) return;
        Instance.lastAreaExplosionSoundTime = Time.time;

        AudioClip clip = isMagmaFire ? Instance.magmaFireExplosionClip : Instance.alienPlasmaExplosionClip;
        if (clip == null) return;

        Instance.PlaySfxInternal(clip, 0.74f, 0.93f, 1.07f);
    }

#if UNITY_EDITOR
    [MenuItem("GameObject/ChaosAndChance/Sahneye AudioManager Objesini Ekle", false, 10)]
    public static void CreateSceneAudioManagerObject()
    {
        AudioManager existing = FindFirstObjectByType<AudioManager>();
        if (existing != null)
        {
            Selection.activeGameObject = existing.gameObject;
            return;
        }
        GameObject go = new GameObject("AudioManager");
        go.AddComponent<AudioManager>();
        EditorSceneManager.MarkSceneDirty(go.scene);
        Selection.activeGameObject = go;
    }
#endif
}