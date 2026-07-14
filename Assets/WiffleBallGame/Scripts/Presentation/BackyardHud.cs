using System;
using UnityEngine;

namespace PlasticBallLab.Presentation
{
    // Shared game-facing IMGUI language. Every caller renders into a stable
    // reference canvas so shallow and ultrawide standalone windows preserve
    // hierarchy instead of shrinking the official game state into debug boxes.
    public static class BackyardHud
    {
        public const float ReferenceWidth = 1920f;
        public const float ReferenceHeight = 1080f;
        public const float MinimumScale = 0.62f;

        private static readonly Color Ink = new Color(0.95f, 0.93f, 0.85f);
        private static readonly Color Muted = new Color(0.66f, 0.69f, 0.64f);
        private static readonly Color Gold = new Color(0.91f, 0.57f, 0.12f);
        private static readonly Color Surface = new Color(0.055f, 0.066f, 0.061f, 0.94f);
        private static readonly Color Raised = new Color(0.105f, 0.12f, 0.108f, 0.96f);
        private static Texture2D surfaceTexture;
        private static Texture2D raisedTexture;
        private static Texture2D borderTexture;
        private static Texture2D shadowTexture;
        private static Texture2D goldTexture;
        private static GUIStyle displayStyle;
        private static GUIStyle titleStyle;
        private static GUIStyle eyebrowStyle;
        private static GUIStyle labelStyle;
        private static GUIStyle mutedStyle;
        private static GUIStyle metricStyle;
        private static GUIStyle compactStyle;
        private static GUIStyle buttonStyle;
        private static GUIStyle resultStyle;
        private static Font interfaceFont;

        public static Color Accent => Gold;
        public static Color PrimaryText => Ink;
        public static Color SecondaryText => Muted;

        public readonly struct FrameScope : IDisposable
        {
            private readonly Matrix4x4 previousMatrix;

            public FrameScope(Matrix4x4 matrix)
            {
                previousMatrix = matrix;
            }

            public void Dispose()
            {
                GUI.matrix = previousMatrix;
            }
        }

        public static FrameScope BeginFrame(out Vector2 canvas)
        {
            float scale = ResponsiveScale(Screen.width, Screen.height);
            canvas = new Vector2(Screen.width / scale, Screen.height / scale);
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f)) * previous;
            return new FrameScope(previous);
        }

        public static float ResponsiveScale(float width, float height)
        {
            if (width <= 0f || height <= 0f) return 1f;
            float fit = Mathf.Min(width / ReferenceWidth, height / ReferenceHeight);
            return Mathf.Clamp(fit, MinimumScale, 1.25f);
        }

        public static void SurfacePanel(Rect rect, bool accentEdge = false)
        {
            EnsureStyles();
            GUI.DrawTexture(new Rect(rect.x + 6f, rect.y + 8f, rect.width, rect.height), shadowTexture);
            GUI.DrawTexture(new Rect(rect.x - 1f, rect.y - 1f, rect.width + 2f, rect.height + 2f), borderTexture);
            GUI.DrawTexture(rect, surfaceTexture);
            if (accentEdge) GUI.DrawTexture(new Rect(rect.x, rect.y, 5f, rect.height), goldTexture);
        }

        // Retained for optional lab telemetry. Game-facing screens use the
        // lighter-weight primitives below instead of repeating framed cards.
        public static void Panel(Rect rect, string eyebrow, string title)
        {
            SurfacePanel(rect, true);
            Eyebrow(new Rect(rect.x + 22f, rect.y + 14f, rect.width - 44f, 18f), eyebrow);
            Title(new Rect(rect.x + 22f, rect.y + 35f, rect.width - 44f, 38f), title);
        }

        public static void Eyebrow(Rect rect, string text)
        {
            EnsureStyles();
            GUI.Label(rect, text.ToUpperInvariant(), eyebrowStyle);
        }

        public static void Display(Rect rect, string text)
        {
            EnsureStyles();
            GUI.Label(rect, text, displayStyle);
        }

        public static void Title(Rect rect, string text)
        {
            EnsureStyles();
            GUI.Label(rect, text, titleStyle);
        }

        public static void Label(Rect rect, string text)
        {
            EnsureStyles();
            GUI.Label(rect, text, labelStyle);
        }

        public static void MutedLabel(Rect rect, string text)
        {
            EnsureStyles();
            GUI.Label(rect, text, mutedStyle);
        }

        public static void Metric(Rect rect, string text)
        {
            EnsureStyles();
            GUI.Label(rect, text, metricStyle);
        }

        public static void Compact(Rect rect, string text, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            EnsureStyles();
            TextAnchor previous = compactStyle.alignment;
            compactStyle.alignment = alignment;
            GUI.Label(rect, text, compactStyle);
            compactStyle.alignment = previous;
        }

        public static void Hairline(Rect rect, Color? color = null)
        {
            EnsureStyles();
            Color previous = GUI.color;
            GUI.color = color ?? new Color(1f, 1f, 1f, 0.12f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        public static void Pill(Rect rect, string text, bool active = false)
        {
            EnsureStyles();
            GUI.DrawTexture(rect, active ? goldTexture : raisedTexture);
            Color previous = compactStyle.normal.textColor;
            compactStyle.normal.textColor = active ? new Color(0.09f, 0.075f, 0.045f) : Ink;
            TextAnchor previousAlignment = compactStyle.alignment;
            compactStyle.alignment = TextAnchor.MiddleCenter;
            GUI.Label(rect, text.ToUpperInvariant(), compactStyle);
            compactStyle.alignment = previousAlignment;
            compactStyle.normal.textColor = previous;
        }

        public static void ResultPanel(Rect rect, string title, string detail)
        {
            EnsureStyles();
            SurfacePanel(rect, true);
            GUI.Label(new Rect(rect.x + 28f, rect.y + 18f, rect.width - 56f, 48f), title, resultStyle);
            GUI.Label(new Rect(rect.x + 30f, rect.y + 69f, rect.width - 60f, rect.height - 80f), detail, mutedStyle);
        }

        public static bool Button(Rect rect, string text, bool active, bool enabled = true)
        {
            EnsureStyles();
            Color previous = GUI.color;
            GUI.color = enabled ? Color.white : new Color(1f, 1f, 1f, 0.38f);
            GUI.DrawTexture(rect, active ? goldTexture : raisedTexture);
            bool pressed = enabled && GUI.Button(rect, text, buttonStyle);
            GUI.color = previous;
            return pressed;
        }

        public static void Bar(Rect rect, float value, Color color)
        {
            EnsureStyles();
            GUI.DrawTexture(rect, raisedTexture);
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(value), rect.height), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        public static float LevelControl(
            Rect rect,
            float value,
            float step = 0.05f,
            float minimum = 0f,
            float maximum = 1f,
            bool showAsMultiplier = false)
        {
            EnsureStyles();
            float clamped = Mathf.Clamp(value, minimum, maximum);
            Rect minus = new Rect(rect.x, rect.y, 34f, rect.height);
            Rect plus = new Rect(rect.xMax - 34f, rect.y, 34f, rect.height);
            Rect track = new Rect(rect.x + 44f, rect.y + rect.height * 0.5f - 5f, rect.width - 88f, 10f);
            if (Button(minus, "−", false)) clamped = Mathf.Max(minimum, clamped - step);
            if (Button(plus, "+", false)) clamped = Mathf.Min(maximum, clamped + step);
            float normalized = Mathf.InverseLerp(minimum, maximum, clamped);
            Bar(track, normalized, Gold);
            string label = showAsMultiplier ? $"{clamped:0.00}×" : $"{normalized * 100f:0}%";
            Compact(new Rect(track.x, rect.y, track.width, rect.height), label, TextAnchor.MiddleCenter);
            return clamped;
        }

        private static void EnsureStyles()
        {
            if (surfaceTexture != null) return;
            surfaceTexture = Solid(Surface);
            raisedTexture = Solid(Raised);
            borderTexture = Solid(new Color(0.48f, 0.48f, 0.39f, 0.38f));
            shadowTexture = Solid(new Color(0.015f, 0.02f, 0.016f, 0.32f));
            goldTexture = Solid(Gold);
            interfaceFont = CreateInterfaceFont();

            displayStyle = Style(42, FontStyle.Bold, Ink);
            displayStyle.clipping = TextClipping.Clip;
            titleStyle = Style(29, FontStyle.Bold, Ink);
            titleStyle.clipping = TextClipping.Clip;
            eyebrowStyle = Style(13, FontStyle.Bold, Gold);
            labelStyle = Style(20, FontStyle.Normal, Ink);
            mutedStyle = Style(17, FontStyle.Normal, Muted);
            mutedStyle.wordWrap = true;
            metricStyle = Style(25, FontStyle.Bold, Gold);
            compactStyle = Style(14, FontStyle.Bold, Ink);
            compactStyle.clipping = TextClipping.Clip;
            buttonStyle = Style(16, FontStyle.Bold, Ink);
            buttonStyle.alignment = TextAnchor.MiddleCenter;
            buttonStyle.normal.background = null;
            buttonStyle.hover.background = null;
            buttonStyle.hover.textColor = Color.white;
            buttonStyle.active.background = null;
            buttonStyle.active.textColor = Color.white;
            buttonStyle.focused.background = null;
            resultStyle = Style(35, FontStyle.Bold, Ink);
            resultStyle.clipping = TextClipping.Clip;
        }

        private static GUIStyle Style(int size, FontStyle weight, Color color)
        {
            return new GUIStyle(GUI.skin.label)
            {
                font = interfaceFont,
                fontSize = size,
                fontStyle = weight,
                normal = { textColor = color }
            };
        }

        private static Font CreateInterfaceFont()
        {
            string[] preferred = { "Avenir Next Condensed", "Avenir Next", "Bahnschrift", "Segoe UI Semibold", "Helvetica Neue" };
            string[] installed = Font.GetOSInstalledFontNames();
            for (int preferredIndex = 0; preferredIndex < preferred.Length; preferredIndex++)
            {
                for (int installedIndex = 0; installedIndex < installed.Length; installedIndex++)
                {
                    if (string.Equals(preferred[preferredIndex], installed[installedIndex], StringComparison.OrdinalIgnoreCase))
                        return Font.CreateDynamicFontFromOSFont(installed[installedIndex], 28);
                }
            }
            return GUI.skin.font;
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
