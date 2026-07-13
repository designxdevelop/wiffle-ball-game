using UnityEngine;

namespace PlasticBallLab.Presentation
{
    public static class PrototypeBallVisual
    {
        private static readonly Color SeamColor = new Color(0.72f, 0.08f, 0.06f, 1f);
        private static readonly Color PerforationColor = new Color(0.08f, 0.09f, 0.1f, 1f);

        public static void AddDetails(Transform ball)
        {
            Renderer physicalRenderer = ball.GetComponent<Renderer>();
            if (physicalRenderer != null) physicalRenderer.enabled = false;

            GameObject shell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shell.name = "Readable Ball Shell";
            shell.transform.SetParent(ball, false);
            shell.transform.localPosition = Vector3.zero;
            shell.transform.localScale = Vector3.one * 1.8f;
            shell.GetComponent<Collider>().enabled = false;
            shell.GetComponent<Renderer>().sharedMaterial = PrototypeMaterial.Create(new Color(0.98f, 0.96f, 0.82f), 0.42f);

            CreateSeam(shell.transform, Quaternion.Euler(27f, 18f, 0f));
            CreateSeam(shell.transform, Quaternion.Euler(-27f, -18f, 0f));

            CreatePerforation(shell.transform, new Vector3(0f, 0.48f, 0f));
            CreatePerforation(shell.transform, new Vector3(0.22f, 0.43f, 0f));
            CreatePerforation(shell.transform, new Vector3(-0.22f, 0.43f, 0f));
            CreatePerforation(shell.transform, new Vector3(0f, 0.43f, 0.22f));
            CreatePerforation(shell.transform, new Vector3(0f, 0.43f, -0.22f));
        }

        private static void CreateSeam(Transform parent, Quaternion rotation)
        {
            GameObject seamObject = new GameObject("Raised Red Seam");
            seamObject.transform.SetParent(parent, false);
            seamObject.transform.localRotation = rotation;

            LineRenderer seam = seamObject.AddComponent<LineRenderer>();
            seam.useWorldSpace = false;
            seam.loop = true;
            seam.positionCount = 40;
            seam.startWidth = 0.006f;
            seam.endWidth = 0.006f;
            seam.numCornerVertices = 2;
            seam.material = PrototypeMaterial.CreateTrail();
            seam.startColor = SeamColor;
            seam.endColor = SeamColor;

            for (int index = 0; index < seam.positionCount; index++)
            {
                float angle = index / (float)seam.positionCount * Mathf.PI * 2f;
                seam.SetPosition(index, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 0.507f);
            }
        }

        private static void CreatePerforation(Transform parent, Vector3 localPosition)
        {
            GameObject spot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spot.name = "Perforation";
            spot.transform.SetParent(parent, false);
            spot.transform.localPosition = localPosition;
            spot.transform.localScale = Vector3.one * 0.13f;
            spot.GetComponent<Collider>().enabled = false;
            spot.GetComponent<Renderer>().sharedMaterial = PrototypeMaterial.Create(PerforationColor);
        }
    }
}
