using System;
using System.Globalization;
using UnityEngine;

namespace Lab40
{
    public enum DisplayKind { Temperature, Ammeter, Voltmeter }

    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class DigitalDisplay : MonoBehaviour
    {
        public DisplayKind kind;
        public int cells = 5;
        public float width = 0.09f, height = 0.027f;

        private Mesh surface;
        private Vector2[] uv;
        private string last;

        private void Awake()
        {
            surface = new Mesh { name = "Цифры индикатора" };
            surface.MarkDynamic();
            Vector3[] vertices = new Vector3[cells * 4];
            int[] triangles = new int[cells * 6];
            uv = new Vector2[vertices.Length];
            for (int i = 0; i < cells; ++i)
            {
                int k = 4 * i, f = 6 * i;
                float x = -width * 0.5f + i * width / cells;
                vertices[k] = new Vector3(x, -height * 0.5f, 0);
                vertices[k + 1] = new Vector3(x, height * 0.5f, 0);
                vertices[k + 2] = vertices[k + 1] + Vector3.right * width / cells;
                vertices[k + 3] = vertices[k] + Vector3.right * width / cells;
                triangles[f] = k; triangles[f + 1] = k + 1; triangles[f + 2] = k + 2;
                triangles[f + 3] = k; triangles[f + 4] = k + 2; triangles[f + 5] = k + 3;
            }
            surface.vertices = vertices;
            surface.triangles = triangles;
            surface.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = surface;
        }

        public static string FormatValue(double reading, double fullScale)
        {
            int places = fullScale <= 2.01 ? 3 : fullScale <= 20.01 ? 2 : fullScale <= 200.01 ? 1 : 0;
            double rounded = Math.Round(reading, places, MidpointRounding.AwayFromZero);
            if (Math.Abs(rounded) >= fullScale) return "OL";
            if (rounded == 0) rounded = 0; // suppress negative zero
            return rounded.ToString("F" + places, CultureInfo.InvariantCulture);
        }

        public void Write(string text)
        {
            if (last == text) return;
            last = text;
            int length = text.Replace(".", "").Length;
            int cursor = 0;
            for (int i = 0; i < cells; ++i)
            {
                int glyph = 13;
                bool dot = false;
                if (i >= cells - length && cursor < text.Length)
                {
                    char c = text[cursor++];
                    glyph = c >= '0' && c <= '9' ? c - '0' :
                            c == '-' ? 10 : c == 'O' ? 11 : c == 'L' ? 12 : 13;
                    dot = cursor < text.Length && text[cursor] == '.';
                    if (dot) ++cursor;
                }

                // Upper atlas row has no decimal point. Inset prevents texture bleed.
                float x0 = (glyph + 0.013f) / 16f, x1 = (glyph + 0.987f) / 16f;
                float y0 = (dot ? 0.0f : 0.5f) + 0.004f, y1 = y0 + 0.492f;
                int k = 4 * i;
                uv[k] = new Vector2(x0, y0); uv[k+1] = new Vector2(x0, y1);
                uv[k+2] = new Vector2(x1, y1); uv[k+3] = new Vector2(x1, y0);
            }
            surface.uv = uv;
        }

        private void OnDestroy() { if (surface != null) Destroy(surface); }
    }
}
