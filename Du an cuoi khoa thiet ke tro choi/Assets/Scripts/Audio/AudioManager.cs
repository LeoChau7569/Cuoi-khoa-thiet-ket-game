using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }
    [SerializeField] private bool useMixerExposedParams = false;
    [Header("Unity AudioMixer & Groups (Tạo tự động qua Tools > Survivor2D > Generate & Bind GameAudioMixer)")]
    public AudioMixer masterMixer;
    public AudioMixerGroup menuMusicGroup;
    public AudioMixerGroup gameplayMusicGroup;
    public AudioMixerGroup bossMusicGroup;
    public AudioMixerGroup weaponsGroup;
    public AudioMixerGroup enemiesGroup;
    public AudioMixerGroup playerGroup;
    public AudioMixerGroup expGroup;
    public AudioMixerGroup itemsRewardsGroup;
    public AudioMixerGroup rouletteGroup;
    public AudioMixerGroup bossGroup;
    public AudioMixerGroup uiButtonGroup;
    public AudioMixerGroup uiHoverGroup;
    public AudioMixerGroup uiConfirmGroup;
    public AudioMixerGroup uiTransitionGroup;

    [Header("A. Music Clips")]
    public AudioClip menuMusicClip;
    public AudioClip bgmClip;          // Gameplay Music (giữ nguyên tên biến cũ để không mất clip)
    public AudioClip bossMusicClip;

    [Header("B. Weapons Clips")]
    public AudioClip shootBasicClip;
    public AudioClip shootMachineGunClip;
    public AudioClip shootCannonClip;

    [Header("C. Enemies Clips")]
    public AudioClip hitEnemyClip;
    public AudioClip enemyDieClip;
    public AudioClip enemySpawnClip;
    public AudioClip eliteEnemyClip;

    [Header("D. Player Clips")]
    public AudioClip playerHurtClip;
    public AudioClip playerDeathClip;
    public AudioClip playerHealClip;
    public AudioClip playerInteractClip;

    [Header("E. EXP & Progression Clips")]
    public AudioClip pickupExpClip;
    public AudioClip levelUpClip;
    public AudioClip evolutionClip;

    [Header("F. Items & Rewards Clips")]
    public AudioClip pickupHealthClip;
    public AudioClip openChestClip;
    public AudioClip claimRewardClip;
    public AudioClip jackpotClip;

    [Header("G. Roulette Clips")]
    public AudioClip rouletteTickClip;
    public AudioClip rouletteSpinClip;
    public AudioClip rouletteResultClip;

    [Header("H. Boss & End-Game Clips")]
    public AudioClip bossSkillClip;
    public AudioClip bossAttackClip;
    public AudioClip bossWarningClip;
    public AudioClip victoryClip;
    public AudioClip gameOverClip;

    [Header("I. UI Interface Clips")]
    public AudioClip buttonClickClip;
    public AudioClip buttonHoverClip;
    public AudioClip confirmClip;
    public AudioClip backClip;
    public AudioClip menuTransitionClip;

    private bool isVictoryLooping = false;

    private enum MusicContext { None, Menu, Gameplay, Boss }
    private MusicContext currentMusicContext = MusicContext.None;

    private AudioSource bgmSource;
    private AudioSource rouletteSource;
    private AudioSource uiSource;
    private readonly List<AudioSource> gameplaySfxPool = new List<AudioSource>();
    private readonly Dictionary<string, float> lastPlayTimes = new Dictionary<string, float>();
    private readonly Dictionary<string, AudioClip> synthClips = new Dictionary<string, AudioClip>();
    private float lastTimeScale = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBootstrap()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("AudioManager_Auto");
        go.AddComponent<AudioManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            if (this.masterMixer != null || this.bgmClip != null || this.shootBasicClip != null)
            {
                Instance.CopyBindingsFrom(this);
            }
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        AudioSettingsStore.EnsureLoaded();
        AudioSettingsStore.OnSettingsChanged += ApplyAllMixerVolumes;

        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.loop = true;
        bgmSource.playOnAwake = false;
        bgmSource.ignoreListenerPause = true;

        rouletteSource = gameObject.AddComponent<AudioSource>();
        rouletteSource.playOnAwake = false;
        rouletteSource.ignoreListenerPause = true;

        uiSource = gameObject.AddComponent<AudioSource>();
        uiSource.playOnAwake = false;
        uiSource.ignoreListenerPause = true;

        for (int i = 0; i < 18; i++)
        {
            AudioSource src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.ignoreListenerPause = false;
            gameplaySfxPool.Add(src);
        }

        BuildProceduralSynthClips();
        // Nhạc nền chiptune tự soạn (Resources/Audio/Music): menu / trận đấu / trùm
        if (menuMusicClip == null) menuMusicClip = Resources.Load<AudioClip>("Audio/Music/menu");
        if (bgmClip == null) bgmClip = Resources.Load<AudioClip>("Audio/Music/battle");
        if (bossMusicClip == null) bossMusicClip = Resources.Load<AudioClip>("Audio/Music/boss");
        ApplyAllMixerVolumes();
    }

    private void CopyBindingsFrom(AudioManager src)
    {
        masterMixer = src.masterMixer ?? masterMixer;
        menuMusicGroup = src.menuMusicGroup ?? menuMusicGroup;
        gameplayMusicGroup = src.gameplayMusicGroup ?? gameplayMusicGroup;
        bossMusicGroup = src.bossMusicGroup ?? bossMusicGroup;
        weaponsGroup = src.weaponsGroup ?? weaponsGroup;
        enemiesGroup = src.enemiesGroup ?? enemiesGroup;
        playerGroup = src.playerGroup ?? playerGroup;
        expGroup = src.expGroup ?? expGroup;
        itemsRewardsGroup = src.itemsRewardsGroup ?? itemsRewardsGroup;
        rouletteGroup = src.rouletteGroup ?? rouletteGroup;
        bossGroup = src.bossGroup ?? bossGroup;
        uiButtonGroup = src.uiButtonGroup ?? uiButtonGroup;
        uiHoverGroup = src.uiHoverGroup ?? uiHoverGroup;
        uiConfirmGroup = src.uiConfirmGroup ?? uiConfirmGroup;
        uiTransitionGroup = src.uiTransitionGroup ?? uiTransitionGroup;

        menuMusicClip = src.menuMusicClip ?? menuMusicClip;
        bgmClip = src.bgmClip ?? bgmClip;
        bossMusicClip = src.bossMusicClip ?? bossMusicClip;
        shootBasicClip = src.shootBasicClip ?? shootBasicClip;
        shootMachineGunClip = src.shootMachineGunClip ?? shootMachineGunClip;
        shootCannonClip = src.shootCannonClip ?? shootCannonClip;
        hitEnemyClip = src.hitEnemyClip ?? hitEnemyClip;
        enemyDieClip = src.enemyDieClip ?? enemyDieClip;
        enemySpawnClip = src.enemySpawnClip ?? enemySpawnClip;
        eliteEnemyClip = src.eliteEnemyClip ?? eliteEnemyClip;
        playerHurtClip = src.playerHurtClip ?? playerHurtClip;
        playerDeathClip = src.playerDeathClip ?? playerDeathClip;
        playerHealClip = src.playerHealClip ?? playerHealClip;
        playerInteractClip = src.playerInteractClip ?? playerInteractClip;
        pickupExpClip = src.pickupExpClip ?? pickupExpClip;
        levelUpClip = src.levelUpClip ?? levelUpClip;
        evolutionClip = src.evolutionClip ?? evolutionClip;
        pickupHealthClip = src.pickupHealthClip ?? pickupHealthClip;
        openChestClip = src.openChestClip ?? openChestClip;
        claimRewardClip = src.claimRewardClip ?? claimRewardClip;
        jackpotClip = src.jackpotClip ?? jackpotClip;
        rouletteTickClip = src.rouletteTickClip ?? rouletteTickClip;
        rouletteSpinClip = src.rouletteSpinClip ?? rouletteSpinClip;
        rouletteResultClip = src.rouletteResultClip ?? rouletteResultClip;
        bossSkillClip = src.bossSkillClip ?? bossSkillClip;
        bossAttackClip = src.bossAttackClip ?? bossAttackClip;
        bossWarningClip = src.bossWarningClip ?? bossWarningClip;
        victoryClip = src.victoryClip ?? victoryClip;
        gameOverClip = src.gameOverClip ?? gameOverClip;
        buttonClickClip = src.buttonClickClip ?? buttonClickClip;
        buttonHoverClip = src.buttonHoverClip ?? buttonHoverClip;
        confirmClip = src.confirmClip ?? confirmClip;
        backClip = src.backClip ?? backClip;
        menuTransitionClip = src.menuTransitionClip ?? menuTransitionClip;

        ApplyAllMixerVolumes();
        if (currentMusicContext == MusicContext.Menu)
            PlayMenuMusic();
        else if (currentMusicContext == MusicContext.Boss)
            PlayBossMusic();
        else if (currentMusicContext == MusicContext.Gameplay)
            PlayGameplayMusic();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            AudioSettingsStore.OnSettingsChanged -= ApplyAllMixerVolumes;
            Instance = null;
        }
    }

    private void Update()
    {
        if (lastTimeScale > 0f && Time.timeScale <= 0f)
        {
            StopAllGameplaySfx();
        }
        lastTimeScale = Time.timeScale;
    }

    // ── ĐỒNG BỘ VOLUME VÀ MUTE LÊN UNITY AUDIOMIXER ─────────────
    public void ApplyAllMixerVolumes()
    {
        if (masterMixer != null)
        {
            SetMixerGroupDb("MasterVol", AudioSettingsStore.IsMuted(AudioChannel.Master) ? 0f : AudioSettingsStore.GetVolume(AudioChannel.Master));
            SetMixerGroupDb("MusicVol", AudioSettingsStore.GetEffectiveChannelVolume(AudioChannel.Music));
            SetMixerGroupDb("WeaponsVol", AudioSettingsStore.GetEffectiveChannelVolume(AudioChannel.Weapons));
            SetMixerGroupDb("EnemiesVol", AudioSettingsStore.GetEffectiveChannelVolume(AudioChannel.Enemies));
            SetMixerGroupDb("PlayerVol", AudioSettingsStore.GetEffectiveChannelVolume(AudioChannel.Player));
            SetMixerGroupDb("ExpVol", AudioSettingsStore.GetEffectiveChannelVolume(AudioChannel.Exp));
            SetMixerGroupDb("ItemsVol", AudioSettingsStore.GetEffectiveChannelVolume(AudioChannel.ItemsRewards));
            SetMixerGroupDb("RouletteVol", AudioSettingsStore.GetEffectiveChannelVolume(AudioChannel.Roulette));
            SetMixerGroupDb("BossVol", AudioSettingsStore.GetEffectiveChannelVolume(AudioChannel.Boss));
            SetMixerGroupDb("UiVol", AudioSettingsStore.GetEffectiveChannelVolume(AudioChannel.UI));
        }

        if (bgmSource != null)
        {
            float baseMusicGain = currentMusicContext == MusicContext.Boss ? 1.15f : 1.0f;
            bgmSource.volume = HasMixerRouting(bgmSource)
                ? baseMusicGain
                : baseMusicGain * GetSoftwareFallbackGain(AudioChannel.Music);
        }
    }

    private void SetMixerGroupDb(string exposedParam, float linear01)
    {
        if (!useMixerExposedParams || masterMixer == null) return;
        if (!masterMixer.GetFloat(exposedParam, out _)) return;
        float db = linear01 <= 0.0001f ? -80f : Mathf.Log10(Mathf.Clamp(linear01, 0.0001f, 1f)) * 20f;
        masterMixer.SetFloat(exposedParam, db);
    }

    private bool HasMixerRouting(AudioSource src)
    {
        return useMixerExposedParams && masterMixer != null && src != null && src.outputAudioMixerGroup != null;
    }

    private float GetSoftwareFallbackGain(AudioChannel channel)
    {
        if (AudioSettingsStore.IsMuted(AudioChannel.Master) || AudioSettingsStore.IsMuted(channel))
            return 0f;
        return AudioSettingsStore.GetVolume(AudioChannel.Master) * AudioSettingsStore.GetVolume(channel);
    }
    // ── QUẢN LÝ NHẠC NỀN THEO NGỮ CẢNH (MENU / GAMEPLAY / BOSS) ─
    public void PlayMenuMusic()
    {
        isVictoryLooping = false;
        SwitchMusic(MusicContext.Menu, menuMusicClip != null ? menuMusicClip : bgmClip, menuMusicGroup, 1.0f);
    }

    public void StartBackgroundMusic()
    {
        if (isVictoryLooping || currentMusicContext == MusicContext.Boss) return;
        PlayGameplayMusic();
    }

    public void PlayGameplayMusic()
    {
        if (isVictoryLooping) return; // Đang ăn mừng Victory thì không cho nhạc thường đè lên
        SwitchMusic(MusicContext.Gameplay, bgmClip, gameplayMusicGroup, 1.0f);
    }

    public void PlayBossMusic()
    {
        isVictoryLooping = false;
        AudioClip clip = bossMusicClip != null ? bossMusicClip : bgmClip;
        float pitch = bossMusicClip != null ? 1.0f : 1.14f;
        SwitchMusic(MusicContext.Boss, clip, bossMusicGroup != null ? bossMusicGroup : gameplayMusicGroup, pitch);
    }

    public void SetBossMusicIntensify(bool isBossActive)
    {
        if (isBossActive) PlayBossMusic();
        else if (!isVictoryLooping) PlayGameplayMusic();
    }

    private void SwitchMusic(MusicContext targetContext, AudioClip customClip, AudioMixerGroup targetGroup, float pitch)
    {
        if (bgmSource == null) return;
        AudioClip clip = customClip != null ? customClip : synthClips["bgm"];

        bool sameClipPlaying = !isVictoryLooping && currentMusicContext == targetContext && bgmSource.clip == clip && bgmSource.isPlaying;
        currentMusicContext = targetContext;

        bgmSource.outputAudioMixerGroup = targetGroup;
        bgmSource.pitch = pitch;
        bgmSource.loop = true;
        float baseGain = targetContext == MusicContext.Boss ? 1.15f : 1.0f;
        bgmSource.volume = HasMixerRouting(bgmSource) ? baseGain : baseGain * GetSoftwareFallbackGain(AudioChannel.Music);

        if (!sameClipPlaying)
        {
            bgmSource.clip = clip;
            bgmSource.Play();
        }
    }
    // ── DỪNG ÂM THANH KHI PAUSE / CHUYỂN TRẠNG THÁI ──────────────
    public void StopAllGameplaySfx()
    {
        for (int i = 0; i < gameplaySfxPool.Count; i++)
        {
            if (gameplaySfxPool[i] != null && gameplaySfxPool[i].isPlaying)
                gameplaySfxPool[i].Stop();
        }
    }

    public void StopRouletteTick()
    {
        if (rouletteSource != null && rouletteSource.isPlaying)
            rouletteSource.Stop();
    }

    public void StopAllSfx()
    {
        StopAllGameplaySfx();
        StopRouletteTick();
        if (uiSource != null && uiSource.isPlaying)
            uiSource.Stop();
    }

    // ── C. WEAPONS ──────────────────────────────────────────────
    public void PlayShoot(int weaponTier)
    {
        if (weaponTier >= 2) PlayShootCannon();
        else if (weaponTier == 1) PlayShootMachineGun();
        else PlayShootBasic();
    }

    public void PlayShootBasic() => PlayGameplaySfx("shoot_basic", shootBasicClip, AudioChannel.Weapons, weaponsGroup, 0.06f, 0.62f, Random.Range(0.96f, 1.04f));
    public void PlayShootMachineGun() => PlayGameplaySfx("shoot_smg", shootMachineGunClip, AudioChannel.Weapons, weaponsGroup, 0.045f, 0.52f, Random.Range(0.96f, 1.06f));
    public void PlayShootCannon() => PlayGameplaySfx("shoot_cannon", shootCannonClip, AudioChannel.Weapons, weaponsGroup, 0.06f, 0.80f, Random.Range(0.95f, 1.03f));

    // ── D. ENEMIES ──────────────────────────────────────────────
    /// <summary>Âm thanh kỹ năng: slash, whoosh, zap, boom, ice, magic, burn.</summary>
    private readonly Dictionary<string, string> skKeyCache = new Dictionary<string, string>();

    public void PlaySkill(string key, float gain = 0.55f)
    {
        float minGap = key == "boom" || key == "thunder" || key == "rumble" || key == "void" ? 0.12f : 0.07f;
        if (!skKeyCache.TryGetValue(key, out string full)) { full = "sk_" + key; skKeyCache[key] = full; }   // không tạo chuỗi mới mỗi lần
        PlayGameplaySfx(full, null, AudioChannel.Weapons, weaponsGroup, minGap, gain, Random.Range(0.92f, 1.08f));
    }

    private AudioClip CreateNoiseSweepClip(string clipName, float duration, float f0, float f1, float amp, float attack)
    {
        // nhiễu lọc thông thấp có tần số cắt quét từ f0 -> f1, đường bao lên nhanh rồi tắt dần
        int sr = 22050, n = Mathf.Max(64, Mathf.CeilToInt(sr * duration));
        float[] d = new float[n];
        System.Random rng = new System.Random(clipName.GetHashCode());
        float y = 0f, y2 = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float fc = Mathf.Lerp(f0, f1, t);
            float a = Mathf.Clamp01(2f * Mathf.PI * fc / sr);
            float x = (float)(rng.NextDouble() * 2.0 - 1.0);
            y += a * (x - y); y2 += a * (y - y2);
            float env = t < attack ? t / Mathf.Max(0.001f, attack) : Mathf.Pow(1f - (t - attack) / (1f - attack), 2f);
            d[i] = y2 * env * amp * 2.2f;
        }
        AudioClip c = AudioClip.Create(clipName, n, 1, sr, false);
        c.SetData(d, 0);
        return c;
    }

    private AudioClip CreateZapClip(string clipName, float duration, float amp)
    {
        int sr = 22050, n = Mathf.CeilToInt(sr * duration);
        float[] d = new float[n];
        System.Random rng = new System.Random(clipName.GetHashCode());
        float ph = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float f = 1800f * (1f - t) + 300f + (float)rng.NextDouble() * 900f;   // tần số nhảy loạn = tia điện
            ph += 2f * Mathf.PI * f / sr;
            float sq = Mathf.Sin(ph) > 0f ? 1f : -1f;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            d[i] = Mathf.Lerp(sq, noise, 0.35f) * (1f - t) * (1f - t) * amp;
        }
        AudioClip c = AudioClip.Create(clipName, n, 1, sr, false);
        c.SetData(d, 0);
        return c;
    }

    public void PlayHitEnemy() => PlayGameplaySfx("hit", hitEnemyClip, AudioChannel.Enemies, enemiesGroup, 0.05f, 0.32f, Random.Range(0.90f, 1.15f));
    public void PlayEnemyDie(bool isEliteOrBoss)
    {
        if (isEliteOrBoss && eliteEnemyClip != null)
            PlayGameplaySfx("elite_die", eliteEnemyClip, AudioChannel.Enemies, enemiesGroup, 0.06f, 0.90f, 1.0f);
        else
            PlayGameplaySfx("die", enemyDieClip, AudioChannel.Enemies, enemiesGroup, 0.06f, isEliteOrBoss ? 0.90f : 0.45f, isEliteOrBoss ? 0.75f : Random.Range(0.95f, 1.1f));
    }
    public void PlayEnemySpawn() => PlayGameplaySfx("enemy_spawn", enemySpawnClip, AudioChannel.Enemies, enemiesGroup, 0.15f, 0.45f, Random.Range(0.95f, 1.05f));

    // ── E. PLAYER ───────────────────────────────────────────────
    public void PlayPlayerHurt() => PlayGameplaySfx("hurt", playerHurtClip, AudioChannel.Player, playerGroup, 0.15f, 0.82f, Random.Range(0.95f, 1.05f));
    public void PlayPlayerDeath() => PlayUiChannelSfx("gameover", playerDeathClip != null ? playerDeathClip : gameOverClip, AudioChannel.Player, playerGroup, 0.95f, 1.0f);
    public void PlayPlayerHeal() => PlayGameplaySfx("heal", playerHealClip != null ? playerHealClip : pickupHealthClip, AudioChannel.Player, playerGroup, 0.08f, 0.75f, 1.0f);
    public void PlayPlayerInteract() => PlayGameplaySfx("interact", playerInteractClip, AudioChannel.Player, playerGroup, 0.1f, 0.7f, 1.0f);

    // ── F. EXP & PROGRESSION ────────────────────────────────────
    public void PlayPickupExp() => PlayGameplaySfx("exp", pickupExpClip, AudioChannel.Exp, expGroup, 0.045f, 0.38f, Random.Range(1.0f, 1.22f));
    public void PlayLevelUp()
    {
        StopAllGameplaySfx();
        PlayUiChannelSfx("lvlup", levelUpClip, AudioChannel.Exp, expGroup, 0.95f, 1.0f);
    }
    public void PlayEvolution()
    {
        StopAllGameplaySfx();
        PlayUiChannelSfx("jackpot", evolutionClip != null ? evolutionClip : jackpotClip, AudioChannel.Exp, expGroup, 1.0f, 1.05f);
    }

    // ── G. ITEMS & REWARDS ──────────────────────────────────────
    public void PlayPickupHealth() => PlayGameplaySfx("heal", pickupHealthClip, AudioChannel.ItemsRewards, itemsRewardsGroup, 0.08f, 0.75f, 1.0f);
    public void PlayOpenChest()
    {
        StopAllGameplaySfx();
        PlayUiChannelSfx("chest", openChestClip, AudioChannel.ItemsRewards, itemsRewardsGroup, 0.90f, 1.0f);
    }
    public void PlayJackpot(bool isRareOrEvolution)
    {
        StopRouletteTick();
        if (isRareOrEvolution)
            PlayUiChannelSfx("jackpot", jackpotClip, AudioChannel.ItemsRewards, itemsRewardsGroup, 0.98f, 1.0f);
        else
            PlayUiChannelSfx("chest", openChestClip, AudioChannel.ItemsRewards, itemsRewardsGroup, 0.88f, 1.05f);
    }
    public void PlayClaimReward()
    {
        StopAllSfx();
        PlayUiChannelSfx("claim", claimRewardClip, AudioChannel.ItemsRewards, itemsRewardsGroup, 0.90f, 1.0f);
    }

    // ── H. ROULETTE ─────────────────────────────────────────────
    public void PlayRouletteTick(float progress01)
    {
        if (rouletteSource == null) return;
        AudioClip clip = rouletteTickClip != null ? rouletteTickClip : synthClips["roulette_tick"];
        if (clip == null) return;

        rouletteSource.Stop();
        rouletteSource.outputAudioMixerGroup = rouletteGroup;
        rouletteSource.clip = clip;
        rouletteSource.volume = HasMixerRouting(rouletteSource) ? 0.65f : 0.65f * GetSoftwareFallbackGain(AudioChannel.Roulette);
        rouletteSource.pitch = Mathf.Lerp(0.92f, 1.35f, Mathf.Clamp01(progress01));
        rouletteSource.Play();
    }

    public void PlayRouletteSpin()
    {
        if (rouletteSource == null || rouletteSpinClip == null) return;
        rouletteSource.Stop();
        rouletteSource.outputAudioMixerGroup = rouletteGroup;
        rouletteSource.clip = rouletteSpinClip;
        rouletteSource.volume = HasMixerRouting(rouletteSource) ? 0.70f : 0.70f * GetSoftwareFallbackGain(AudioChannel.Roulette);
        rouletteSource.pitch = 1.0f;
        rouletteSource.Play();
    }

    public void PlayRouletteResult(bool isJackpot)
    {
        StopRouletteTick();
        if (rouletteResultClip != null)
            PlayUiChannelSfx("chest", rouletteResultClip, AudioChannel.Roulette, rouletteGroup, 0.92f, 1.0f);
        else
            PlayJackpot(isJackpot);
    }

    // ── I. BOSS & END-GAME ──────────────────────────────────────
    public void PlayBossSkill() => PlayGameplaySfx("bossskill", bossSkillClip, AudioChannel.Boss, bossGroup, 0.12f, 0.85f, Random.Range(0.92f, 1.05f));
    public void PlayBossAttack() => PlayGameplaySfx("bossskill", bossAttackClip != null ? bossAttackClip : bossSkillClip, AudioChannel.Boss, bossGroup, 0.12f, 0.85f, 1.0f);
    public void PlayBossWarning() => PlayUiChannelSfx("bossskill", bossWarningClip != null ? bossWarningClip : bossSkillClip, AudioChannel.Boss, bossGroup, 0.95f, 0.85f);

    public void PlayVictory()
    {
        AudioClip clip = victoryClip != null ? victoryClip : (synthClips.ContainsKey("victory") ? synthClips["victory"] : null);
        if (isVictoryLooping && bgmSource != null && bgmSource.isPlaying && bgmSource.clip == clip)
            return; // Đã phát lặp liên tục từ lúc Boss gục rồi, giữ nguyên mạch nhạc

        StopAllSfx();
        isVictoryLooping = true;
        currentMusicContext = MusicContext.None;

        if (bgmSource != null && clip != null)
        {
            bgmSource.Stop();
            bgmSource.outputAudioMixerGroup = itemsRewardsGroup != null ? itemsRewardsGroup : menuMusicGroup;
            bgmSource.pitch = 1.0f;
            bgmSource.clip = clip;
            bgmSource.loop = true; // Lặp liên tục qua 15s nhặt đồ + bảng Victory cho tới khi về Menu
            bgmSource.volume = HasMixerRouting(bgmSource) ? 1.0f : GetSoftwareFallbackGain(AudioChannel.Music);
            bgmSource.Play();
        }
    }

    public void PlayGameOver()
    {
        isVictoryLooping = false;
        StopAllSfx();
        if (bgmSource != null) bgmSource.Stop();
        PlayUiChannelSfx("gameover", gameOverClip, AudioChannel.Player, playerGroup, 1.0f, 1.0f);
    }

    // ── J. UI INTERFACE ─────────────────────────────────────────
    public void PlayButtonClick() => PlayUiChannelSfx("ui_click", buttonClickClip != null ? buttonClickClip : claimRewardClip, AudioChannel.UI, uiButtonGroup, 0.85f, 1.0f);
    public void PlayButtonHover() => PlayUiChannelSfx("ui_hover", buttonHoverClip, AudioChannel.UI, uiHoverGroup != null ? uiHoverGroup : uiButtonGroup, 0.45f, 1.12f);
    public void PlayConfirm() => PlayUiChannelSfx("ui_confirm", confirmClip != null ? confirmClip : claimRewardClip, AudioChannel.UI, uiConfirmGroup != null ? uiConfirmGroup : uiButtonGroup, 0.90f, 1.05f);
    public void PlayBack() => PlayUiChannelSfx("ui_back", backClip != null ? backClip : buttonClickClip, AudioChannel.UI, uiButtonGroup, 0.80f, 0.88f);
    public void PlayMenuTransition() => PlayUiChannelSfx("ui_trans", menuTransitionClip, AudioChannel.UI, uiTransitionGroup != null ? uiTransitionGroup : uiButtonGroup, 0.70f, 1.0f);

    public void PlayChannelPreview(AudioChannel channel)
    {
        switch (channel)
        {
            case AudioChannel.Master:
            case AudioChannel.UI:
                PlayButtonClick();
                break;
            case AudioChannel.Weapons:
                PlayUiChannelSfx("shoot_basic", shootBasicClip, AudioChannel.Weapons, weaponsGroup, 0.65f, 1.0f);
                break;
            case AudioChannel.Enemies:
                PlayUiChannelSfx("hit", hitEnemyClip, AudioChannel.Enemies, enemiesGroup, 0.65f, 1.0f);
                break;
            case AudioChannel.Player:
                PlayUiChannelSfx("hurt", playerHurtClip, AudioChannel.Player, playerGroup, 0.65f, 1.0f);
                break;
            case AudioChannel.Exp:
                PlayUiChannelSfx("exp", pickupExpClip, AudioChannel.Exp, expGroup, 0.65f, 1.0f);
                break;
            case AudioChannel.ItemsRewards:
                PlayUiChannelSfx("chest", openChestClip, AudioChannel.ItemsRewards, itemsRewardsGroup, 0.65f, 1.0f);
                break;
            case AudioChannel.Roulette:
                PlayRouletteTick(0.65f);
                break;
            case AudioChannel.Boss:
                PlayUiChannelSfx("bossskill", bossSkillClip, AudioChannel.Boss, bossGroup, 0.65f, 1.0f);
                break;
        }
    }

    // ── CORE PLAYBACK HELPERS (KHÔNG NHÂN ĐÔI VOLUME) ───────────
    private void PlayGameplaySfx(string synthKey, AudioClip customClip, AudioChannel channel, AudioMixerGroup group, float minInterval, float relativeGain, float pitch)
    {
        if (Time.timeScale <= 0f) return;

        if (lastPlayTimes.TryGetValue(synthKey, out float lastTime) && Time.unscaledTime - lastTime < minInterval)
            return;
        lastPlayTimes[synthKey] = Time.unscaledTime;

        AudioClip clip = customClip != null ? customClip : (synthClips.ContainsKey(synthKey) ? synthClips[synthKey] : null);
        if (clip == null) return;

        AudioSource src = GetAvailableGameplaySource();
        src.outputAudioMixerGroup = group;
        src.clip = clip;
        src.pitch = pitch;
        src.volume = HasMixerRouting(src)
            ? Mathf.Clamp01(relativeGain)
            : Mathf.Clamp01(relativeGain * GetSoftwareFallbackGain(channel));
        src.Play();
    }

    private void PlayUiChannelSfx(string synthKey, AudioClip customClip, AudioChannel channel, AudioMixerGroup group, float relativeGain, float pitch)
    {
        if (uiSource == null) return;
        AudioClip clip = customClip != null ? customClip : (synthClips.ContainsKey(synthKey) ? synthClips[synthKey] : null);
        if (clip == null) return;

        uiSource.Stop();
        uiSource.outputAudioMixerGroup = group;
        uiSource.clip = clip;
        uiSource.pitch = pitch;
        uiSource.volume = HasMixerRouting(uiSource)
            ? Mathf.Clamp01(relativeGain)
            : Mathf.Clamp01(relativeGain * GetSoftwareFallbackGain(channel));
        uiSource.Play();
    }

    private AudioSource GetAvailableGameplaySource()
    {
        for (int i = 0; i < gameplaySfxPool.Count; i++)
        {
            if (!gameplaySfxPool[i].isPlaying)
                return gameplaySfxPool[i];
        }
        return gameplaySfxPool[0];
    }

    // ── PROCEDURAL SYNTH FALLBACK CLIPS ─────────────────────────
    private void BuildProceduralSynthClips()
    {
        synthClips["shoot_basic"] = CreateSweepClip("shoot_basic", 0.08f, 680f, 220f, 0.35f, false);
        synthClips["shoot_smg"] = CreateSweepClip("shoot_smg", 0.055f, 920f, 340f, 0.28f, true);
        synthClips["shoot_cannon"] = CreateSweepClip("shoot_cannon", 0.18f, 280f, 65f, 0.55f, true);
        synthClips["hit"] = CreateSweepClip("hit", 0.045f, 420f, 180f, 0.25f, true);
        synthClips["die"] = CreateSweepClip("die", 0.14f, 240f, 55f, 0.42f, true);
        synthClips["enemy_spawn"] = CreateSweepClip("enemy_spawn", 0.12f, 160f, 280f, 0.22f, true);
        synthClips["exp"] = CreateSweepClip("exp", 0.065f, 780f, 1280f, 0.26f, false);
        synthClips["heal"] = CreateArpeggioClip("heal", new[] { 523.25f, 659.25f, 783.99f }, 0.07f, 0.38f);
        synthClips["interact"] = CreateSweepClip("interact", 0.06f, 520f, 740f, 0.30f, false);
        synthClips["lvlup"] = CreateArpeggioClip("lvlup", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.085f, 0.48f);
        synthClips["chest"] = CreateArpeggioClip("chest", new[] { 440f, 554.37f, 659.25f, 880f, 1108.73f }, 0.09f, 0.52f);
        synthClips["bossskill"] = CreateSweepClip("bossskill", 0.32f, 190f, 48f, 0.55f, true);
        synthClips["hurt"] = CreateSweepClip("hurt", 0.16f, 210f, 85f, 0.50f, true);
        synthClips["victory"] = CreateArpeggioClip("victory", new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f }, 0.13f, 0.55f);
        synthClips["gameover"] = CreateArpeggioClip("gameover", new[] { 392f, 349.23f, 311.13f, 261.63f }, 0.18f, 0.50f);
        synthClips["roulette_tick"] = CreateSweepClip("roulette_tick", 0.035f, 950f, 620f, 0.32f, false);
        synthClips["jackpot"] = CreateArpeggioClip("jackpot", new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f, 1567.98f }, 0.075f, 0.62f);
        synthClips["claim"] = CreateArpeggioClip("claim", new[] { 659.25f, 987.77f }, 0.065f, 0.45f);
        synthClips["ui_click"] = CreateSweepClip("ui_click", 0.045f, 720f, 960f, 0.34f, false);
        synthClips["ui_hover"] = CreateSweepClip("ui_hover", 0.025f, 880f, 1040f, 0.22f, false);
        synthClips["ui_confirm"] = CreateArpeggioClip("ui_confirm", new[] { 587.33f, 880f }, 0.055f, 0.42f);
        synthClips["ui_back"] = CreateSweepClip("ui_back", 0.05f, 640f, 420f, 0.32f, false);
        synthClips["ui_trans"] = CreateSweepClip("ui_trans", 0.14f, 320f, 640f, 0.25f, true);
        synthClips["bgm"] = CreateLoopingBasslineClip("bgm", 3.2f);

        // ── Âm thanh kỹ năng / vũ khí đặc biệt (tự tổng hợp, không cần file) ──
        synthClips["sk_slash"] = CreateNoiseSweepClip("sk_slash", 0.16f, 5200f, 900f, 0.42f, 0.15f);
        synthClips["sk_whoosh"] = CreateNoiseSweepClip("sk_whoosh", 0.2f, 1400f, 3200f, 0.26f, 0.45f);
        synthClips["sk_zap"] = CreateZapClip("sk_zap", 0.18f, 0.38f);
        synthClips["sk_boom"] = CreateNoiseSweepClip("sk_boom", 0.45f, 900f, 60f, 0.62f, 0.05f);
        synthClips["sk_ice"] = CreateArpeggioClip("sk_ice", new[] { 1567.98f, 2093f, 2637f }, 0.045f, 0.3f);
        synthClips["sk_magic"] = CreateArpeggioClip("sk_magic", new[] { 659.25f, 987.77f, 1318.5f }, 0.05f, 0.26f);
        synthClips["sk_burn"] = CreateNoiseSweepClip("sk_burn", 0.3f, 700f, 1800f, 0.3f, 0.3f);
        // mỗi vũ khí đặc biệt một tiếng riêng
        synthClips["sk_shield"] = CreateFxClip("sk_shield", 0.25f, 880f, 1320f, 0.22f, 0, 0f, 0.02f, 2f, 18f);
        synthClips["sk_pulse"] = CreateFxClip("sk_pulse", 0.4f, 120f, 90f, 0.4f, 3, 0.1f, 0.05f, 1.5f, 8f);
        synthClips["sk_whistle"] = CreateFxClip("sk_whistle", 0.5f, 2200f, 500f, 0.22f, 0, 0.05f, 0.05f, 1f, 0f);
        synthClips["sk_ting"] = CreateFxClip("sk_ting", 0.18f, 2600f, 2450f, 0.2f, 1, 0f, 0.002f, 3f, 0f);
        synthClips["sk_click"] = CreateFxClip("sk_click", 0.07f, 1500f, 800f, 0.28f, 1, 0.3f, 0.001f, 2f, 0f);
        synthClips["sk_pierce"] = CreateNoiseSweepClip("sk_pierce", 0.22f, 3000f, 6500f, 0.3f, 0.05f);
        synthClips["sk_bell"] = CreateArpeggioClip("sk_bell", new[] { 1046.5f, 1567.98f }, 0.12f, 0.3f);
        synthClips["sk_squeak"] = CreateFxClip("sk_squeak", 0.1f, 2400f, 3400f, 0.16f, 1, 0f, 0.005f, 2f, 40f);
        synthClips["sk_roar"] = CreateNoiseSweepClip("sk_roar", 0.6f, 400f, 1600f, 0.45f, 0.15f);
        synthClips["sk_thunder"] = CreateNoiseSweepClip("sk_thunder", 0.7f, 2500f, 80f, 0.6f, 0.01f);
        synthClips["sk_rumble"] = CreateFxClip("sk_rumble", 0.6f, 70f, 40f, 0.6f, 0, 0.5f, 0.01f, 1.2f, 0f);
        synthClips["sk_void"] = CreateFxClip("sk_void", 0.8f, 300f, 40f, 0.42f, 2, 0.15f, 0.2f, 1f, 0f);
        synthClips["sk_dark"] = CreateFxClip("sk_dark", 0.5f, 220f, 110f, 0.32f, 2, 0.2f, 0.05f, 1.5f, 6f);
        synthClips["sk_laser"] = CreateFxClip("sk_laser", 0.35f, 600f, 900f, 0.16f, 2, 0f, 0.05f, 1f, 30f);
        synthClips["sk_warn"] = CreateFxClip("sk_warn", 0.16f, 900f, 900f, 0.2f, 1, 0f, 0.005f, 1f, 22f);
        synthClips["sk_evolve"] = CreateArpeggioClip("sk_evolve", new[] { 392f, 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f, 1567.98f }, 0.07f, 0.6f);
    }

    /// <summary>Âm thanh tổng hợp chung: wave 0 sin, 1 vuông, 2 răng cưa, 3 tam giác; trộn nhiễu; rung (tremolo).</summary>
    private AudioClip CreateFxClip(string clipName, float duration, float f0, float f1, float amp, int wave, float noiseMix, float attack, float decayPow, float tremHz)
    {
        int sr = 22050, n = Mathf.Max(64, Mathf.CeilToInt(sr * duration));
        float[] d = new float[n];
        System.Random rng = new System.Random(clipName.GetHashCode());
        float ph = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float f = f0 * Mathf.Pow(f1 / f0, t);
            ph += f / sr; ph -= Mathf.Floor(ph);
            float w;
            switch (wave)
            {
                case 1: w = ph < 0.5f ? 1f : -1f; break;
                case 2: w = ph * 2f - 1f; break;
                case 3: w = 4f * Mathf.Abs(ph - 0.5f) - 1f; break;
                default: w = Mathf.Sin(ph * 2f * Mathf.PI); break;
            }
            if (noiseMix > 0f) w = Mathf.Lerp(w, (float)(rng.NextDouble() * 2.0 - 1.0), noiseMix);
            float env = t < attack ? t / Mathf.Max(0.0005f, attack) : Mathf.Pow(1f - (t - attack) / (1f - attack), decayPow);
            if (tremHz > 0f) env *= 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * tremHz * t * duration);
            d[i] = w * env * amp;
        }
        AudioClip c = AudioClip.Create(clipName, n, 1, sr, false);
        c.SetData(d, 0);
        return c;
    }

    private AudioClip CreateSweepClip(string clipName, float duration, float startFreq, float endFreq, float amp, bool addNoise)
    {
        int sampleRate = 22050;
        int samples = Mathf.Max(64, Mathf.CeilToInt(sampleRate * duration));
        float[] data = new float[samples];
        float phase = 0f;
        System.Random rng = new System.Random(clipName.GetHashCode());

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float env = (1f - t) * (1f - t);
            float freq = Mathf.Lerp(startFreq, endFreq, t);
            phase += (2f * Mathf.PI * freq) / sampleRate;

            float wave = Mathf.Sin(phase);
            if (addNoise)
            {
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                wave = Mathf.Lerp(wave, noise, 0.45f);
            }
            data[i] = wave * env * amp;
        }

        AudioClip clip = AudioClip.Create(clipName, samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip CreateArpeggioClip(string clipName, float[] notes, float noteDur, float amp)
    {
        int sampleRate = 22050;
        int samplesPerNote = Mathf.CeilToInt(sampleRate * noteDur);
        int totalSamples = samplesPerNote * notes.Length;
        float[] data = new float[totalSamples];

        for (int n = 0; n < notes.Length; n++)
        {
            float freq = notes[n];
            float phase = 0f;
            for (int i = 0; i < samplesPerNote; i++)
            {
                float t = (float)i / samplesPerNote;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 1.15f)) * (1f - t * 0.4f);
                phase += (2f * Mathf.PI * freq) / sampleRate;
                float tone = (Mathf.Sin(phase) * 0.7f) + (Mathf.Sin(phase * 2f) * 0.3f);
                data[n * samplesPerNote + i] = tone * env * amp;
            }
        }

        AudioClip clip = AudioClip.Create(clipName, totalSamples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip CreateLoopingBasslineClip(string clipName, float duration)
    {
        int sampleRate = 22050;
        int totalSamples = Mathf.CeilToInt(sampleRate * duration);
        float[] data = new float[totalSamples];
        float[] bassNotes = { 110f, 110f, 130.81f, 146.83f, 110f, 110f, 164.81f, 146.83f };
        int stepSamples = totalSamples / bassNotes.Length;
        float phase = 0f;

        for (int i = 0; i < totalSamples; i++)
        {
            int step = Mathf.Min(bassNotes.Length - 1, i / stepSamples);
            float localT = (float)(i % stepSamples) / stepSamples;
            float env = (1f - localT * 0.65f);
            phase += (2f * Mathf.PI * bassNotes[step]) / sampleRate;
            float wave = Mathf.Sign(Mathf.Sin(phase)) * 0.35f + Mathf.Sin(phase) * 0.65f;
            data[i] = wave * env * 0.18f;
        }

        AudioClip clip = AudioClip.Create(clipName, totalSamples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}