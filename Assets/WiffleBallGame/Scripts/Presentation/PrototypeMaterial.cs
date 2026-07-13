using UnityEngine;
using System.Collections.Generic;

namespace PlasticBallLab.Presentation
{
    public static class PrototypeMaterial
    {
        private const string ResourceName = "BackyardPrototypeColor";
        private const string TrailResourceName = "BackyardPrototypeTrail";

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
    }
}
