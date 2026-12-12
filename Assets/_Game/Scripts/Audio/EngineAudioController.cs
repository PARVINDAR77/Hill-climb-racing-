using HillRacing.Configuration;
using HillRacing.Core;
using HillRacing.Vehicles;
using UnityEngine;

namespace HillRacing.Audio
{
    public sealed class EngineAudioController : MonoBehaviour
    {
        [SerializeField] private AudioSource engineSource;
        [SerializeField] [Range(2f, 20f)] private float pitchSmoothSpeed = 9f;
        [SerializeField] [Range(2f, 20f)] private float volumeSmoothSpeed = 10f;

        private VehicleController targetVehicle;
        private AudioConfig audioConfig;
        private float currentPitch = 0.85f;
        private float currentVolume;
        private float skidCooldown;
        private bool isMutedOrPaused;
        private bool isEngineStalled;

        public float CurrentPitch => currentPitch;
        public float CurrentVolume => currentVolume;
        public bool IsEngineStalled => isEngineStalled;

        public void BindVehicle(VehicleController vehicle, AudioConfig config = null)
        {
            targetVehicle = vehicle;
            audioConfig = config ?? (AppServices.Audio != null ? AppServices.Audio.Config : null);

            if (engineSource == null)
            {
                engineSource = GetComponent<AudioSource>();
                if (engineSource == null)
                {
                    engineSource = gameObject.AddComponent<AudioSource>();
                }
            }

            engineSource.loop = true;
            engineSource.playOnAwake = false;
            engineSource.spatialBlend = 0f;

            if (audioConfig != null && targetVehicle != null && targetVehicle.Config != null)
            {
                AudioClip clip = targetVehicle.Config.IsElectricEngine && audioConfig.ElectricEngineLoop != null
                    ? audioConfig.ElectricEngineLoop
                    : audioConfig.CombustionEngineLoop;

                if (clip != null)
                {
                    engineSource.clip = clip;
                    if (!engineSource.isPlaying)
                    {
                        engineSource.Play();
                    }
                }
            }

            currentPitch = targetVehicle != null && targetVehicle.Config != null ? targetVehicle.Config.EnginePitchBase : 0.85f;
            currentVolume = 0f;
            skidCooldown = 0f;
            isEngineStalled = false;
            engineSource.pitch = currentPitch;
            engineSource.volume = 0f;
        }

        public void SetEngineStalled(bool stalled)
        {
            isEngineStalled = stalled;
        }

        public void SetMutedOrPaused(bool muted)
        {
            isMutedOrPaused = muted;
            if (engineSource != null)
            {
                if (muted)
                {
                    engineSource.Pause();
                }
                else if (engineSource.clip != null && !engineSource.isPlaying)
                {
                    engineSource.UnPause();
                    if (!engineSource.isPlaying)
                    {
                        engineSource.Play();
                    }
                }
            }
        }

        private void Update()
        {
            if (engineSource == null || engineSource.clip == null || targetVehicle == null || targetVehicle.Config == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (isMutedOrPaused || dt <= 0f)
            {
                return;
            }

            VehicleConfig cfg = targetVehicle.Config;
            float maxForward = targetVehicle.RuntimeStats.MaxForwardSpeed > 0.5f
                ? targetVehicle.RuntimeStats.MaxForwardSpeed
                : cfg.MaxForwardSpeed;
            float speedNorm = Mathf.Clamp01(Mathf.Abs(targetVehicle.ForwardSpeed) / Mathf.Max(1f, maxForward));
            bool stalled = isEngineStalled || !targetVehicle.HasFuel;
            float throttle = stalled ? 0f : targetVehicle.CurrentInput.Throttle;
            float brake = targetVehicle.CurrentInput.Brake;
            bool airborne = targetVehicle.GroundState != null && targetVehicle.GroundState.IsAirborne;

            float loadFactor = stalled
                ? 0f
                : Mathf.Clamp01((speedNorm * 0.60f) + (throttle * 0.42f) + (airborne && throttle > 0.1f ? 0.18f : 0f));
            if (!stalled && brake > 0.1f && throttle < 0.1f)
            {
                loadFactor = Mathf.Max(loadFactor * 0.65f, 0.15f);
            }

            float targetPitch = stalled
                ? Mathf.Max(0.45f, cfg.EnginePitchBase * 0.65f)
                : Mathf.Lerp(cfg.EnginePitchBase, cfg.EnginePitchMax, loadFactor);
            float sfxMaster = AppServices.Audio != null ? AppServices.Audio.SfxVolume : 0.85f;
            float baseScale = audioConfig != null ? audioConfig.EngineVolumeScale : 0.42f;
            float targetVol = stalled
                ? 0f
                : sfxMaster * baseScale * Mathf.Lerp(0.38f, 1.0f, Mathf.Max(throttle, speedNorm * 0.7f));

            currentPitch = Mathf.Lerp(currentPitch, targetPitch, Mathf.Clamp01(pitchSmoothSpeed * dt));
            currentVolume = Mathf.Lerp(currentVolume, targetVol, Mathf.Clamp01(volumeSmoothSpeed * dt));

            engineSource.pitch = currentPitch;
            engineSource.volume = currentVolume;

            // Cooldown-gated tire skid audio during hard grounded braking at speed.
            if (skidCooldown > 0f)
            {
                skidCooldown -= dt;
            }
            else if (!airborne && brake > 0.35f && targetVehicle.ForwardSpeed > 4.5f)
            {
                skidCooldown = 0.55f;
                float skidIntensity = Mathf.Clamp01(targetVehicle.ForwardSpeed / Mathf.Max(4.5f, maxForward));
                AppServices.Audio?.PlaySfx(SoundEffectId.TireSkid, 0.45f * skidIntensity);
            }
        }
    }
}
