using UnityEngine;

namespace BackyardWiffle.PitchLab
{
    public enum PitchKind
    {
        Curve,
        Riser,
        Drop,
        Knuckle
    }

    public readonly struct PitchDefinition
    {
        public PitchDefinition(string name, float speed, Vector3 spin, Vector3 aimOffset)
        {
            Name = name;
            Speed = speed;
            Spin = spin;
            AimOffset = aimOffset;
        }

        public string Name { get; }
        public float Speed { get; }
        public Vector3 Spin { get; }
        public Vector3 AimOffset { get; }

        public static PitchDefinition For(PitchKind kind)
        {
            switch (kind)
            {
                case PitchKind.Riser:
                    return new PitchDefinition("Riser", 24f, new Vector3(-95f, 0f, 0f), new Vector3(0f, -0.15f, 0f));
                case PitchKind.Drop:
                    return new PitchDefinition("Drop", 22f, new Vector3(105f, 0f, 0f), new Vector3(0f, 0.25f, 0f));
                case PitchKind.Knuckle:
                    return new PitchDefinition("Knuckle", 18f, new Vector3(1.5f, 0.8f, 0.4f), new Vector3(0f, 0.1f, 0f));
                default:
                    return new PitchDefinition("Curve", 23f, new Vector3(12f, -90f, 0f), new Vector3(-0.2f, 0f, 0f));
            }
        }
    }
}

