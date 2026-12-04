using System;
using UnityEngine;

public enum AudioChannel
{
    Master = 0,
    Music = 1,
    Weapons = 2,
    Enemies = 3,
    Player = 4,
    Exp = 5,
    ItemsRewards = 6,
    Roulette = 7,
    Boss = 8,
    UI = 9
}

public static class AudioSettingsStore
{
    public const int ChannelCount = 10;
    private const string VolKeyPrefix = "S2D_Audio_Vol_";
    private const string MuteKeyPrefix = "S2D_Audio_Mute_";

    private static readonly float[] volumes = new float[ChannelCount];
    private static readonly bool[] muted = new bool[ChannelCount];
    private static bool initialized = false;

    public static event Action OnSettingsChanged;

    public static float GetDefaultVolume(AudioChannel channel)
    {
        switch (channel)
        {
            case AudioChannel.Master: return 0.85f;
            case AudioChannel.Music: return 0.45f;
            case AudioChannel.Weapons: return 0.85f;
            case AudioChannel.Enemies: return 0.75f;
            case AudioChannel.Player: return 0.85f;
            case AudioChannel.Exp: return 0.70f;
            case AudioChannel.ItemsRewards: return 0.85f;
            case AudioChannel.Roulette: return 0.75f;
            case AudioChannel.Boss: return 0.90f;
            case AudioChannel.UI: return 0.85f;
            default: return 0.80f;
        }
    }

    public static void EnsureLoaded()
    {
        if (initialized) return;
        initialized = true;

        for (int i = 0; i < ChannelCount; i++)
        {
            AudioChannel ch = (AudioChannel)i;
            float savedVol = PlayerPrefs.GetFloat(VolKeyPrefix + ch, GetDefaultVolume(ch));
            volumes[i] = float.IsNaN(savedVol) ? GetDefaultVolume(ch) : Mathf.Clamp01(savedVol);
            muted[i] = PlayerPrefs.GetInt(MuteKeyPrefix + ch, 0) == 1;
        }
    }

    public static float GetVolume(AudioChannel channel)
    {
        EnsureLoaded();
        return volumes[(int)channel];
    }

    public static bool IsMuted(AudioChannel channel)
    {
        EnsureLoaded();
        return muted[(int)channel];
    }

    /// <summary>
    /// Trả về âm lượng hiệu lực của nhóm (0 nếu Master hoặc chính nhóm đó đang bị Mute).
    /// </summary>
    public static float GetEffectiveChannelVolume(AudioChannel channel)
    {
        EnsureLoaded();
        if (muted[(int)AudioChannel.Master] || muted[(int)channel])
            return 0f;
        return Mathf.Clamp01(volumes[(int)channel]);
    }

    public static void SetVolume(AudioChannel channel, float normalized01, bool saveImmediately = true)
    {
        EnsureLoaded();
        int idx = (int)channel;
        float clamped = Mathf.Clamp01(normalized01);
        if (Mathf.Approximately(volumes[idx], clamped)) return;

        volumes[idx] = clamped;
        if (saveImmediately)
        {
            PlayerPrefs.SetFloat(VolKeyPrefix + channel, clamped);
            PlayerPrefs.Save();
        }
        OnSettingsChanged?.Invoke();
    }

    public static void SetMuted(AudioChannel channel, bool isMute, bool saveImmediately = true)
    {
        EnsureLoaded();
        int idx = (int)channel;
        if (muted[idx] == isMute) return;

        muted[idx] = isMute;
        if (saveImmediately)
        {
            PlayerPrefs.SetInt(MuteKeyPrefix + channel, isMute ? 1 : 0);
            PlayerPrefs.Save();
        }
        OnSettingsChanged?.Invoke();
    }

    public static void ToggleMute(AudioChannel channel)
    {
        SetMuted(channel, !IsMuted(channel), true);
    }

    public static void SetAllMuted(bool isMute)
    {
        EnsureLoaded();
        for (int i = 0; i < ChannelCount; i++)
        {
            AudioChannel ch = (AudioChannel)i;
            muted[i] = isMute;
            PlayerPrefs.SetInt(MuteKeyPrefix + ch, isMute ? 1 : 0);
        }
        PlayerPrefs.Save();
        OnSettingsChanged?.Invoke();
    }

    public static void ResetToDefaults()
    {
        EnsureLoaded();
        for (int i = 0; i < ChannelCount; i++)
        {
            AudioChannel ch = (AudioChannel)i;
            volumes[i] = GetDefaultVolume(ch);
            muted[i] = false;
            PlayerPrefs.SetFloat(VolKeyPrefix + ch, volumes[i]);
            PlayerPrefs.SetInt(MuteKeyPrefix + ch, 0);
        }
        PlayerPrefs.Save();
        OnSettingsChanged?.Invoke();
    }
}