using UnityEngine;

namespace BackyardWiffle.Presentation
{
    public sealed class PrototypeBatterRig
    {
        private readonly Transform root;
        private readonly Transform armA;
        private readonly Transform armB;
        private readonly Transform handA;
        private readonly Transform handB;

        public PrototypeBatterRig()
        {
            Material jersey = PrototypeMaterial.Create(new Color(0.12f, 0.28f, 0.62f));
            Material pants = PrototypeMaterial.Create(new Color(0.82f, 0.84f, 0.78f));
            Material skin = PrototypeMaterial.Create(new Color(0.72f, 0.48f, 0.3f));

            root = new GameObject("Prototype Batter").transform;
            CreatePart("Batter Torso", PrimitiveType.Capsule, root, new Vector3(0f, 1.17f, 0f), new Vector3(0.42f, 0.46f, 0.3f), jersey);
            CreatePart("Batter Head", PrimitiveType.Sphere, root, new Vector3(0f, 1.82f, -0.02f), Vector3.one * 0.28f, skin);
            CreatePart("Batter Helmet", PrimitiveType.Sphere, root, new Vector3(0f, 1.91f, -0.02f), new Vector3(0.31f, 0.18f, 0.31f), jersey);
            CreatePart("Batter Front Leg", PrimitiveType.Cylinder, root, new Vector3(-0.16f, 0.48f, 0f), new Vector3(0.13f, 0.48f, 0.13f), pants);
            CreatePart("Batter Back Leg", PrimitiveType.Cylinder, root, new Vector3(0.16f, 0.48f, 0.04f), new Vector3(0.13f, 0.48f, 0.13f), pants);

            armA = CreatePart("Batter Lead Arm", PrimitiveType.Cylinder, root, Vector3.zero, Vector3.one, skin).transform;
            armB = CreatePart("Batter Rear Arm", PrimitiveType.Cylinder, root, Vector3.zero, Vector3.one, skin).transform;
            handA = CreatePart("Batter Lead Hand", PrimitiveType.Sphere, root, Vector3.zero, Vector3.one * 0.13f, skin).transform;
            handB = CreatePart("Batter Rear Hand", PrimitiveType.Sphere, root, Vector3.zero, Vector3.one * 0.13f, skin).transform;
        }

        public void UpdatePose(bool leftHanded, Vector3 batHandle)
        {
            float stanceX = leftHanded ? -0.92f : 0.92f;
            root.position = new Vector3(stanceX, 0f, 0.48f);

            Vector3 shoulderA = root.position + new Vector3(leftHanded ? 0.18f : -0.18f, 1.5f, -0.02f);
            Vector3 shoulderB = root.position + new Vector3(leftHanded ? -0.18f : 0.18f, 1.5f, 0.04f);
            Vector3 gripDirection = leftHanded ? Vector3.left : Vector3.right;
            Vector3 gripA = batHandle + gripDirection * 0.045f;
            Vector3 gripB = batHandle - gripDirection * 0.045f + Vector3.up * 0.035f;

            SetCylinderBetween(armA, shoulderA, gripA, 0.085f);
            SetCylinderBetween(armB, shoulderB, gripB, 0.085f);
            handA.position = gripA;
            handB.position = gripB;
        }

        private static GameObject CreatePart(
            string name,
            PrimitiveType primitive,
            Transform parent,
            Vector3 localPosition,
            Vector3 localScale,
            Material material)
        {
            GameObject part = GameObject.CreatePrimitive(primitive);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;
            part.GetComponent<Collider>().enabled = false;
            part.GetComponent<Renderer>().sharedMaterial = material;
            return part;
        }

        internal static void SetCylinderBetween(Transform cylinder, Vector3 start, Vector3 end, float radius)
        {
            Vector3 delta = end - start;
            cylinder.position = (start + end) * 0.5f;
            cylinder.rotation = Quaternion.FromToRotation(Vector3.up, delta.normalized);
            cylinder.localScale = new Vector3(radius, delta.magnitude * 0.5f, radius);
        }
    }

    public static class PrototypePlayerVisual
    {
        public static void CreatePitcher()
        {
            Material jersey = PrototypeMaterial.Create(new Color(0.72f, 0.16f, 0.12f));
            Material pants = PrototypeMaterial.Create(new Color(0.86f, 0.84f, 0.72f));
            Material skin = PrototypeMaterial.Create(new Color(0.66f, 0.42f, 0.25f));
            Transform root = new GameObject("Prototype Pitcher").transform;
            root.position = new Vector3(0f, 0f, -12.55f);

            CreatePart("Pitcher Torso", PrimitiveType.Capsule, root, new Vector3(0f, 1.18f, 0f), new Vector3(0.44f, 0.48f, 0.32f), jersey);
            CreatePart("Pitcher Head", PrimitiveType.Sphere, root, new Vector3(0f, 1.84f, 0f), Vector3.one * 0.28f, skin);
            CreatePart("Pitcher Cap", PrimitiveType.Sphere, root, new Vector3(0f, 1.94f, 0f), new Vector3(0.31f, 0.16f, 0.31f), jersey);
            CreatePart("Pitcher Plant Leg", PrimitiveType.Cylinder, root, new Vector3(-0.16f, 0.48f, 0f), new Vector3(0.13f, 0.48f, 0.13f), pants);
            Transform strideLeg = CreatePart("Pitcher Stride Leg", PrimitiveType.Cylinder, root, Vector3.zero, Vector3.one, pants).transform;
            PrototypeBatterRig.SetCylinderBetween(
                strideLeg,
                root.position + new Vector3(0.16f, 0.88f, 0f),
                root.position + new Vector3(0.42f, 0.08f, 0.55f),
                0.13f);

            Transform throwingArm = CreatePart("Pitcher Throwing Arm", PrimitiveType.Cylinder, root, Vector3.zero, Vector3.one, skin).transform;
            PrototypeBatterRig.SetCylinderBetween(
                throwingArm,
                root.position + new Vector3(0.24f, 1.5f, 0f),
                root.position + new Vector3(0.62f, 1.3f, 0.48f),
                0.085f);
        }

        private static GameObject CreatePart(
            string name,
            PrimitiveType primitive,
            Transform parent,
            Vector3 localPosition,
            Vector3 localScale,
            Material material)
        {
            GameObject part = GameObject.CreatePrimitive(primitive);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;
            part.GetComponent<Collider>().enabled = false;
            part.GetComponent<Renderer>().sharedMaterial = material;
            return part;
        }
    }
}
