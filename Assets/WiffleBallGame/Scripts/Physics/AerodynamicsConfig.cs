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

        public static AerodynamicsConfig PrototypeDefault => new AerodynamicsConfig
        {
            BallRadius = 0.0365f,
            DragCoefficient = 0.62f,
            MagnusCoefficient = 1.15f,
            MaximumLiftCoefficient = 0.42f,
            PerforationCoefficient = 0.16f,
            TurbulenceCoefficient = 0.12f
        };
    }
}

