using UnityEngine;

namespace PlasticBallLab.Presentation
{
    public static class BackyardHud
    {
        private static readonly Color Ink = new Color(0.94f, 0.92f, 0.83f);
        private static readonly Color Muted = new Color(0.68f, 0.72f, 0.68f);
        private static readonly Color Gold = new Color(0.95f, 0.66f, 0.18f);
        private static Texture2D panelTexture;
        private static Texture2D shadowTexture;
        private static Texture2D goldTexture;
        private static Texture2D buttonTexture;
        private static Texture2D activeTexture;
        private static GUIStyle titleStyle;
        private static GUIStyle eyebrowStyle;
        private static GUIStyle labelStyle;
        private static GUIStyle mutedStyle;
        private static GUIStyle metricStyle;
        private static GUIStyle buttonStyle;
        private static GUIStyle resultTitleStyle;
        private static GUIStyle detailStyle;

        public static Color Accent => Gold;

        public static void Panel(Rect rect, string eyebrow, string title)
        {
            EnsureStyles();
            GUI.DrawTexture(new Rect(rect.x + 5f, rect.y + 7f, rect.width, rect.height), shadowTexture);
            GUI.DrawTexture(rect, panelTexture);
            GUI.DrawTexture(new Rect(rect.x, rect.y, 6f, rect.height), goldTexture);
            GUI.Label(new Rect(rect.x + 22f, rect.y + 14f, rect.width - 40f, 20f), eyebrow.ToUpperInvariant(), eyebrowStyle);
            GUI.Label(new Rect(rect.x + 22f, rect.y + 34f, rect.width - 40f, 38f), title, titleStyle);
        }

        public static void Label(Rect rect, string text) => GUI.Label(rect, text, labelStyle);
        public static void MutedLabel(Rect rect, string text) => GUI.Label(rect, text, mutedStyle);
        public static void Metric(Rect rect, string text) => GUI.Label(rect, text, metricStyle);

        public static void ResultPanel(Rect rect, string title, string detail)
        {
            EnsureStyles();
            GUI.DrawTexture(new Rect(rect.x + 5f, rect.y + 7f, rect.width, rect.height), shadowTexture);
            GUI.DrawTexture(rect, panelTexture);
            GUI.DrawTexture(new Rect(rect.x, rect.y, 7f, rect.height), goldTexture);
            GUI.Label(new Rect(rect.x + 24f, rect.y + 14f, rect.width - 48f, 38f), title, resultTitleStyle);
            GUI.Label(new Rect(rect.x + 24f, rect.y + 55f, rect.width - 48f, rect.height - 64f), detail, detailStyle);
        }

        public static bool Button(Rect rect, string text, bool active, bool enabled = true)
        {
            EnsureStyles();
            Color previous = GUI.color;
            GUI.color = enabled ? Color.white : new Color(1f, 1f, 1f, 0.42f);
            GUI.DrawTexture(rect, active ? activeTexture : buttonTexture);
            bool pressed = enabled && GUI.Button(rect, text, buttonStyle);
            GUI.color = previous;
            return pressed;
        }

        public static void Bar(Rect rect, float value, Color color)
        {
            EnsureStyles();
            GUI.DrawTexture(rect, buttonTexture);
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(value), rect.height), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private static void EnsureStyles()
        {
            if (panelTexture != null) return;
            panelTexture = Solid(new Color(0.055f, 0.07f, 0.065f, 0.93f));
            shadowTexture = Solid(new Color(0f, 0f, 0f, 0.28f));
            goldTexture = Solid(Gold);
            buttonTexture = Solid(new Color(0.14f, 0.17f, 0.15f, 0.98f));
            activeTexture = Solid(new Color(0.76f, 0.43f, 0.09f, 0.98f));

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 32,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Ink }
            };
            eyebrowStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Gold }
            };
            labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                normal = { textColor = Ink }
            };
            mutedStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                normal = { textColor = Muted }
            };
            metricStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 27,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Gold }
            };
            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { background = null, textColor = Ink },
                hover = { background = null, textColor = Color.white },
                active = { background = null, textColor = Color.white },
                focused = { background = null, textColor = Ink }
            };
            resultTitleStyle = new GUIStyle(titleStyle)
            {
                fontSize = 34,
                alignment = TextAnchor.UpperLeft
            };
            detailStyle = new GUIStyle(labelStyle)
            {
                fontSize = 21,
                wordWrap = true,
                clipping = TextClipping.Clip,
                normal = { textColor = Muted }
            };
        }

        private static Texture2D Solid(Color color)
        {
            Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }
    }
}
