using System.Text;
using HillRacing.Camera;
using HillRacing.Environment;
using TMPro;
using UnityEngine;

namespace HillRacing.UI.Controls
{
    /// <summary>
    /// Optional development overlay displaying live camera composition, zoom, look-ahead,
    /// active background tiles, clouds, background vegetation, and terrain decorations.
    /// </summary>
    public sealed class CameraEnvironmentDebugOverlay : MonoBehaviour
    {
        [SerializeField] private TMP_Text telemetryText;
        [SerializeField] private GameplayCameraController cameraController;
        [SerializeField] private EnvironmentController environmentController;
        [SerializeField] [Range(0.05f, 0.5f)] private float refreshIntervalSeconds = 0.1f;

        private readonly StringBuilder builder = new StringBuilder(384);
        private float refreshTimer;

        public void SetTargets(GameplayCameraController camCtrl, EnvironmentController envCtrl)
        {
            cameraController = camCtrl;
            environmentController = envCtrl;
            refreshTimer = refreshIntervalSeconds;
        }

        private void Update()
        {
            if (telemetryText == null || cameraController == null)
            {
                return;
            }

            refreshTimer += Time.unscaledDeltaTime;
            if (refreshTimer < refreshIntervalSeconds)
            {
                return;
            }

            refreshTimer = 0f;
            RebuildTelemetry();
        }

        private void RebuildTelemetry()
        {
            Vector2 camPos = cameraController.CurrentPosition;
            Vector2 vp = cameraController.VehicleViewportPosition;

            builder.Clear();
            builder.Append("DEV CAM & ENV TELEMETRY\n");
            builder.Append("CamPos: (").Append(camPos.x.ToString("F1")).Append(", ").Append(camPos.y.ToString("F1")).Append(")\n");
            builder.Append("Zoom: ").Append(cameraController.CurrentOrthographicSize.ToString("F2"))
                .Append(" | LookAhead: ").Append(cameraController.CurrentLookAheadOffset.ToString("F2")).Append("\n");
            builder.Append("Dir: ").Append(cameraController.TravelDirection)
                .Append(" | AirCam: ").Append(cameraController.IsAirborneTracking ? "ON" : "OFF").Append("\n");
            builder.Append("VehVP: (").Append((vp.x * 100f).ToString("F0")).Append("%, ")
                .Append((vp.y * 100f).ToString("F0")).Append("%)\n");

            if (environmentController != null && environmentController.IsInitialized)
            {
                builder.Append("BgTiles: ").Append(environmentController.ActiveBackgroundTileCount)
                    .Append(" | Clouds: ").Append(environmentController.ActiveCloudCount).Append("\n");
                builder.Append("BgVeg: ").Append(environmentController.ActiveBackgroundVegetationCount)
                    .Append(" | TerDeco: ").Append(environmentController.ActiveTerrainDecorationCount);
            }

            telemetryText.text = builder.ToString();
        }
    }
}
