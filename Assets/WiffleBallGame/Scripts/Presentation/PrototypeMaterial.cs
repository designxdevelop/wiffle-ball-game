using UnityEngine;
using System.Collections.Generic;

namespace PlasticBallLab.Presentation
{
    public static class PrototypeMaterial
    {
        private const string ResourceName = "BackyardPrototypeColor";
        private const string TrailResourceName = "BackyardPrototypeTrail";
        private const string SurfaceResourceName = "BackyardSurface";
        private const string SkyResourceName = "BackyardSky";

        private static readonly Dictionary<string, Material> MaterialCache = new Dictionary<string, Material>();

        public static Material Create(Color color, float smoothness = 0.12f)
        {
            string key = $"{ColorUtility.ToHtmlStringRGBA(color)}-{smoothness:0.00}";
            if (MaterialCache.TryGetValue(key, out Material cached)) return cached;

            Shader shader = Resources.Load<Shader>(ResourceName);
            if (shader == null)
            {
                Debug.LogError($"Missing prototype shader resource: {ResourceName}");
                shader = Shader.Find("Sprites/Default");
            }

            Material material = new Material(shader)
            {
                color = color
            };
            material.SetFloat("_Smoothness", smoothness);
            MaterialCache[key] = material;
            return material;
        }

        public static Material CreateTrail()
        {
            Shader shader = Resources.Load<Shader>(TrailResourceName);
            if (shader == null)
            {
                Debug.LogError($"Missing prototype shader resource: {TrailResourceName}");
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }

            return new Material(shader);
        }

        public static Material CreateSurface(Color baseColor, Color accentColor, float variationScale, float pattern)
        {
            string key = $"surface-{ColorUtility.ToHtmlStringRGBA(baseColor)}-{ColorUtility.ToHtmlStringRGBA(accentColor)}-{variationScale:0.00}-{pattern:0.00}";
            if (MaterialCache.TryGetValue(key, out Material cached)) return cached;

            Shader shader = Resources.Load<Shader>(SurfaceResourceName);
            if (shader == null)
            {
                Debug.LogError($"Missing surface shader resource: {SurfaceResourceName}");
                return Create(baseColor);
            }

            Material material = new Material(shader);
            material.SetColor("_BaseColor", baseColor);
            material.SetColor("_AccentColor", accentColor);
            material.SetFloat("_VariationScale", variationScale);
            material.SetFloat("_Pattern", pattern);
            MaterialCache[key] = material;
            return material;
        }

        public static Material CreateSky()
        {
            Shader shader = Resources.Load<Shader>(SkyResourceName);
            if (shader == null)
            {
                Debug.LogError($"Missing sky shader resource: {SkyResourceName}");
                return null;
            }
            return new Material(shader);
        }
    }
}
