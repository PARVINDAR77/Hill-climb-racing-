using HillRacing.Configuration;
using UnityEngine;

namespace HillRacing.Audio
{
    public sealed class SoundEffectPlayer
    {
        private readonly AudioSource[] voices;
        private int nextVoiceIndex;

        public SoundEffectPlayer(Transform hostParent, int poolSize)
        {
            int count = Mathf.Clamp(poolSize, 2, 24);
            voices = new AudioSource[count];
            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject($"SfxVoice_{i}");
                go.transform.SetParent(hostParent, false);
                AudioSource src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f;
                voices[i] = src;
            }
        }

        public void Play(AudioClip clip, float volume, float pitch = 1f)
        {
            if (clip == null || voices == null || voices.Length == 0 || volume <= 0.001f)
            {
                return;
            }

            AudioSource selected = AcquireVoice();
            if (selected == null)
            {
                return;
            }

            selected.pitch = Mathf.Clamp(pitch, 0.5f, 2.0f);
            selected.volume = Mathf.Clamp01(volume);
            selected.clip = clip;
            selected.Play();
        }

        public void StopAll()
        {
            if (voices == null)
            {
                return;
            }

            for (int i = 0; i < voices.Length; i++)
            {
                if (voices[i] != null && voices[i].isPlaying)
                {
                    voices[i].Stop();
                }
            }
        }

        public void SetPaused(bool paused)
        {
            if (voices == null)
            {
                return;
            }

            for (int i = 0; i < voices.Length; i++)
            {
                if (voices[i] == null)
                {
                    continue;
                }

                if (paused)
                {
                    voices[i].Pause();
                }
                else
                {
                    voices[i].UnPause();
                }
            }
        }

        private AudioSource AcquireVoice()
        {
            for (int i = 0; i < voices.Length; i++)
            {
                int idx = (nextVoiceIndex + i) % voices.Length;
                if (voices[idx] != null && !voices[idx].isPlaying)
                {
                    nextVoiceIndex = (idx + 1) % voices.Length;
                    return voices[idx];
                }
            }

            AudioSource fallback = voices[nextVoiceIndex];
            nextVoiceIndex = (nextVoiceIndex + 1) % voices.Length;
            return fallback;
        }
    }
}
