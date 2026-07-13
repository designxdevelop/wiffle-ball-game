using System.Collections;
using UnityEngine;

namespace PlasticBallLab.Presentation
{
    internal sealed class DrivenBone
    {
        private readonly Transform bone;
        private readonly Quaternion restWorldRotation;
        private readonly Vector3 restWorldDirection;

        public Transform Transform => bone;

        public DrivenBone(Transform root, string boneName, string childName)
        {
            bone = BlenderPlayerModel.FindBone(root, boneName);
            Transform child = BlenderPlayerModel.FindBone(root, childName);
            restWorldRotation = bone.rotation;
            restWorldDirection = (child.position - bone.position).normalized;
        }

        public void Pose(Vector3 start, Vector3 end)
        {
            Vector3 direction = end - start;
            if (direction.sqrMagnitude < 0.0001f) return;
            bone.position = start;
            bone.rotation = Quaternion.FromToRotation(restWorldDirection, direction.normalized) * restWorldRotation;
        }
    }

    internal static class BlenderPlayerModel
    {
        public static Transform Instantiate(string resourcePath, string instanceName)
        {
            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null)
            {
                Debug.LogError($"Missing skinned Blender player resource: {resourcePath}");
                return new GameObject(instanceName).transform;
            }

            GameObject instance = Object.Instantiate(prefab);
            instance.name = instanceName;
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            instance.transform.localScale = Vector3.one;
            Animator animator = instance.GetComponentInChildren<Animator>();
            if (animator != null) animator.enabled = false;
            ApplyRuntimeMaterials(instance.transform);
            return instance.transform;
        }

        public static Transform FindBone(Transform root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name) return child;
            }
            Debug.LogError($"Missing bone {name} in skinned Blender model {root.name}");
            return root;
        }

        private static void ApplyRuntimeMaterials(Transform root)
        {
            Material pitcherJersey = PrototypeMaterial.Create(new Color(0.62f, 0.08f, 0.045f), 0.18f);
            Material pitcherAccent = PrototypeMaterial.Create(new Color(0.95f, 0.2f, 0.055f), 0.23f);
            Material batterJersey = PrototypeMaterial.Create(new Color(0.04f, 0.18f, 0.48f), 0.18f);
            Material batterAccent = PrototypeMaterial.Create(new Color(0.06f, 0.4f, 0.78f), 0.23f);
            Material pants = PrototypeMaterial.Create(new Color(0.78f, 0.77f, 0.64f), 0.08f);
            Material skin = PrototypeMaterial.Create(new Color(0.72f, 0.42f, 0.23f), 0.2f);
            Material shoes = PrototypeMaterial.Create(new Color(0.055f, 0.06f, 0.055f), 0.34f);
            Material glove = PrototypeMaterial.Create(new Color(0.23f, 0.09f, 0.025f), 0.1f);
            Material ink = PrototypeMaterial.Create(new Color(0.03f, 0.025f, 0.02f), 0.38f);
            Material lettering = PrototypeMaterial.Create(new Color(0.95f, 0.78f, 0.32f), 0.12f);
            Material battingGloves = PrototypeMaterial.Create(new Color(0.83f, 0.8f, 0.67f), 0.2f);

            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                for (int index = 0; index < materials.Length; index++)
                {
                    string name = materials[index] != null ? materials[index].name : string.Empty;
                    if (name.Contains("Pitcher Jersey")) materials[index] = pitcherJersey;
                    else if (name.Contains("Pitcher Accent")) materials[index] = pitcherAccent;
                    else if (name.Contains("Batter Jersey")) materials[index] = batterJersey;
                    else if (name.Contains("Batter Accent")) materials[index] = batterAccent;
                    else if (name.Contains("Canvas Pants")) materials[index] = pants;
                    else if (name.Contains("Rubber Shoes")) materials[index] = shoes;
                    else if (name.Contains("Leather Glove")) materials[index] = glove;
                    else if (name.Contains("Eyes")) materials[index] = ink;
                    else if (name.Contains("Mouth")) materials[index] = ink;
                    else if (name.Contains("Batting Gloves")) materials[index] = battingGloves;
                    else if (name.Contains("Lettering")) materials[index] = lettering;
                    else materials[index] = skin;
                }
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                renderer.receiveShadows = true;
                if (renderer is SkinnedMeshRenderer skinned)
                {
                    skinned.updateWhenOffscreen = true;
                    skinned.localBounds = new Bounds(Vector3.up, new Vector3(5f, 5f, 5f));
                }
            }
        }
    }

    public sealed class PrototypeBatterRig
    {
        private readonly Transform root;
        private readonly Transform hips;
        private readonly Transform spine;
        private readonly Transform head;
        private readonly Quaternion hipsRest;
        private readonly Quaternion spineRest;
        private readonly Quaternion headRest;
        private readonly DrivenBone leadUpperArm;
        private readonly DrivenBone leadForearm;
        private readonly Transform leadHand;
        private readonly DrivenBone rearUpperArm;
        private readonly DrivenBone rearForearm;
        private readonly Transform rearHand;
        private readonly DrivenBone leadUpperLeg;
        private readonly DrivenBone leadLowerLeg;
        private readonly Transform leadFoot;
        private readonly DrivenBone rearUpperLeg;
        private readonly DrivenBone rearLowerLeg;
        private readonly Transform rearFoot;

        public PrototypeBatterRig()
        {
            root = BlenderPlayerModel.Instantiate("Models/BackyardBatter", "Backyard Batter");
            hips = BlenderPlayerModel.FindBone(root, "Hips");
            spine = BlenderPlayerModel.FindBone(root, "Spine");
            head = BlenderPlayerModel.FindBone(root, "Head");
            hipsRest = hips.localRotation;
            spineRest = spine.localRotation;
            headRest = head.localRotation;
            leadUpperArm = new DrivenBone(root, "LeadUpperArm", "LeadForearm");
            leadForearm = new DrivenBone(root, "LeadForearm", "LeadHand");
            leadHand = BlenderPlayerModel.FindBone(root, "LeadHand");
            rearUpperArm = new DrivenBone(root, "RearUpperArm", "RearForearm");
            rearForearm = new DrivenBone(root, "RearForearm", "RearHand");
            rearHand = BlenderPlayerModel.FindBone(root, "RearHand");
            leadUpperLeg = new DrivenBone(root, "LeadUpperLeg", "LeadLowerLeg");
            leadLowerLeg = new DrivenBone(root, "LeadLowerLeg", "LeadFoot");
            leadFoot = BlenderPlayerModel.FindBone(root, "LeadFoot");
            rearUpperLeg = new DrivenBone(root, "RearUpperLeg", "RearLowerLeg");
            rearLowerLeg = new DrivenBone(root, "RearLowerLeg", "RearFoot");
            rearFoot = BlenderPlayerModel.FindBone(root, "RearFoot");
        }

        public void SetVisible(bool visible)
        {
            if (root != null) root.gameObject.SetActive(visible);
        }

        public void UpdatePose(bool leftHanded, Vector3 batHandle, float swingProgress, bool swinging)
        {
            float side = leftHanded ? -1f : 1f;
            Vector3 pitchDirection = Vector3.back;
            Vector3 boxDirection = Vector3.left * side;
            root.SetPositionAndRotation(
                new Vector3(0.98f * side, -0.035f, 0.45f),
                Quaternion.Euler(0f, side * 90f, 0f));
            float turnProgress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(swingProgress / 0.82f));
            float bodyTurn = swinging ? Mathf.Lerp(-8f, 48f, turnProgress) : -6f;
            float hipTurn = swinging ? Mathf.Lerp(3f, -24f, turnProgress) : 3f;
            hips.localRotation = hipsRest * Quaternion.Euler(4f, side * hipTurn, 0f);
            spine.localRotation = spineRest * Quaternion.Euler(5f, side * bodyTurn, side * -3f);
            head.localRotation = headRest * Quaternion.Euler(0f, -side * (82f + bodyTurn * 0.45f), 0f);

            Vector3 leadHip = root.position + Vector3.up * 0.91f + pitchDirection * 0.14f;
            Vector3 rearHip = root.position + Vector3.up * 0.91f - pitchDirection * 0.14f;
            float stride = swinging ? Mathf.SmoothStep(0f, 0.17f, Mathf.Clamp01(swingProgress / 0.45f)) : 0f;
            Vector3 leadFootPoint = root.position + Vector3.up * 0.1f + pitchDirection * (0.31f + stride) + boxDirection * 0.07f;
            Vector3 rearFootPoint = root.position + Vector3.up * 0.1f - pitchDirection * 0.31f - boxDirection * 0.03f;
            Vector3 leadKnee = Vector3.Lerp(leadHip, leadFootPoint, 0.52f) + pitchDirection * 0.055f + boxDirection * 0.035f;
            Vector3 rearKnee = Vector3.Lerp(rearHip, rearFootPoint, 0.52f) - pitchDirection * 0.045f + boxDirection * 0.025f;
            leadUpperLeg.Pose(leadHip, leadKnee);
            leadLowerLeg.Pose(leadKnee, leadFootPoint);
            rearUpperLeg.Pose(rearHip, rearKnee);
            rearLowerLeg.Pose(rearKnee, rearFootPoint);
            PoseFoot(leadFoot, leadFootPoint, boxDirection);
            PoseFoot(rearFoot, rearFootPoint, boxDirection);

            Vector3 leadShoulder = root.position + Vector3.up * 1.51f + pitchDirection * 0.2f;
            Vector3 rearShoulder = root.position + Vector3.up * 1.51f - pitchDirection * 0.2f;
            Vector3 leadGrip = batHandle - Vector3.up * 0.035f + pitchDirection * 0.025f;
            Vector3 rearGrip = batHandle + Vector3.up * 0.045f - pitchDirection * 0.025f;
            Vector3 leadElbow = Vector3.Lerp(leadShoulder, leadGrip, 0.5f)
                + pitchDirection * 0.13f - Vector3.up * 0.08f + boxDirection * 0.06f;
            Vector3 rearElbow = Vector3.Lerp(rearShoulder, rearGrip, 0.46f)
                - pitchDirection * 0.18f + Vector3.up * 0.1f - boxDirection * 0.08f;
            leadUpperArm.Pose(leadShoulder, leadElbow);
            leadForearm.Pose(leadElbow, leadGrip);
            leadHand.position = leadGrip;
            rearUpperArm.Pose(rearShoulder, rearElbow);
            rearForearm.Pose(rearElbow, rearGrip);
            rearHand.position = rearGrip;
        }

        private static void PoseFoot(Transform foot, Vector3 position, Vector3 forward)
        {
            foot.position = position;
            foot.rotation = Quaternion.LookRotation(forward, Vector3.up);
        }
    }

    public sealed class PrototypePitcherRig : MonoBehaviour
    {
        private Transform model;
        private Transform hips;
        private Transform spine;
        private Transform head;
        private Quaternion hipsRest;
        private Quaternion spineRest;
        private Quaternion headRest;
        private DrivenBone plantUpperLeg;
        private DrivenBone plantLowerLeg;
        private Transform plantFoot;
        private DrivenBone strideUpperLeg;
        private DrivenBone strideLowerLeg;
        private Transform strideFoot;
        private DrivenBone throwingUpperArm;
        private DrivenBone throwingForearm;
        private Transform throwingHand;
        private DrivenBone gloveUpperArm;
        private DrivenBone gloveForearm;
        private Transform gloveHand;
        private Coroutine deliveryRoutine;
        private bool leftHanded;
        private DrivenBone leadUpperLegBone;
        private DrivenBone leadLowerLegBone;
        private Transform leadFootBone;
        private DrivenBone rearUpperLegBone;
        private DrivenBone rearLowerLegBone;
        private Transform rearFootBone;
        private DrivenBone leadUpperArmBone;
        private DrivenBone leadForearmBone;
        private Transform leadHandBone;
        private DrivenBone rearUpperArmBone;
        private DrivenBone rearForearmBone;
        private Transform rearHandBone;

        public void Build()
        {
            transform.position = new Vector3(0f, 0.13f, -12.55f);
            model = BlenderPlayerModel.Instantiate("Models/BackyardPitcher", "Pitcher Skinned Model");
            model.SetParent(transform, false);
            model.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            hips = BlenderPlayerModel.FindBone(model, "Hips");
            spine = BlenderPlayerModel.FindBone(model, "Spine");
            head = BlenderPlayerModel.FindBone(model, "Head");
            hipsRest = hips.localRotation;
            spineRest = spine.localRotation;
            headRest = head.localRotation;
            // Capture every driver's bind-pose axes before any procedural pose is
            // applied. Rebuilding drivers after a hand switch would otherwise
            // treat the previous stance as the new rest pose and progressively
            // distort the skinned mesh.
            leadUpperLegBone = new DrivenBone(model, "LeadUpperLeg", "LeadLowerLeg");
            leadLowerLegBone = new DrivenBone(model, "LeadLowerLeg", "LeadFoot");
            leadFootBone = BlenderPlayerModel.FindBone(model, "LeadFoot");
            rearUpperLegBone = new DrivenBone(model, "RearUpperLeg", "RearLowerLeg");
            rearLowerLegBone = new DrivenBone(model, "RearLowerLeg", "RearFoot");
            rearFootBone = BlenderPlayerModel.FindBone(model, "RearFoot");
            leadUpperArmBone = new DrivenBone(model, "LeadUpperArm", "LeadForearm");
            leadForearmBone = new DrivenBone(model, "LeadForearm", "LeadHand");
            leadHandBone = BlenderPlayerModel.FindBone(model, "LeadHand");
            rearUpperArmBone = new DrivenBone(model, "RearUpperArm", "RearForearm");
            rearForearmBone = new DrivenBone(model, "RearForearm", "RearHand");
            rearHandBone = BlenderPlayerModel.FindBone(model, "RearHand");
            ConfigureHandedness(false);
            ApplyPose(0f, new Vector3(0.34f, 1.6f, -12.16f));
        }

        public void SetLeftHanded(bool useLeftHand)
        {
            if (deliveryRoutine != null)
            {
                StopCoroutine(deliveryRoutine);
                deliveryRoutine = null;
            }

            ConfigureHandedness(useLeftHand);
            float releaseX = leftHanded ? -0.34f : 0.34f;
            ApplyPose(0f, new Vector3(releaseX, 1.6f, -12.16f));
        }

        private void ConfigureHandedness(bool useLeftHand)
        {
            leftHanded = useLeftHand;
            plantUpperLeg = leftHanded ? leadUpperLegBone : rearUpperLegBone;
            plantLowerLeg = leftHanded ? leadLowerLegBone : rearLowerLegBone;
            plantFoot = leftHanded ? leadFootBone : rearFootBone;
            strideUpperLeg = leftHanded ? rearUpperLegBone : leadUpperLegBone;
            strideLowerLeg = leftHanded ? rearLowerLegBone : leadLowerLegBone;
            strideFoot = leftHanded ? rearFootBone : leadFootBone;
            throwingUpperArm = leftHanded ? leadUpperArmBone : rearUpperArmBone;
            throwingForearm = leftHanded ? leadForearmBone : rearForearmBone;
            throwingHand = leftHanded ? leadHandBone : rearHandBone;
            gloveUpperArm = leftHanded ? rearUpperArmBone : leadUpperArmBone;
            gloveForearm = leftHanded ? rearForearmBone : leadForearmBone;
            gloveHand = leftHanded ? rearHandBone : leadHandBone;
        }

        public void PlayDelivery(Vector3 releasePoint)
        {
            if (deliveryRoutine != null) StopCoroutine(deliveryRoutine);
            deliveryRoutine = StartCoroutine(Delivery(releasePoint));
        }

        private IEnumerator Delivery(Vector3 releasePoint)
        {
            float elapsed = 0f;
            const float duration = 0.58f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                ApplyPose(Mathf.Clamp01(elapsed / duration), releasePoint);
                yield return null;
            }
            float settle = 0f;
            while (settle < 0.5f)
            {
                settle += Time.unscaledDeltaTime;
                ApplyPose(Mathf.Lerp(1f, 0f, Mathf.SmoothStep(0f, 1f, settle / 0.5f)), releasePoint);
                yield return null;
            }
            ApplyPose(0f, releasePoint);
            deliveryRoutine = null;
        }

        private void ApplyPose(float progress, Vector3 releasePoint)
        {
            float drive = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((progress - 0.22f) / 0.48f));
            float release = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((progress - 0.5f) / 0.2f));
            float follow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((progress - 0.7f) / 0.3f));
            bool submarine = releasePoint.y < 1.15f;
            float side = leftHanded ? -1f : 1f;
            hips.localRotation = hipsRest * Quaternion.Euler(0f, 13f * drive * side, 0f);
            spine.localRotation = spineRest * Quaternion.Euler(
                10f * drive,
                -12f * drive * side,
                (submarine ? -25f : -7f) * drive * side);
            head.localRotation = headRest * Quaternion.Euler(-5f * drive, 8f * drive * side, 0f);

            Vector3 worldRoot = transform.position;
            Vector3 plantHip = worldRoot + new Vector3(0.17f * side, 0.91f, 0f);
            Vector3 strideHip = worldRoot + new Vector3(-0.17f * side, 0.91f, 0.03f);
            Vector3 plantFootPoint = worldRoot + new Vector3(0.24f * side, 0.07f, -0.06f);
            Vector3 strideStart = worldRoot + new Vector3(-0.25f * side, 0.07f, 0.1f);
            Vector3 strideLift = worldRoot + new Vector3(-0.3f * side, 0.74f, 0.2f);
            Vector3 strideFinish = worldRoot + new Vector3(-0.42f * side, 0.07f, 0.82f);
            float windup = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress / 0.28f));
            float stride = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((progress - 0.28f) / 0.48f));
            Vector3 strideFootPoint = Vector3.Lerp(Vector3.Lerp(strideStart, strideLift, windup), strideFinish, stride);
            Vector3 plantKnee = Vector3.Lerp(plantHip, plantFootPoint, 0.52f) + new Vector3(0.04f * side, -0.025f, 0.055f);
            Vector3 strideKnee = Vector3.Lerp(strideHip, strideFootPoint, 0.52f) + new Vector3(-0.04f * side, -0.015f, 0.1f);
            plantUpperLeg.Pose(plantHip, plantKnee);
            plantLowerLeg.Pose(plantKnee, plantFootPoint);
            strideUpperLeg.Pose(strideHip, strideKnee);
            strideLowerLeg.Pose(strideKnee, strideFootPoint);
            plantFoot.position = plantFootPoint;
            plantFoot.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            strideFoot.position = strideFootPoint;
            strideFoot.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);

            Vector3 throwShoulder = worldRoot + new Vector3(0.24f * side, 1.52f, 0f);
            Vector3 gloveShoulder = worldRoot + new Vector3(-0.24f * side, 1.52f, 0.02f);
            Vector3 setPoint = worldRoot + new Vector3(0.06f * side, 1.45f, 0.31f);
            Vector3 cockPoint = submarine
                ? worldRoot + new Vector3(0.48f * side, 0.92f, -0.1f)
                : worldRoot + new Vector3(0.48f * side, 1.76f, -0.12f);
            Vector3 handTarget = Vector3.Lerp(setPoint, cockPoint, drive);
            handTarget = Vector3.Lerp(handTarget, releasePoint, release);
            handTarget = Vector3.Lerp(handTarget, worldRoot + new Vector3(-0.15f * side, 0.78f, 0.72f), follow);
            Vector3 actionThrowElbow = Vector3.Lerp(throwShoulder, handTarget, 0.48f)
                + (submarine ? new Vector3(0.3f * side, -0.18f, -0.03f) : new Vector3(0.25f * side, 0.16f, -0.04f));
            Vector3 setThrowElbow = worldRoot + new Vector3(0.42f * side, 1.4f, 0.14f);
            Vector3 throwElbow = Vector3.Lerp(setThrowElbow, actionThrowElbow, Mathf.Max(drive, release));
            Vector3 gloveSet = worldRoot + new Vector3(-0.055f * side, 1.45f, 0.32f);
            Vector3 gloveExtended = worldRoot + new Vector3(-0.43f * side, 1.28f, 0.62f);
            Vector3 gloveTucked = worldRoot + new Vector3(-0.18f * side, 1.16f, 0.18f);
            Vector3 gloveTarget = Vector3.Lerp(gloveSet, gloveExtended, drive);
            gloveTarget = Vector3.Lerp(gloveTarget, gloveTucked, release);
            Vector3 actionGloveElbow = Vector3.Lerp(gloveShoulder, gloveTarget, 0.52f) + new Vector3(-0.16f * side, 0.05f, -0.02f);
            Vector3 setGloveElbow = worldRoot + new Vector3(-0.42f * side, 1.4f, 0.14f);
            Vector3 gloveElbow = Vector3.Lerp(setGloveElbow, actionGloveElbow, Mathf.Max(drive, release));
            throwingUpperArm.Pose(throwShoulder, throwElbow);
            throwingForearm.Pose(throwElbow, handTarget);
            throwingHand.position = handTarget;
            gloveUpperArm.Pose(gloveShoulder, gloveElbow);
            gloveForearm.Pose(gloveElbow, gloveTarget);
            gloveHand.position = gloveTarget;
        }
    }

    public static class PrototypePlayerVisual
    {
        public static PrototypePitcherRig CreatePitcher()
        {
            GameObject root = new GameObject("Backyard Pitcher");
            PrototypePitcherRig rig = root.AddComponent<PrototypePitcherRig>();
            rig.Build();
            return rig;
        }

        public static Transform CreateFielderModel(string name)
        {
            return BlenderPlayerModel.Instantiate("Models/BackyardPitcher", name);
        }

        public static Transform CreateRunnerModel(string name)
        {
            return BlenderPlayerModel.Instantiate("Models/BackyardBatter", name);
        }
    }
}
