using System;
using UnityEngine;

namespace HillRacing.Configuration
{
    public enum SoundEffectId
    {
        None = 0,
        CoinCollect = 1,
        FuelCollect = 2,
        EngineStart = 3,
        TireSkid = 4,
        SuspensionImpact = 5,
        LandingImpact = 6,
        Crash = 7,
        ButtonPress = 8,
        UpgradePurchase = 9,
        VehicleUnlock = 10,
        StageUnlock = 11,
        NewRecord = 12,
        GameOver = 13,
        ErrorBuzz = 14,
        LowFuelWarning = 15,
        StuntBonus = 16
    }

    [Serializable]
    public struct MusicTrackEntry
    {
        public string trackId;
        public AudioClip clip;
        [Range(0f, 1f)] public float volumeScale;
    }

    [Serializable]
    public struct SoundEffectEntry
    {
        public SoundEffectId id;
        public AudioClip clip;
        [Range(0f, 1f)] public float volumeScale;
        [Range(0f, 0.25f)] public float pitchVariance;
    }

    [CreateAssetMenu(fileName = "AudioConfig_Default", menuName = "Hill Racing/Audio/Audio Config")]
    public sealed class AudioConfig : ScriptableObject
    {
        [Header("Volume Defaults")]
        [SerializeField] [Range(0f, 1f)] private float defaultMusicVolume = 0.65f;
        [SerializeField] [Range(0f, 1f)] private float defaultSfxVolume = 0.85f;
        [SerializeField] [Range(4, 24)] private int sfxVoicePoolSize = 10;

        [Header("Engine Loops")]
        [SerializeField] private AudioClip combustionEngineLoop;
        [SerializeField] private AudioClip electricEngineLoop;
        [SerializeField] [Range(0f, 1f)] private float engineVolumeScale = 0.42f;

        [Header("Music Tracks")]
        [SerializeField] private MusicTrackEntry[] musicTracks;

        [Header("Sound Effects")]
        [SerializeField] private SoundEffectEntry[] soundEffects;

        public float DefaultMusicVolume => defaultMusicVolume;
        public float DefaultSfxVolume => defaultSfxVolume;
        public int SfxVoicePoolSize => sfxVoicePoolSize;
        public AudioClip CombustionEngineLoop => combustionEngineLoop;
        public AudioClip ElectricEngineLoop => electricEngineLoop;
        public float EngineVolumeScale => engineVolumeScale;
        public MusicTrackEntry[] MusicTracks => musicTracks;
        public SoundEffectEntry[] SoundEffects => soundEffects;

        public bool TryGetMusicTrack(string trackId, out MusicTrackEntry entry)
        {
            if (musicTracks != null && !string.IsNullOrEmpty(trackId))
            {
                for (int i = 0; i < musicTracks.Length; i++)
                {
                    if (string.Equals(musicTracks[i].trackId, trackId, StringComparison.OrdinalIgnoreCase))
                    {
                        entry = musicTracks[i];
                        return entry.clip != null;
                    }
                }
            }

            entry = default;
            return false;
        }

        public bool TryGetSoundEffect(SoundEffectId id, out SoundEffectEntry entry)
        {
            if (soundEffects != null && id != SoundEffectId.None)
            {
                for (int i = 0; i < soundEffects.Length; i++)
                {
                    if (soundEffects[i].id == id)
                    {
                        entry = soundEffects[i];
                        return entry.clip != null;
                    }
                }
            }

            entry = default;
            return false;
        }

        public bool Validate(out string errorMessage)
        {
            if (sfxVoicePoolSize < 2 || sfxVoicePoolSize > 32)
            {
                errorMessage = "SfxVoicePoolSize must be between 2 and 32.";
                return false;
            }

            errorMessage = string.Empty;
            return true;
        }

        public static AudioConfig CreateRuntimeInstance()
        {
            return CreateInstance<AudioConfig>();
        }
    }
}
