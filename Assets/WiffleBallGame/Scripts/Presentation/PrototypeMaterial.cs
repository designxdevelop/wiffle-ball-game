using UnityEngine;

namespace BackyardWiffle.Presentation
{
    public static class PrototypeMaterial
    {
        private const string ResourceName = "BackyardPrototypeColor";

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
    }
}

