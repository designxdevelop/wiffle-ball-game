using UnityEngine;

namespace BackyardWiffle.Presentation
{
    public static class PrototypeMaterial
    {
        private const string ResourceName = "BackyardPrototypeColor";
        private const string TrailResourceName = "BackyardPrototypeTrail";

        public static Material Create(Color color)
        {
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
