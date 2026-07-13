using UnityEngine;
using UnityEngine.Rendering;

namespace PlasticBallLab.Presentation
{
    public static class BackyardEnvironment
    {
        private static readonly Color Grass = new Color(0.19f, 0.38f, 0.16f);
        private static readonly Color GrassLight = new Color(0.27f, 0.47f, 0.21f);
        private static readonly Color Dirt = new Color(0.52f, 0.31f, 0.16f);
        private static readonly Color Chalk = new Color(0.9f, 0.86f, 0.72f);
        private static readonly Color Wood = new Color(0.34f, 0.2f, 0.11f);
        private static readonly Color Fence = new Color(0.28f, 0.3f, 0.25f);

        public static Transform Create()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.52f, 0.65f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.32f, 0.4f, 0.33f);
            RenderSettings.ambientGroundColor = new Color(0.13f, 0.16f, 0.12f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.57f, 0.72f, 0.79f);
            RenderSettings.fogStartDistance = 32f;
            RenderSettings.fogEndDistance = 94f;
            Material sky = PrototypeMaterial.CreateSky();
            if (sky != null) RenderSettings.skybox = sky;

            CreateSun();
            CreateGround();
            CreateHomePlateArea();
            CreateMound();
            CreateBackstop();
            CreateFenceAndDepth();
            CreateStrikeZone();
            return CreateAimReticle();
        }

        private static void CreateSun()
        {
            GameObject sun = new GameObject("Late Afternoon Sun");
            Light light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.83f, 0.63f);
            light.intensity = 1.35f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.58f;
            light.shadowBias = 0.04f;
            light.shadowNormalBias = 0.35f;
            sun.transform.rotation = Quaternion.Euler(47f, -34f, 0f);
        }

        private static void CreateGround()
        {
            GameObject lawn = Primitive("Backyard Lawn", PrimitiveType.Plane, new Vector3(0f, -0.035f, 8f), new Vector3(9f, 1f, 12f), Grass);
            lawn.GetComponent<Renderer>().sharedMaterial = PrototypeMaterial.CreateSurface(
                new Color(0.105f, 0.285f, 0.085f),
                new Color(0.19f, 0.39f, 0.12f),
                0.42f,
                0f);
            lawn.GetComponent<Renderer>().receiveShadows = true;

            GameObject infield = Primitive("Worn Infield", PrimitiveType.Cylinder, new Vector3(0f, -0.005f, -4.8f), new Vector3(7.2f, 0.018f, 12f), Dirt);
            infield.GetComponent<Renderer>().sharedMaterial = PrototypeMaterial.CreateSurface(
                new Color(0.34f, 0.16f, 0.075f),
                new Color(0.52f, 0.27f, 0.11f),
                0.8f,
                1f);
            DisableCollider(infield);

            // A green lane keeps the field reading as a backyard rather than a formal diamond.
            GameObject lane = Primitive("Grass Lane", PrimitiveType.Cube, new Vector3(0f, 0.012f, -6.1f), new Vector3(3.35f, 0.018f, 12.8f), GrassLight);
            lane.GetComponent<Renderer>().sharedMaterial = PrototypeMaterial.CreateSurface(
                new Color(0.15f, 0.34f, 0.1f),
                new Color(0.22f, 0.42f, 0.14f),
                0.55f,
                0f);
        }

        private static void CreateHomePlateArea()
        {
            Primitive("Plate Dirt", PrimitiveType.Cylinder, new Vector3(0f, 0.015f, 0.35f), new Vector3(2.35f, 0.025f, 2.2f), new Color(0.48f, 0.29f, 0.16f));
            CreatePlate();
            CreateChalkLine("Left Batter Box Front", new Vector3(0.92f, 0.048f, -0.32f), new Vector3(0.035f, 0.018f, 1.85f));
            CreateChalkLine("Left Batter Box Back", new Vector3(1.56f, 0.048f, -0.32f), new Vector3(0.035f, 0.018f, 1.85f));
            CreateChalkLine("Right Batter Box Front", new Vector3(-0.92f, 0.048f, -0.32f), new Vector3(0.035f, 0.018f, 1.85f));
            CreateChalkLine("Right Batter Box Back", new Vector3(-1.56f, 0.048f, -0.32f), new Vector3(0.035f, 0.018f, 1.85f));
        }

        private static void CreatePlate()
        {
            GameObject plate = new GameObject("Home Plate");
            Mesh mesh = new Mesh { name = "Procedural Home Plate" };
            mesh.vertices = new[]
            {
                new Vector3(-0.37f, 0f, -0.25f), new Vector3(0.37f, 0f, -0.25f),
                new Vector3(0.37f, 0f, 0.12f), new Vector3(0f, 0f, 0.38f), new Vector3(-0.37f, 0f, 0.12f)
            };
            mesh.triangles = new[] { 0, 2, 1, 0, 4, 2, 4, 3, 2 };
            mesh.RecalculateNormals();
            plate.AddComponent<MeshFilter>().sharedMesh = mesh;
            plate.AddComponent<MeshRenderer>().sharedMaterial = PrototypeMaterial.Create(new Color(0.92f, 0.9f, 0.79f), 0.18f);
            plate.transform.position = new Vector3(0f, 0.055f, 0.05f);
        }

        private static void CreateMound()
        {
            Primitive("Pitching Mound", PrimitiveType.Cylinder, new Vector3(0f, 0.035f, -12.5f), new Vector3(1.7f, 0.09f, 1.45f), new Color(0.46f, 0.28f, 0.15f));
            Primitive("Pitching Rubber", PrimitiveType.Cube, new Vector3(0f, 0.14f, -12.55f), new Vector3(0.58f, 0.045f, 0.15f), Chalk);
        }

        private static void CreateBackstop()
        {
            Transform root = new GameObject("Backstop").transform;
            CreatePole(root, new Vector3(-3.3f, 2.15f, 4.8f), new Vector3(0.09f, 4.3f, 0.09f));
            CreatePole(root, new Vector3(3.3f, 2.15f, 4.8f), new Vector3(0.09f, 4.3f, 0.09f));
            CreatePole(root, new Vector3(0f, 4.22f, 4.8f), new Vector3(6.7f, 0.09f, 0.09f));
            for (int vertical = -6; vertical <= 6; vertical++)
                CreateWire(root, new Vector3(vertical * 0.5f, 2.15f, 4.82f), new Vector3(0.014f, 4.05f, 0.014f));
            for (int horizontal = 0; horizontal <= 8; horizontal++)
                CreateWire(root, new Vector3(0f, 0.18f + horizontal * 0.48f, 4.82f), new Vector3(6.35f, 0.014f, 0.014f));

            CreatePole(root, new Vector3(-4.7f, 1.7f, 6.25f), new Vector3(0.09f, 3.4f, 0.09f));
            CreatePole(root, new Vector3(4.7f, 1.7f, 6.25f), new Vector3(0.09f, 3.4f, 0.09f));
            CreateDiagonalSupport(root, new Vector3(-3.3f, 3.85f, 4.8f), new Vector3(-4.7f, 3.25f, 6.25f));
            CreateDiagonalSupport(root, new Vector3(3.3f, 3.85f, 4.8f), new Vector3(4.7f, 3.25f, 6.25f));

            // A small equipment corner gives the pitcher view a grounded backyard scale reference.
            Primitive("Backstop Bench", PrimitiveType.Cube, new Vector3(4.75f, 0.45f, 5.85f), new Vector3(2.35f, 0.14f, 0.52f), new Color(0.44f, 0.25f, 0.11f));
            Primitive("Backstop Cooler", PrimitiveType.Cube, new Vector3(-4.4f, 0.36f, 5.75f), new Vector3(0.82f, 0.68f, 0.72f), new Color(0.05f, 0.24f, 0.46f));
            Primitive("Backstop Cooler Lid", PrimitiveType.Cube, new Vector3(-4.4f, 0.75f, 5.75f), new Vector3(0.88f, 0.12f, 0.76f), Chalk);
        }

        private static void CreateFenceAndDepth()
        {
            GameObject prefab = Resources.Load<GameObject>("Models/BackyardScenery");
            if (prefab == null)
            {
                Debug.LogError("Missing Blender scenery resource: Models/BackyardScenery");
                return;
            }

            GameObject scenery = Object.Instantiate(prefab);
            scenery.name = "Authored Backyard Scenery";
            scenery.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            scenery.transform.localScale = Vector3.one;
            ApplySceneryMaterials(scenery.transform);
        }

        private static void ApplySceneryMaterials(Transform root)
        {
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                for (int index = 0; index < materials.Length; index++)
                {
                    string name = materials[index] != null ? materials[index].name : string.Empty;
                    materials[index] = SceneryMaterial(name);
                }
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }
        }

        private static Material SceneryMaterial(string name)
        {
            if (name.Contains("Sunlit Cedar")) return PrototypeMaterial.Create(new Color(0.5f, 0.29f, 0.13f), 0.08f);
            if (name.Contains("Weathered Cedar")) return PrototypeMaterial.Create(new Color(0.32f, 0.17f, 0.07f), 0.05f);
            if (name.Contains("Tree Bark")) return PrototypeMaterial.Create(new Color(0.15f, 0.072f, 0.028f), 0.04f);
            if (name.Contains("Deep Leaves")) return PrototypeMaterial.Create(new Color(0.035f, 0.14f, 0.045f), 0.03f);
            if (name.Contains("Sunlit Leaves")) return PrototypeMaterial.Create(new Color(0.16f, 0.38f, 0.09f), 0.04f);
            if (name.Contains("Summer Leaves")) return PrototypeMaterial.Create(new Color(0.07f, 0.25f, 0.065f), 0.03f);
            if (name.Contains("Hedge")) return PrototypeMaterial.Create(new Color(0.045f, 0.2f, 0.055f), 0.03f);
            if (name.Contains("Faded Red")) return PrototypeMaterial.Create(new Color(0.48f, 0.15f, 0.07f), 0.08f);
            if (name.Contains("Warm Trim")) return PrototypeMaterial.Create(new Color(0.82f, 0.75f, 0.57f), 0.13f);
            if (name.Contains("Charcoal")) return PrototypeMaterial.Create(new Color(0.08f, 0.095f, 0.095f), 0.05f);
            if (name.Contains("Neighbor House")) return PrototypeMaterial.Create(new Color(0.5f, 0.47f, 0.35f), 0.09f);
            if (name.Contains("Window")) return PrototypeMaterial.Create(new Color(0.055f, 0.2f, 0.28f), 0.46f);
            if (name.Contains("Dark Yard Metal")) return PrototypeMaterial.Create(new Color(0.065f, 0.075f, 0.07f), 0.4f);
            if (name.Contains("Cooler Blue")) return PrototypeMaterial.Create(new Color(0.04f, 0.22f, 0.46f), 0.28f);
            if (name.Contains("Cooler Lid")) return PrototypeMaterial.Create(new Color(0.8f, 0.81f, 0.7f), 0.2f);
            if (name.Contains("Terracotta")) return PrototypeMaterial.Create(new Color(0.55f, 0.22f, 0.08f), 0.08f);
            if (name.Contains("Yellow Flowers")) return PrototypeMaterial.Create(new Color(0.95f, 0.55f, 0.04f), 0.18f);
            return PrototypeMaterial.Create(new Color(0.28f, 0.3f, 0.25f), 0.1f);
        }

        private static void CreateDiagonalSupport(Transform parent, Vector3 start, Vector3 end)
        {
            Vector3 delta = end - start;
            GameObject support = CreatePart("Backstop Brace", PrimitiveType.Cylinder, parent, (start + end) * 0.5f, new Vector3(0.075f, delta.magnitude * 0.5f, 0.075f), PrototypeMaterial.Create(Fence, 0.45f));
            support.transform.rotation = Quaternion.FromToRotation(Vector3.up, delta.normalized);
        }

        private static void CreateStrikeZone()
        {
            Transform zone = new GameObject("Strike Zone").transform;
            Material zoneMaterial = PrototypeMaterial.Create(new Color(0.91f, 0.73f, 0.18f), 0.3f);
            CreatePart("Zone Left", PrimitiveType.Cylinder, zone, new Vector3(-0.43f, 1.05f, 0.15f), new Vector3(0.018f, 0.45f, 0.018f), zoneMaterial);
            CreatePart("Zone Right", PrimitiveType.Cylinder, zone, new Vector3(0.43f, 1.05f, 0.15f), new Vector3(0.018f, 0.45f, 0.018f), zoneMaterial);
            GameObject top = CreatePart("Zone Top", PrimitiveType.Cylinder, zone, new Vector3(0f, 1.5f, 0.15f), new Vector3(0.018f, 0.43f, 0.018f), zoneMaterial);
            top.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            GameObject bottom = CreatePart("Zone Bottom", PrimitiveType.Cylinder, zone, new Vector3(0f, 0.6f, 0.15f), new Vector3(0.018f, 0.43f, 0.018f), zoneMaterial);
            bottom.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        }

        private static Transform CreateAimReticle()
        {
            Transform reticle = new GameObject("Aim Reticle").transform;
            reticle.position = new Vector3(0f, 1.05f, 0.08f);
            Material material = PrototypeMaterial.Create(new Color(0.25f, 0.95f, 0.8f), 0.35f);
            GameObject horizontal = CreatePart("Aim Horizontal", PrimitiveType.Cylinder, reticle, Vector3.zero, new Vector3(0.015f, 0.13f, 0.015f), material);
            horizontal.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            CreatePart("Aim Vertical", PrimitiveType.Cylinder, reticle, Vector3.zero, new Vector3(0.015f, 0.13f, 0.015f), material);
            return reticle;
        }

        private static void CreatePole(Transform parent, Vector3 position, Vector3 scale) =>
            CreatePart("Backstop Post", PrimitiveType.Cube, parent, position, scale, PrototypeMaterial.Create(Fence, 0.45f));

        private static void CreateWire(Transform parent, Vector3 position, Vector3 scale) =>
            CreatePart("Backstop Wire", PrimitiveType.Cube, parent, position, scale, PrototypeMaterial.Create(new Color(0.42f, 0.45f, 0.4f), 0.55f));

        private static void CreateChalkLine(string name, Vector3 position, Vector3 scale) =>
            DisableCollider(Primitive(name, PrimitiveType.Cube, position, scale, Chalk));

        private static GameObject Primitive(string name, PrimitiveType primitive, Vector3 position, Vector3 scale, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(primitive);
            part.name = name;
            part.transform.position = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = PrototypeMaterial.Create(color);
            DisableCollider(part);
            return part;
        }

        private static GameObject CreatePart(string name, PrimitiveType primitive, Transform parent, Vector3 position, Vector3 scale, Color color) =>
            CreatePart(name, primitive, parent, position, scale, PrototypeMaterial.Create(color));

        private static GameObject CreatePart(string name, PrimitiveType primitive, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(primitive);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.position = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
            DisableCollider(part);
            return part;
        }

        private static void DisableCollider(GameObject part)
        {
            Collider collider = part.GetComponent<Collider>();
            if (collider != null) collider.enabled = false;
        }
    }
}
