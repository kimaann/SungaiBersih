using UnityEngine;

// Manajer SFX statis: load 9 audio Kenney dari Resources/Audio dan simpan toggle di PlayerPrefs.
public static class GameSfx
{
    private const string SoundPrefKey = "SB_SoundEnabled";

    // Urutan enum harus cocok dengan urutan array Resources.Load di EnsureReady().
    private enum ClipId { Click, Pick, Good, Bad, Win, Lose, Star, HitRock, HitWood }

    private static AudioSource source;
    private static AudioClip[] clips;

    public static bool SoundEnabled
    {
        get => PlayerPrefs.GetInt(SoundPrefKey, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(SoundPrefKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    public static bool ToggleSound()
    {
        bool next = !SoundEnabled;
        SoundEnabled = next;
        if (next)
            PlayClick();
        return next;
    }

    public static void PlayClick() => Play(ClipId.Click, 0.55f);
    public static void PlayPick() => Play(ClipId.Pick, 0.65f);
    public static void PlayGood() => Play(ClipId.Good, 0.7f);
    public static void PlayBad() => Play(ClipId.Bad, 0.7f);
    public static void PlayWin() => Play(ClipId.Win, 0.75f);
    public static void PlayLose() => Play(ClipId.Lose, 0.75f);
    public static void PlayStar() => Play(ClipId.Star, 0.65f);
    public static void PlayHitRock() => Play(ClipId.HitRock, 0.8f);
    public static void PlayHitWood() => Play(ClipId.HitWood, 0.8f);

    private static void EnsureReady()
    {
        if (clips == null)
        {
            clips = new[]
            {
                Resources.Load<AudioClip>("Audio/sfx_click"),
                Resources.Load<AudioClip>("Audio/sfx_pick"),
                Resources.Load<AudioClip>("Audio/sfx_good"),
                Resources.Load<AudioClip>("Audio/sfx_bad"),
                Resources.Load<AudioClip>("Audio/sfx_win"),
                Resources.Load<AudioClip>("Audio/sfx_lose"),
                Resources.Load<AudioClip>("Audio/sfx_star"),
                Resources.Load<AudioClip>("Audio/sfx_hit_rock"),
                Resources.Load<AudioClip>("Audio/sfx_hit_wood")
            };
        }

        // DontDestroyOnLoad agar suara klik tombol RETRY/MENU tidak terpotong saat LoadScene.
        if (source == null)
        {
            GameObject host = new GameObject("GameSfx_AudioHost");
            Object.DontDestroyOnLoad(host);
            source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
        }
    }

    private static void Play(ClipId id, float volume)
    {
        if (!SoundEnabled)
            return;

        EnsureReady();
        AudioClip clip = clips[(int)id];
        if (clip != null && source != null)
            source.PlayOneShot(clip, volume);
    }
}
