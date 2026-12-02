using UnityEngine;

internal class AudioManager : MonoBehaviour
{
    internal static AudioManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        // DontDestroyOnLoad(gameObject);

        _musicEnabled = PlayerPrefs.GetInt(PrefKeyMusic, 1) == 1;
        _sfxEnabled   = PlayerPrefs.GetInt(PrefKeysfx,   1) == 1;
        _musicVolume  = PlayerPrefs.GetFloat(PrefKeyMusicVol, 0.5f);
        _sfxVolume    = PlayerPrefs.GetFloat(PrefKeySfxVol,   1.0f);

        ApplyMusicVolume();
        ApplySfxVolume();
    }

    private const string PrefKeyMusic    = "audio_music_enabled";
    private const string PrefKeysfx      = "audio_sfx_enabled";
    private const string PrefKeyMusicVol = "audio_music_volume";
    private const string PrefKeySfxVol   = "audio_sfx_volume";

    [Header("Audio Sources")]
    [SerializeField] private AudioSource bgMusicSource;
    [SerializeField] private AudioSource uiSource;
    [UnityEngine.Serialization.FormerlySerializedAs("wheelSegmentSource")]
    [SerializeField] private AudioSource reelStopSource;
    [SerializeField] private AudioSource reserveSource;

    [Header("Audio Clips")]
    [SerializeField] private AudioClip clipGameMainBg;
    [SerializeField] private AudioClip clipBetPlusMinus;
    [SerializeField] private AudioClip clipMaxBetReached;
    [UnityEngine.Serialization.FormerlySerializedAs("clip3UspinWinLineLoop")]
    [SerializeField] private AudioClip clipFeatureTriggerLoop;
    [SerializeField] private AudioClip clipWinObjectBg;
    [SerializeField] private AudioClip clipPrimaryActionButton;
    [SerializeField] private AudioClip clipGeneralButtonClick;
    [SerializeField] private AudioClip clipPopupOpenClose;
    [SerializeField] private AudioClip clipAutoplayPanelOpen;
    [SerializeField] private AudioClip clipFreeSpinBg;
    [SerializeField] private AudioClip clipWinLinePhase1Start;
    [SerializeField] private AudioClip clipReelStop;
    [SerializeField] private AudioClip clipAnticipation;
    [SerializeField] private AudioClip clipFlowerOpen;
    [SerializeField] private AudioClip clipMysteryCoin;
    [SerializeField] private AudioClip clipFlowerTap;
    [SerializeField] private AudioClip clipPickBonusTriggerPopup;
    [SerializeField] private AudioClip clipPickBonusAnimalReveal;
    [SerializeField] private AudioClip clipPickBonusAllReveal;
    [SerializeField] private AudioClip clipBigWin;

    private bool _musicEnabled = true;
    private bool _sfxEnabled   = true;
    private float _musicVolume = 0.5f;
    private float _sfxVolume   = 1.0f;

    internal bool MusicEnabled => _musicEnabled;
    internal bool SfxEnabled   => _sfxEnabled;
    internal float MusicVolume => _musicVolume;
    internal float SfxVolume   => _sfxVolume;

    internal void SetMusicEnabled(bool on)
    {
        _musicEnabled = on;
        PlayerPrefs.SetInt(PrefKeyMusic, on ? 1 : 0);
        PlayerPrefs.Save();
        ApplyMusicVolume();
    }

    internal void SetSfxEnabled(bool on)
    {
        _sfxEnabled = on;
        PlayerPrefs.SetInt(PrefKeysfx, on ? 1 : 0);
        PlayerPrefs.Save();
        ApplySfxVolume();
    }

    internal void SetMusicVolume(float volume)
    {
        _musicVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(PrefKeyMusicVol, _musicVolume);
        PlayerPrefs.Save();
        ApplyMusicVolume();
    }

    internal void SetSfxVolume(float volume)
    {
        _sfxVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(PrefKeySfxVol, _sfxVolume);
        PlayerPrefs.Save();
        ApplySfxVolume();
    }

    private void ApplyMusicVolume()
    {
        if (bgMusicSource == null) return;
        bgMusicSource.volume = _musicEnabled ? _musicVolume : 0f;
    }

    private void ApplySfxVolume()
    {
        float v = _sfxEnabled ? _sfxVolume : 0f;
        if (uiSource       != null) uiSource.volume       = v;
        if (reelStopSource != null) reelStopSource.volume = v;
        if (reserveSource  != null) reserveSource.volume  = v;
    }

    /// <summary>
    /// Uses UI source (AudioSource 2). If busy/playing, falls back to reserve source (AudioSource 4).
    /// </summary>
    private void PlayUISound(AudioClip clip)
    {
        if (!_sfxEnabled || clip == null) return;

        if (uiSource != null && !uiSource.isPlaying)
        {
            uiSource.PlayOneShot(clip);
        }
        else if (reserveSource != null)
        {
            reserveSource.PlayOneShot(clip);
        }
        else if (uiSource != null)
        {
            uiSource.PlayOneShot(clip);
        }
    }

    private void PlayLoop(AudioSource source, AudioClip clip)
    {
        if (source == null || clip == null) return;
        source.clip   = clip;
        source.loop   = true;
        source.volume = _musicEnabled ? _musicVolume : 0f;
        source.Play();
    }

    private void StopSource(AudioSource source)
    {
        if (source == null) return;
        source.Stop();
        source.loop = false;
    }

    private void StopSourceIfClip(AudioSource source, AudioClip clip)
    {
        if (source != null && source.clip == clip)
        {
            StopSource(source);
        }
    }

    // 1. Game Main BG
    internal void PlayBgMusic()
    {
        if (bgMusicSource == null || clipGameMainBg == null) return;
        if (bgMusicSource.isPlaying && bgMusicSource.clip == clipGameMainBg) return;

        PlayLoop(bgMusicSource, clipGameMainBg);
    }

    internal void StopBgMusic()
    {
        StopSource(bgMusicSource);
    }

    // 2. Bet Plus / Bet Minus (one for both)
    internal void PlayBetPlusMinus()
    {
        PlayUISound(clipBetPlusMinus);
    }

    // 3. Max Bet Reached
    internal void PlayMaxBetReached()
    {
        PlayUISound(clipMaxBetReached);
    }

    // 4. Feature Trigger (Free Spins / Pick Bonus)
    internal void PlayFeatureTriggerLoop()
    {
        if (!_sfxEnabled || clipFeatureTriggerLoop == null) return;
        PlayUISound(clipFeatureTriggerLoop);
    }

    internal void StopFeatureTriggerLoop()
    {
        StopSourceIfClip(uiSource, clipFeatureTriggerLoop);
        StopSourceIfClip(reserveSource, clipFeatureTriggerLoop);
    }

    // 5. Win Object Popup SFX (One-Shot)
    internal void PlayWinObjectBg()
    {
        if (!_sfxEnabled || clipWinObjectBg == null) return;
        PlayUISound(clipWinObjectBg);
    }

    internal void StopWinObjectBg()
    {
        StopSourceIfClip(uiSource, clipWinObjectBg);
        StopSourceIfClip(reserveSource, clipWinObjectBg);
        StopSourceIfClip(uiSource, clipPickBonusTriggerPopup);
        StopSourceIfClip(reserveSource, clipPickBonusTriggerPopup);
        StopSourceIfClip(uiSource, clipBigWin);
        StopSourceIfClip(reserveSource, clipBigWin);
    }

    // 6. Spin / Stop / Take / AutoplayStop Btn Sound
    internal void PlayPrimaryActionButton()
    {
        PlayUISound(clipPrimaryActionButton != null ? clipPrimaryActionButton : clipGeneralButtonClick);
    }

    // 7. General Button Click
    internal void PlayButton()
    {
        PlayUISound(clipGeneralButtonClick);
    }

    // 8. Popup Open Close Sound
    internal void PlayPopupOpenClose()
    {
        PlayUISound(clipPopupOpenClose != null ? clipPopupOpenClose : clipGeneralButtonClick);
    }

    // 9. Autoplay Panel Open Sound
    internal void PlayAutoplayPanelOpen()
    {
        PlayUISound(clipAutoplayPanelOpen != null ? clipAutoplayPanelOpen : clipPopupOpenClose);
    }

    // 10. FreeSpin BG (loop while free spin)
    internal void PlayFreeSpinBg()
    {
        if (clipFreeSpinBg == null) return;
        PlayLoop(bgMusicSource, clipFreeSpinBg);
    }

    // 11. Win Line Phase 1 Start
    internal void PlayWinLinePhase1Start()
    {
        PlayUISound(clipWinLinePhase1Start);
    }

    // 12. Slot Reel Column Stop Sound
    internal void PlayReelStop()
    {
        if (!_sfxEnabled || clipReelStop == null) return;

        if (reelStopSource != null)
            reelStopSource.PlayOneShot(clipReelStop);
        else
            PlayUISound(clipReelStop);
    }

    // 13. Anticipation Tension Sound
    internal void PlayAnticipation()
    {
        if (!_sfxEnabled || clipAnticipation == null) return;
        PlayUISound(clipAnticipation);
    }

    // 16. Flower Open Sound
    internal void PlayFlowerOpen()
    {
        if (!_sfxEnabled || clipFlowerOpen == null) return;
        PlayUISound(clipFlowerOpen);
    }

    // 17. Mystery Coin Impact Sound
    internal void PlayMysteryCoin()
    {
        if (!_sfxEnabled || clipMysteryCoin == null) return;
        PlayUISound(clipMysteryCoin);
    }

    // 18. Pick Bonus Flower Tap Sound
    internal void PlayFlowerTap()
    {
        if (!_sfxEnabled || clipFlowerTap == null) return;
        PlayUISound(clipFlowerTap);
    }

    // 19. Pick Bonus Trigger Popup Sound (One-Shot)
    internal void PlayPickBonusTriggerPopup()
    {
        if (!_sfxEnabled) return;
        AudioClip clip = clipPickBonusTriggerPopup != null ? clipPickBonusTriggerPopup : clipWinObjectBg;
        PlayUISound(clip);
    }

    // 20. Pick Bonus Animal Reveal Sound (Phase 2)
    internal void PlayPickBonusAnimalReveal()
    {
        if (!_sfxEnabled || clipPickBonusAnimalReveal == null) return;
        PlayUISound(clipPickBonusAnimalReveal);
    }

    // 21. Pick Bonus All Remaining Reveal Sound (Phase 2 End)
    internal void PlayPickBonusAllReveal()
    {
        if (!_sfxEnabled || clipPickBonusAllReveal == null) return;
        PlayUISound(clipPickBonusAllReveal);
    }

    // 22. Big Win Popup SFX (One-Shot)
    internal void PlayBigWin()
    {
        if (!_sfxEnabled) return;
        if (uiSource != null && uiSource.isPlaying) StopSource(uiSource);
        if (reserveSource != null && reserveSource.isPlaying) StopSource(reserveSource);

        AudioClip clip = clipBigWin != null ? clipBigWin : clipWinObjectBg;
        PlayUISound(clip);
    }

    private bool isForceMuted = false;

    internal void SetMuteAll(bool forceMute)
    {
        if (forceMute == isForceMuted) return;
        isForceMuted = forceMute;

        AudioListener.volume = forceMute ? 0f : 1f;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        SetMuteAll(!hasFocus);
    }

    private void OnApplicationPause(bool isPaused)
    {
        SetMuteAll(isPaused);
    }
}
