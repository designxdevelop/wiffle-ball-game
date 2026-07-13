using PlasticBallLab.GameRules;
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
            CreateContinuousFieldBoundary();
            CreateRightFieldPool();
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
            // Camera-follow reprojection made realtime cascaded shadows crawl
            // across the field. The prototype reads more cleanly with stable
            // ambient/directional lighting until authored baked lighting exists.
            light.shadows = LightShadows.None;
            light.shadowStrength = 0f;
            light.shadowBias = 0.08f;
            light.shadowNormalBias = 0.62f;
            sun.transform.rotation = Quaternion.Euler(58f, -34f, 0f);
        }

        private static void CreateGround()
        {
            GameObject lawn = Primitive("Backyard Lawn", PrimitiveType.Plane, new Vector3(0f, -0.035f, 8f), new Vector3(9f, 1f, 12f), Grass);
            lawn.GetComponent<Renderer>().sharedMaterial = PrototypeMaterial.CreateSurface(
                new Color(0.145f, 0.315f, 0.1f),
                new Color(0.19f, 0.375f, 0.135f),
                0.42f,
                0f);
            lawn.GetComponent<Renderer>().receiveShadows = true;

            GameObject warningTrack = Primitive("Worn Fence Edge", PrimitiveType.Cube, new Vector3(0f, 0.012f, -35.55f), new Vector3(58f, 0.018f, 2.35f), Dirt);
            warningTrack.GetComponent<Renderer>().sharedMaterial = PrototypeMaterial.CreateSurface(
                new Color(0.31f, 0.15f, 0.07f),
                new Color(0.46f, 0.25f, 0.11f),
                0.72f,
                1f);

            CreateBase("First Base", BackyardFieldGeometry.FirstBase);
            CreateBase("Third Base", BackyardFieldGeometry.ThirdBase);
            CreateBase("Second Base", BackyardFieldGeometry.SecondBase);

            // All visible ground layers sit within a few centimeters of this
            // shared collision plane. A broad box prevents batted balls from
            // tunneling below the lawn or settling underneath the dirt decals.
            GameObject collisionGround = new GameObject("Backyard Ground Collision");
            BoxCollider groundCollider = collisionGround.AddComponent<BoxCollider>();
            groundCollider.center = new Vector3(0f, -0.04f, 8f);
            groundCollider.size = new Vector3(90f, 0.12f, 120f);
            groundCollider.material = CreatePhysicsMaterial("Backyard Turf Physics", 0.34f, 0.68f);
        }

        private static void CreateHomePlateArea()
        {
            CreateFlatEllipse(
                "Plate Dirt Apron",
                new Vector3(0f, 0.026f, 0.18f),
                2.42f,
                2.18f,
                new Color(0.48f, 0.29f, 0.16f));
            CreatePlate();
            CreateChalkLine("Left Batter Box Front", new Vector3(0.92f, 0.048f, -0.32f), new Vector3(0.035f, 0.018f, 1.85f));
            CreateChalkLine("Left Batter Box Back", new Vector3(1.56f, 0.048f, -0.32f), new Vector3(0.035f, 0.018f, 1.85f));
            CreateChalkLine("Right Batter Box Front", new Vector3(-0.92f, 0.048f, -0.32f), new Vector3(0.035f, 0.018f, 1.85f));
            CreateChalkLine("Right Batter Box Back", new Vector3(-1.56f, 0.048f, -0.32f), new Vector3(0.035f, 0.018f, 1.85f));
            CreateChalkLine("Left Batter Box Pitcher End", new Vector3(1.24f, 0.049f, -1.23f), new Vector3(0.68f, 0.018f, 0.035f));
            CreateChalkLine("Left Batter Box Backstop End", new Vector3(1.24f, 0.049f, 0.59f), new Vector3(0.68f, 0.018f, 0.035f));
            CreateChalkLine("Right Batter Box Pitcher End", new Vector3(-1.24f, 0.049f, -1.23f), new Vector3(0.68f, 0.018f, 0.035f));
            CreateChalkLine("Right Batter Box Backstop End", new Vector3(-1.24f, 0.049f, 0.59f), new Vector3(0.68f, 0.018f, 0.035f));
            // Carry fair territory to the actual side/center-wall corners. The
            // previous chalk ended at x=15.2 while the wall spans x=29, leaving
            // both corner fielders visibly parked in foul ground.
            CreateChalkBetween("Left Foul Chalk", new Vector3(-0.38f, 0.047f, 0.04f), new Vector3(-28.2f, 0.047f, BackyardFieldGeometry.CenterWallZ + 0.3f), 0.055f);
            CreateChalkBetween("Right Foul Chalk", new Vector3(0.38f, 0.047f, 0.04f), new Vector3(28.2f, 0.047f, BackyardFieldGeometry.CenterWallZ + 0.3f), 0.055f);
        }

        private static void CreateBase(string name, Vector3 position)
        {
            GameObject bag = Primitive(name, PrimitiveType.Cube, position, new Vector3(0.46f, 0.035f, 0.46f), Chalk);
            bag.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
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
            CreateMoundSurface();
            Primitive("Pitching Rubber", PrimitiveType.Cube, new Vector3(0f, 0.145f, -12.62f), new Vector3(0.58f, 0.028f, 0.15f), Chalk);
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
            // Compress only the yard depth so the home-run wall sits at a
            // backyard-scale 121 feet instead of a major-league 141 feet.
            scenery.transform.localScale = new Vector3(1f, 1f, 0.86f);
            ApplySceneryMaterials(scenery.transform);
        }

        private static void CreateContinuousFieldBoundary()
        {
            Transform root = new GameObject("Continuous Backyard Boundary").transform;
            Material cedar = PrototypeMaterial.Create(new Color(0.36f, 0.19f, 0.075f), 0.08f);
            Material sunlitCedar = PrototypeMaterial.Create(new Color(0.52f, 0.3f, 0.12f), 0.09f);

            // The authored side fences stop around shallow outfield. These runs
            // close both corners into the existing center-field fence.
            for (int sideIndex = 0; sideIndex < 2; sideIndex++)
            {
                float side = sideIndex == 0 ? -1f : 1f;
                for (int index = 0; index <= 20; index++)
                {
                    float z = -18.2f - index * 0.96f;
                    Material material = index % 6 == 0 ? sunlitCedar : cedar;
                    CreatePart(
                        $"{(side < 0f ? "Left" : "Right")} Field Fence Slat {index:00}",
                        PrimitiveType.Cube,
                        root,
                        new Vector3(side * 29f, 1.04f, z),
                        new Vector3(0.14f, 2.08f, 0.87f),
                        material);
                }
                CreatePart(
                    $"{(side < 0f ? "Left" : "Right")} Field Fence Cap",
                    PrimitiveType.Cube,
                    root,
                    new Vector3(side * 29f, 1.96f, -27.8f),
                    new Vector3(0.18f, 0.15f, 19.8f),
                    sunlitCedar);
            }

            CreateBoundaryCollider("Center Field Wall Collision", new Vector3(0f, BackyardFieldGeometry.FenceHeight * 0.5f, BackyardFieldGeometry.CenterWallZ), new Vector3(60f, BackyardFieldGeometry.FenceHeight, 0.22f));
            CreateBoundaryCollider("Left Field Wall Collision", new Vector3(-BackyardFieldGeometry.SideWallX, BackyardFieldGeometry.FenceHeight * 0.5f, -13.5f), new Vector3(0.22f, BackyardFieldGeometry.FenceHeight, 47f));
            CreateBoundaryCollider("Right Field Wall Collision", new Vector3(BackyardFieldGeometry.SideWallX, BackyardFieldGeometry.FenceHeight * 0.5f, -13.5f), new Vector3(0.22f, BackyardFieldGeometry.FenceHeight, 47f));
        }

        private static void CreateBoundaryCollider(string name, Vector3 center, Vector3 size)
        {
            GameObject boundary = new GameObject(name);
            BoxCollider collider = boundary.AddComponent<BoxCollider>();
            collider.center = center;
            collider.size = size;
            collider.material = CreatePhysicsMaterial("Cedar Wall Physics", 0.32f, 0.42f);
        }

        private static void CreateRightFieldPool()
        {
            GameObject poolObject = new GameObject("Right Field McCovey Cove");
            Transform pool = poolObject.transform;
            Material concrete = PrototypeMaterial.Create(new Color(0.69f, 0.64f, 0.51f), 0.14f);
            Material water = PrototypeMaterial.Create(new Color(0.035f, 0.4f, 0.62f), 0.52f);
            Material poolBlue = PrototypeMaterial.Create(new Color(0.06f, 0.24f, 0.36f), 0.34f);
            Material metal = PrototypeMaterial.Create(new Color(0.55f, 0.62f, 0.62f), 0.62f);

            const float centerX = -15f;
            const float centerZ = -42.7f;
            CreatePart("Cove Patio", PrimitiveType.Cube, pool, new Vector3(centerX, 0.025f, centerZ), new Vector3(17.4f, 0.06f, 8.7f), concrete);
            GameObject waterSurface = CreatePart("Right Field Cove Water", PrimitiveType.Cube, pool, new Vector3(centerX, 0.11f, centerZ), new Vector3(15.5f, 0.08f, 7f), water);
            Collider waterCollider = waterSurface.GetComponent<Collider>();
            if (waterCollider != null) waterCollider.enabled = true;

            CreatePart("Cove Inner Coping", PrimitiveType.Cube, pool, new Vector3(-7.05f, 0.18f, centerZ), new Vector3(0.34f, 0.22f, 7.55f), concrete);
            CreatePart("Cove Outer Coping", PrimitiveType.Cube, pool, new Vector3(-22.95f, 0.18f, centerZ), new Vector3(0.34f, 0.22f, 7.55f), concrete);
            CreatePart("Cove Near Coping", PrimitiveType.Cube, pool, new Vector3(centerX, 0.18f, -38.99f), new Vector3(16.25f, 0.22f, 0.34f), concrete);
            CreatePart("Cove Far Coping", PrimitiveType.Cube, pool, new Vector3(centerX, 0.18f, -46.41f), new Vector3(16.25f, 0.22f, 0.34f), concrete);
            CreatePart("Cove Inner Wall", PrimitiveType.Cube, pool, new Vector3(centerX, -0.18f, centerZ), new Vector3(15.6f, 0.5f, 7.1f), poolBlue);

            CreatePart("Cove Ladder Left", PrimitiveType.Cylinder, pool, new Vector3(-9.62f, 0.72f, -39.15f), new Vector3(0.045f, 0.62f, 0.045f), metal);
            CreatePart("Cove Ladder Right", PrimitiveType.Cylinder, pool, new Vector3(-9.05f, 0.72f, -39.15f), new Vector3(0.045f, 0.62f, 0.045f), metal);
            for (int rung = 0; rung < 3; rung++)
            {
                GameObject rungPart = CreatePart(
                    $"Cove Ladder Rung {rung}",
                    PrimitiveType.Cylinder,
                    pool,
                    new Vector3(-9.335f, 0.34f + rung * 0.28f, -39.15f),
                    new Vector3(0.035f, 0.285f, 0.035f),
                    metal);
                rungPart.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            }

            RightFieldCoveVisual cove = poolObject.AddComponent<RightFieldCoveVisual>();
            cove.Initialize();
        }

        private static void CreateMoundSurface()
        {
            const int segments = 32;
            const int rings = 5;
            const float radiusX = 1.72f;
            const float radiusZ = 1.42f;
            const float height = 0.105f;
            const float baseY = 0.026f;

            Vector3[] vertices = new Vector3[1 + rings * segments];
            vertices[0] = new Vector3(0f, baseY + height, 0f);
            for (int ring = 1; ring <= rings; ring++)
            {
                float radius = ring / (float)rings;
                float y = baseY + height * Mathf.Pow(1f - radius * radius, 2f);
                for (int segment = 0; segment < segments; segment++)
                {
                    float angle = segment / (float)segments * Mathf.PI * 2f;
                    vertices[1 + (ring - 1) * segments + segment] = new Vector3(
                        Mathf.Cos(angle) * radiusX * radius,
                        y,
                        Mathf.Sin(angle) * radiusZ * radius);
                }
            }

            int[] triangles = new int[segments * 3 + (rings - 1) * segments * 6];
            int triangle = 0;
            for (int segment = 0; segment < segments; segment++)
            {
                triangles[triangle++] = 0;
                triangles[triangle++] = 1 + (segment + 1) % segments;
                triangles[triangle++] = 1 + segment;
            }
            for (int ring = 1; ring < rings; ring++)
            {
                int inner = 1 + (ring - 1) * segments;
                int outer = 1 + ring * segments;
                for (int segment = 0; segment < segments; segment++)
                {
                    int next = (segment + 1) % segments;
                    triangles[triangle++] = inner + segment;
                    triangles[triangle++] = outer + next;
                    triangles[triangle++] = outer + segment;
                    triangles[triangle++] = inner + segment;
                    triangles[triangle++] = inner + next;
                    triangles[triangle++] = outer + next;
                }
            }

            Mesh mesh = new Mesh { name = "Low Profile Pitching Mound" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            GameObject mound = new GameObject("Low Profile Pitching Mound");
            mound.transform.position = new Vector3(0f, 0f, -12.5f);
            mound.AddComponent<MeshFilter>().sharedMesh = mesh;
            mound.AddComponent<MeshRenderer>().sharedMaterial = PrototypeMaterial.CreateSurface(
                new Color(0.34f, 0.16f, 0.075f),
                new Color(0.52f, 0.27f, 0.11f),
                0.8f,
                1f);
            MeshCollider moundCollider = mound.AddComponent<MeshCollider>();
            moundCollider.sharedMesh = mesh;
            moundCollider.material = CreatePhysicsMaterial("Packed Dirt Physics", 0.56f, 0.18f);
        }

        private static PhysicsMaterial CreatePhysicsMaterial(string name, float friction, float bounce)
        {
            return new PhysicsMaterial(name)
            {
                dynamicFriction = friction,
                staticFriction = Mathf.Min(1f, friction + 0.08f),
                bounciness = bounce,
                frictionCombine = PhysicsMaterialCombine.Average,
                bounceCombine = PhysicsMaterialCombine.Maximum
            };
        }

        private static void CreateFlatEllipse(string name, Vector3 center, float radiusX, float radiusZ, Color color)
        {
            const int segments = 40;
            Vector3[] vertices = new Vector3[segments + 1];
            int[] triangles = new int[segments * 3];
            vertices[0] = Vector3.zero;
            for (int segment = 0; segment < segments; segment++)
            {
                float angle = segment / (float)segments * Mathf.PI * 2f;
                vertices[segment + 1] = new Vector3(Mathf.Cos(angle) * radiusX, 0f, Mathf.Sin(angle) * radiusZ);
                triangles[segment * 3] = 0;
                triangles[segment * 3 + 1] = (segment + 1) % segments + 1;
                triangles[segment * 3 + 2] = segment + 1;
            }

            Mesh mesh = new Mesh { name = name };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            GameObject ellipse = new GameObject(name);
            ellipse.transform.position = center;
            ellipse.AddComponent<MeshFilter>().sharedMesh = mesh;
            ellipse.AddComponent<MeshRenderer>().sharedMaterial = PrototypeMaterial.CreateSurface(
                color * 0.72f,
                color,
                0.82f,
                1f);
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
                bool noisyFenceShadow = renderer.name.Contains("Fence Slat")
                    || renderer.name.Contains("Side Fence")
                    || renderer.name.Contains("Fence Rail");
                renderer.shadowCastingMode = noisyFenceShadow
                    ? ShadowCastingMode.Off
                    : ShadowCastingMode.On;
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
            Material material = PrototypeMaterial.Create(new Color(0.25f, 0.95f, 0.8f), 0.35f);
            GameObject horizontal = CreatePart("Aim Horizontal", PrimitiveType.Cylinder, reticle, Vector3.zero, new Vector3(0.015f, 0.13f, 0.015f), material);
            horizontal.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            CreatePart("Aim Vertical", PrimitiveType.Cylinder, reticle, Vector3.zero, new Vector3(0.015f, 0.13f, 0.015f), material);
            // Build children at the origin before moving the parent. Creating
            // them after positioning the root left the world cross offset at
            // home plate while the camera-space marker showed the true target.
            reticle.position = new Vector3(0f, 1.05f, 0.08f);
            return reticle;
        }

        private static void CreatePole(Transform parent, Vector3 position, Vector3 scale) =>
            CreatePart("Backstop Post", PrimitiveType.Cube, parent, position, scale, PrototypeMaterial.Create(Fence, 0.45f));

        private static void CreateWire(Transform parent, Vector3 position, Vector3 scale) =>
            CreatePart("Backstop Wire", PrimitiveType.Cube, parent, position, scale, PrototypeMaterial.Create(new Color(0.42f, 0.45f, 0.4f), 0.55f));

        private static void CreateChalkLine(string name, Vector3 position, Vector3 scale) =>
            DisableCollider(Primitive(name, PrimitiveType.Cube, position, scale, Chalk));

        private static void CreateChalkBetween(string name, Vector3 start, Vector3 end, float width)
        {
            Vector3 delta = end - start;
            GameObject line = Primitive(
                name,
                PrimitiveType.Cube,
                (start + end) * 0.5f,
                new Vector3(width, 0.018f, delta.magnitude),
                Chalk);
            line.transform.rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
        }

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
