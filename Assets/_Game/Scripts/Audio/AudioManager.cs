using HillRacing.Configuration;
using HillRacing.SaveSystem;
using UnityEngine;

namespace HillRacing.Audio
{
    public sealed class AudioManager : MonoBehaviour
    {
        [SerializeField] private AudioConfig audioConfig;

        private AudioSource musicSource;
        private SoundEffectPlayer sfxPlayer;
        private float musicVolume = 0.65f;
        private float sfxVolume = 0.85f;
        private float activeTrackScale = 1f;
        private string currentMusicTrackId = string.Empty;
        private bool isGameplayPaused;
        private bool isInitialized;

        public AudioConfig Config => audioConfig;
        public float MusicVolume => musicVolume;
        public float SfxVolume => sfxVolume;
        public string CurrentMusicTrackId => currentMusicTrackId;
        public bool IsGameplayPaused => isGameplayPaused;
        public bool IsInitialized => isInitialized;

        public void Initialize(AudioConfig config, PlayerSettingsSaveData settings = null)
        {
            if (config != null)
            {
                audioConfig = config;
            }

            if (musicSource == null)
            {
                GameObject musicGo = new GameObject("MusicVoice");
                musicGo.transform.SetParent(transform, false);
                musicSource = musicGo.AddComponent<AudioSource>();
                musicSource.playOnAwake = false;
                musicSource.loop = true;
                musicSource.spatialBlend = 0f;
            }

            if (sfxPlayer == null)
            {
                int poolSize = audioConfig != null ? audioConfig.SfxVoicePoolSize : 10;
                sfxPlayer = new SoundEffectPlayer(transform, poolSize);
            }

            musicVolume = settings != null
                ? Mathf.Clamp01(settings.musicVolume)
                : (audioConfig != null ? audioConfig.DefaultMusicVolume : 0.65f);
            sfxVolume = settings != null
                ? Mathf.Clamp01(settings.sfxVolume)
                : (audioConfig != null ? audioConfig.DefaultSfxVolume : 0.85f);

            ApplyMusicVolume();
            isInitialized = true;
        }

        public void SetMusicVolume(float volume01)
        {
            musicVolume = Mathf.Clamp01(volume01);
            ApplyMusicVolume();
        }

        public void SetSfxVolume(float volume01)
        {
            sfxVolume = Mathf.Clamp01(volume01);
        }

        public void PlayMusic(string trackId, bool restartIfSame = false)
        {
            if (!isInitialized)
            {
                Initialize(audioConfig);
            }

            if (audioConfig == null || musicSource == null || string.IsNullOrWhiteSpace(trackId))
            {
                return;
            }

            if (!restartIfSame &&
                string.Equals(currentMusicTrackId, trackId, System.StringComparison.OrdinalIgnoreCase) &&
                musicSource.isPlaying)
            {
                return;
            }

            if (!audioConfig.TryGetMusicTrack(trackId, out MusicTrackEntry entry) || entry.clip == null)
            {
                return;
            }

            currentMusicTrackId = trackId;
            activeTrackScale = entry.volumeScale > 0f ? entry.volumeScale : 1f;
            musicSource.clip = entry.clip;
            ApplyMusicVolume();
            musicSource.Play();
        }

        public void StopMusic()
        {
            currentMusicTrackId = string.Empty;
            if (musicSource != null)
            {
                musicSource.Stop();
            }
        }

        public void PlaySfx(SoundEffectId id, float volumeMultiplier = 1f)
        {
            if (!isInitialized)
            {
                Initialize(audioConfig);
            }

            if (audioConfig == null || sfxPlayer == null || id == SoundEffectId.None)
            {
                return;
            }

            if (!audioConfig.TryGetSoundEffect(id, out SoundEffectEntry entry) || entry.clip == null)
            {
                return;
            }

            float finalVol = sfxVolume * (entry.volumeScale > 0f ? entry.volumeScale : 1f) * Mathf.Clamp01(volumeMultiplier);
            float pitch = 1f;
            if (entry.pitchVariance > 0.001f)
            {
                pitch = 1f + UnityEngine.Random.Range(-entry.pitchVariance, entry.pitchVariance);
            }

            sfxPlayer.Play(entry.clip, finalVol, pitch);
        }

        public void SetGameplayPaused(bool paused)
        {
            isGameplayPaused = paused;
            sfxPlayer?.SetPaused(paused);
            ApplyMusicVolume();
        }

        private void ApplyMusicVolume()
        {
            if (musicSource == null)
            {
                return;
            }

            float pauseDuck = isGameplayPaused ? 0.35f : 1f;
            musicSource.volume = Mathf.Clamp01(musicVolume * activeTrackScale * pauseDuck);
        }
    }
}
