using System;
using UnityEngine;

namespace HillRacing.Physics
{
    public enum VehicleContactState
    {
        Airborne = 0,
        FrontOnly = 1,
        RearOnly = 2,
        AllGrounded = 3,
        PartiallyGrounded = 4
    }

    public sealed class VehicleGroundState : MonoBehaviour
    {
        [SerializeField] private WheelGroundSensor[] wheelSensors;

        public VehicleContactState ContactState { get; private set; } = VehicleContactState.Airborne;
        public bool IsFrontGrounded { get; private set; }
        public bool IsRearGrounded { get; private set; }
        public int GroundedWheelCount { get; private set; }
        public int TotalWheelCount => wheelSensors != null ? wheelSensors.Length : 0;
        public bool IsAnyWheelGrounded => GroundedWheelCount > 0;
        public bool AreAllWheelsGrounded => TotalWheelCount > 0 && GroundedWheelCount == TotalWheelCount;
        public bool IsAirborne => GroundedWheelCount == 0;
        public Vector2 AverageGroundNormal { get; private set; } = Vector2.up;

        public void ConfigureSensors(WheelGroundSensor[] sensors, LayerMask groundMask, float gracePeriod, float minNormalY)
        {
            wheelSensors = sensors;
            ApplySensorSettings(groundMask, gracePeriod, minNormalY);
        }

        public void ApplySensorSettings(LayerMask groundMask, float gracePeriod, float minNormalY)
        {
            if (wheelSensors == null)
            {
                return;
            }

            for (int i = 0; i < wheelSensors.Length; i++)
            {
                WheelGroundSensor sensor = wheelSensors[i];
                if (sensor != null)
                {
                    Rigidbody2D wheelRb = sensor.GetComponentInParent<Rigidbody2D>();
                    sensor.Configure(sensor.Role, wheelRb, groundMask, gracePeriod, minNormalY);
                }
            }
        }

        public void Evaluate(float fixedDeltaTime)
        {
            if (wheelSensors == null || wheelSensors.Length == 0)
            {
                ResetState();
                return;
            }

            int groundedCount = 0;
            bool front = false;
            bool rear = false;
            Vector2 normalSum = Vector2.zero;

            for (int i = 0; i < wheelSensors.Length; i++)
            {
                WheelGroundSensor sensor = wheelSensors[i];
                if (sensor == null)
                {
                    continue;
                }

                sensor.SampleContacts(fixedDeltaTime);

                if (sensor.IsGrounded)
                {
                    groundedCount++;
                    normalSum += sensor.GroundNormal;

                    if (sensor.Role == WheelRole.Front)
                    {
                        front = true;
                    }
                    else if (sensor.Role == WheelRole.Rear)
                    {
                        rear = true;
                    }
                }
            }

            GroundedWheelCount = groundedCount;
            IsFrontGrounded = front;
            IsRearGrounded = rear;
            AverageGroundNormal = groundedCount > 0 ? (normalSum / groundedCount).normalized : Vector2.up;
            ContactState = ClassifyContactState(groundedCount, wheelSensors.Length, front, rear);
        }

        public void ResetState()
        {
            if (wheelSensors != null)
            {
                for (int i = 0; i < wheelSensors.Length; i++)
                {
                    wheelSensors[i]?.ClearState();
                }
            }

            GroundedWheelCount = 0;
            IsFrontGrounded = false;
            IsRearGrounded = false;
            AverageGroundNormal = Vector2.up;
            ContactState = VehicleContactState.Airborne;
        }

        public static VehicleContactState ClassifyContactState(
            int groundedCount,
            int totalWheelCount,
            bool frontGrounded,
            bool rearGrounded)
        {
            if (groundedCount <= 0 || totalWheelCount <= 0)
            {
                return VehicleContactState.Airborne;
            }

            if (groundedCount >= totalWheelCount)
            {
                return VehicleContactState.AllGrounded;
            }

            if (frontGrounded && !rearGrounded)
            {
                return VehicleContactState.FrontOnly;
            }

            if (rearGrounded && !frontGrounded)
            {
                return VehicleContactState.RearOnly;
            }

            return VehicleContactState.PartiallyGrounded;
        }
    }
}
