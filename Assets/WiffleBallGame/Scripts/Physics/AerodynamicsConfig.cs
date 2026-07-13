using System;
using UnityEngine;

namespace BackyardWiffle.Physics
{
    [Serializable]
    public struct AerodynamicsConfig
    {
        [Min(0.001f)] public float BallRadius;
        [Min(0f)] public float DragCoefficient;
        [Min(0f)] public float MagnusCoefficient;
        [Min(0f)] public float MaximumLiftCoefficient;
        [Min(0f)] public float PerforationCoefficient;
        [Min(0f)] public float TurbulenceCoefficient;
        [Min(0f)] public float OrientationDragVariation;
        [Min(0f)] public float WakeCoefficient;
        public Vector3 WakeDirection;

        public static AerodynamicsConfig PrototypeDefault => new AerodynamicsConfig
        {
            BallRadius = 0.0365f,
            DragCoefficient = 0.42f,
            MagnusCoefficient = 0.38f,
            MaximumLiftCoefficient = 0.2f,
            PerforationCoefficient = 0.015f,
            TurbulenceCoefficient = 0.015f,
            OrientationDragVariation = 0f,
            WakeCoefficient = 0f,
            WakeDirection = Vector3.zero
        };
    }
}
