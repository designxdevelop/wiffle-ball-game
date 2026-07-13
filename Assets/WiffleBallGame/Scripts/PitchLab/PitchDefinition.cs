using System;
using PlasticBallLab.Physics;
using UnityEngine;

namespace PlasticBallLab.PitchLab
{
    public enum PitchCategory
    {
        MlbInspired,
        PlasticOriginal
    }

    public enum PitchKind
    {
        FourSeamFastball,
        TwoSeamFastball,
        Sinker,
        Cutter,
        Sweeper,
        Slider,
        SubmarineSlider,
        Slurve,
        TwelveSixCurve,
        Changeup,
        CircleChange,
        Splitter,
        Knuckleball,
        PlasticRiser,
        PerforatedScrewball,
        GhostDrop,
        BackyardBoomerang,
        Corkscrew,
        DancingKnuckle
    }

    public readonly struct PitchDefinition
    {
        public static readonly PitchKind[] Catalog = (PitchKind[])Enum.GetValues(typeof(PitchKind));

        public PitchDefinition(
            string name,
            PitchCategory category,
            string description,
            float speed,
            Vector3 spin,
            Vector3 initialPerforationAxis,
            Vector3 releasePoint,
            string deliveryLabel,
            Color trailColor,
            AerodynamicsConfig aerodynamics)
        {
            Name = name;
            Category = category;
            Description = description;
            Speed = speed;
            Spin = spin;
            InitialPerforationAxis = initialPerforationAxis.normalized;
            ReleasePoint = releasePoint;
            DeliveryLabel = deliveryLabel;
            TrailColor = trailColor;
            Aerodynamics = aerodynamics;
        }

        public string Name { get; }
        public PitchCategory Category { get; }
        public string Description { get; }
        public float Speed { get; }
        public Vector3 Spin { get; }
        public Vector3 InitialPerforationAxis { get; }
        public Vector3 ReleasePoint { get; }
        public string DeliveryLabel { get; }
        public Color TrailColor { get; }
        public AerodynamicsConfig Aerodynamics { get; }

        public string CategoryLabel => Category == PitchCategory.MlbInspired
            ? "MLB-INSPIRED"
            : "PLASTIC-BALL ORIGINAL";

        public PitchDefinition WithPitcherHandedness(bool leftHanded)
        {
            if (!leftHanded) return this;

            AerodynamicsConfig mirroredAerodynamics = Aerodynamics;
            mirroredAerodynamics.WakeDirection = MirrorPolarVector(mirroredAerodynamics.WakeDirection);
            return new PitchDefinition(
                Name,
                Category,
                Description,
                Speed,
                MirrorAxialVector(Spin),
                MirrorPolarVector(InitialPerforationAxis),
                MirrorPolarVector(ReleasePoint),
                DeliveryLabel,
                TrailColor,
                mirroredAerodynamics);
        }

        private static Vector3 MirrorPolarVector(Vector3 value)
        {
            return new Vector3(-value.x, value.y, value.z);
        }

        private static Vector3 MirrorAxialVector(Vector3 value)
        {
            // Spin is an axial vector: reflecting a right-handed delivery across
            // the center line reverses its Y/Z components, not its X component.
            return new Vector3(value.x, -value.y, -value.z);
        }

        public static PitchDefinition For(PitchKind kind)
        {
            AerodynamicsConfig fastball = MlbFastballConfig();
            AerodynamicsConfig breaking = MlbBreakingConfig();
            AerodynamicsConfig offspeed = MlbOffspeedConfig();
            AerodynamicsConfig plastic = PlasticBallConfig();

            switch (kind)
            {
                case PitchKind.TwoSeamFastball:
                    return Create("2-Seam Fastball", PitchCategory.MlbInspired, "Arm-side run with modest sink.", 27f,
                        new Vector3(-70f, 26f, 45f), new Color(0.25f, 0.7f, 1f),
                        WithWake(fastball, 0.022f, new Vector3(1f, -0.35f, 0f)));
                case PitchKind.Sinker:
                    return Create("Sinker", PitchCategory.MlbInspired, "Heavy arm-side movement and late drop.", 26f,
                        new Vector3(42f, 24f, 70f), new Color(0.2f, 0.8f, 0.65f),
                        WithWake(breaking, 0.032f, new Vector3(0.8f, -1f, 0f)));
                case PitchKind.Cutter:
                    return Create("Cutter", PitchCategory.MlbInspired, "Fast with a short glove-side cut.", 27f,
                        new Vector3(-32f, -46f, 75f), new Color(0.65f, 0.8f, 1f),
                        WithWake(fastball, 0.018f, new Vector3(-1f, 0.1f, 0f)));
                case PitchKind.Sweeper:
                    return Create("Sweeper", PitchCategory.MlbInspired, "Wide glove-side horizontal break.", 24f,
                        new Vector3(4f, -96f, 78f), new Color(1f, 0.58f, 0.12f),
                        WithWake(breaking, 0.035f, new Vector3(-1f, 0.1f, 0f)));
                case PitchKind.Slider:
                    return Create("Slider", PitchCategory.MlbInspired, "Glove-side break with downward bite.", 25f,
                        new Vector3(36f, -68f, 92f), new Color(0.9f, 0.35f, 0.18f), breaking);
                case PitchKind.SubmarineSlider:
                    AerodynamicsConfig submarineSlider = breaking;
                    submarineSlider.MagnusCoefficient = 0.38f;
                    submarineSlider.MaximumLiftCoefficient = 0.2f;
                    return Create("Submarine Slider", PitchCategory.MlbInspired,
                        "Rogers-style low slot with glove-side sweep and unusually little drop.", 21.5f,
                        new Vector3(-60f, -85f, 42f), new Color(0.72f, 0.45f, 1f),
                        WithWake(submarineSlider, 0.03f, new Vector3(-1f, 0.2f, 0f)),
                        releasePoint: new Vector3(0.72f, 0.4f, -13.1f),
                        deliveryLabel: "SUBMARINE");
                case PitchKind.Slurve:
                    return Create("Slurve", PitchCategory.MlbInspired, "A slower diagonal slider-curve hybrid.", 23f,
                        new Vector3(70f, -64f, 38f), new Color(0.85f, 0.3f, 0.62f), breaking);
                case PitchKind.TwelveSixCurve:
                    return Create("12-6 Curve", PitchCategory.MlbInspired, "Primarily vertical, top-to-bottom break.", 22f,
                        new Vector3(108f, 0f, 0f), new Color(0.72f, 0.35f, 1f), breaking);
                case PitchKind.Changeup:
                    return Create("Changeup", PitchCategory.MlbInspired, "Fastball look with reduced speed and fade.", 20f,
                        new Vector3(-36f, 16f, 48f), new Color(0.95f, 0.82f, 0.2f),
                        WithWake(offspeed, 0.026f, new Vector3(0.9f, -0.55f, 0f)));
                case PitchKind.CircleChange:
                    return Create("Circle Change", PitchCategory.MlbInspired, "More arm-side fade than a standard change.", 19.5f,
                        new Vector3(-24f, 42f, 55f), new Color(0.85f, 0.92f, 0.28f),
                        WithWake(offspeed, 0.035f, new Vector3(1f, -0.45f, 0f)));
                case PitchKind.Splitter:
                    return Create("Splitter", PitchCategory.MlbInspired, "Low-spin fastball that falls late.", 21f,
                        new Vector3(38f, 3f, 52f), new Color(0.7f, 0.65f, 0.25f),
                        WithWake(offspeed, 0.022f, new Vector3(0.2f, -1f, 0f)));
                case PitchKind.Knuckleball:
                    AerodynamicsConfig knuckleball = offspeed;
                    knuckleball.MagnusCoefficient = 0.04f;
                    knuckleball.PerforationCoefficient = 0.025f;
                    knuckleball.TurbulenceCoefficient = 0.07f;
                    return Create("Knuckleball", PitchCategory.MlbInspired, "Minimal spin with an unstable flutter.", 18.5f,
                        new Vector3(1.1f, 0.6f, 0.3f), new Color(0.9f, 0.9f, 0.9f), knuckleball);
                case PitchKind.PlasticRiser:
                    return Create("Plastic Riser", PitchCategory.PlasticOriginal,
                        "Rogers-style submarine slot; backspin makes it climb from below.", 24f,
                        new Vector3(-118f, 0f, 18f), new Color(0.1f, 0.95f, 1f), plastic,
                        initialPerforationAxis: Vector3.up,
                        releasePoint: new Vector3(0.72f, 0.4f, -13.1f),
                        deliveryLabel: "SUBMARINE");
                case PitchKind.PerforatedScrewball:
                    return Create("Perforated Screwball", PitchCategory.PlasticOriginal, "Hard arm-side bend with downward action.", 22f,
                        new Vector3(34f, 112f, 15f), new Color(0.2f, 1f, 0.45f), plastic,
                        new Vector3(0.75f, -0.45f, 0.1f));
                case PitchKind.GhostDrop:
                    return Create("Ghost Drop", PitchCategory.PlasticOriginal, "Floats briefly, then disappears below the bat.", 20f,
                        new Vector3(145f, 0f, 20f), new Color(1f, 0.2f, 0.72f), plastic, Vector3.down);
                case PitchKind.BackyardBoomerang:
                    AerodynamicsConfig boomerang = plastic;
                    boomerang.MagnusCoefficient = 0.62f;
                    boomerang.MaximumLiftCoefficient = 0.34f;
                    return Create("Backyard Boomerang", PitchCategory.PlasticOriginal, "An intentionally absurd sweeping bend.", 19f,
                        new Vector3(0f, -155f, 12f), new Color(1f, 0.28f, 0.08f), boomerang, Vector3.left);
                case PitchKind.Corkscrew:
                    return Create("Corkscrew", PitchCategory.PlasticOriginal, "Climbs and bends on a diagonal axis.", 20f,
                        new Vector3(-82f, 86f, 34f), new Color(0.25f, 0.55f, 1f), plastic,
                        new Vector3(0.6f, 0.8f, 0.1f));
                case PitchKind.DancingKnuckle:
                    AerodynamicsConfig dancing = plastic;
                    dancing.DragCoefficient = 0.34f;
                    dancing.MagnusCoefficient = 0.03f;
                    dancing.PerforationCoefficient = 0.1f;
                    dancing.TurbulenceCoefficient = 0.22f;
                    return Create("Dancing Knuckle", PitchCategory.PlasticOriginal, "A slow, barely controlled side-to-side dance.", 18f,
                        new Vector3(1.3f, 0.8f, 0.5f), new Color(1f, 0.95f, 0.72f), dancing,
                        new Vector3(0.65f, 0.45f, 0.6f));
                default:
                    return Create("4-Seam Fastball", PitchCategory.MlbInspired, "High velocity with strong backspin carry.", 29f,
                        new Vector3(-108f, 0f, 0f), new Color(1f, 0.25f, 0.2f), fastball);
            }
        }

        private static PitchDefinition Create(
            string name,
            PitchCategory category,
            string description,
            float speed,
            Vector3 spin,
            Color color,
            AerodynamicsConfig aerodynamics,
            Vector3 initialPerforationAxis = default,
            Vector3 releasePoint = default,
            string deliveryLabel = "OVERHAND")
        {
            if (initialPerforationAxis.sqrMagnitude < 0.0001f)
            {
                initialPerforationAxis = Vector3.up;
            }

            if (releasePoint.sqrMagnitude < 0.0001f)
            {
                releasePoint = new Vector3(0f, 1.65f, -13.1f);
            }

            return new PitchDefinition(
                name,
                category,
                description,
                speed,
                spin,
                initialPerforationAxis,
                releasePoint,
                deliveryLabel,
                color,
                aerodynamics);
        }

        private static AerodynamicsConfig WithWake(
            AerodynamicsConfig config,
            float coefficient,
            Vector3 direction)
        {
            config.WakeCoefficient = coefficient;
            config.WakeDirection = direction;
            return config;
        }

        private static AerodynamicsConfig MlbFastballConfig()
        {
            AerodynamicsConfig config = AerodynamicsConfig.PrototypeDefault;
            config.DragCoefficient = 0.28f;
            config.MagnusCoefficient = 0.22f;
            config.MaximumLiftCoefficient = 0.13f;
            config.PerforationCoefficient = 0.002f;
            config.TurbulenceCoefficient = 0.002f;
            return config;
        }

        private static AerodynamicsConfig MlbBreakingConfig()
        {
            AerodynamicsConfig config = MlbFastballConfig();
            config.DragCoefficient = 0.33f;
            config.MagnusCoefficient = 0.32f;
            config.MaximumLiftCoefficient = 0.18f;
            return config;
        }

        private static AerodynamicsConfig MlbOffspeedConfig()
        {
            AerodynamicsConfig config = MlbBreakingConfig();
            config.DragCoefficient = 0.36f;
            config.MagnusCoefficient = 0.25f;
            config.TurbulenceCoefficient = 0.008f;
            return config;
        }

        private static AerodynamicsConfig PlasticBallConfig()
        {
            AerodynamicsConfig config = AerodynamicsConfig.PrototypeDefault;
            config.DragCoefficient = 0.36f;
            config.MagnusCoefficient = 0.5f;
            config.MaximumLiftCoefficient = 0.28f;
            config.PerforationCoefficient = 0.035f;
            config.TurbulenceCoefficient = 0.025f;
            config.OrientationDragVariation = 0.06f;
            return config;
        }
    }
}
