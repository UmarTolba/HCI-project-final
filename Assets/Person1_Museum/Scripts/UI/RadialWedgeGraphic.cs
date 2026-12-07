using UnityEngine;
using UnityEngine.UI;

namespace GameMuseum.Person1.UI
{
    /// <summary>
    /// Procedural annular sector (pie wedge) uGUI graphic so radial menu slices and dwell rings
    /// render crisply at any resolution without external sprite sheets.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class RadialWedgeGraphic : MaskableGraphic
    {
        [Range(0f, 1f)] [SerializeField] private float innerRadiusRatio = 0.36f;
        [Range(0f, 1f)] [SerializeField] private float outerRadiusRatio = 0.98f;
        [SerializeField] private float startAngleDegrees = 0f;
        [SerializeField] private float sweepAngleDegrees = 60f;
        [Range(4, 64)] [SerializeField] private int segments = 24;

        public float InnerRadiusRatio
        {
            get => innerRadiusRatio;
            set { innerRadiusRatio = Mathf.Clamp01(value); SetVerticesDirty(); }
        }

        public float OuterRadiusRatio
        {
            get => outerRadiusRatio;
            set { outerRadiusRatio = Mathf.Clamp01(value); SetVerticesDirty(); }
        }

        public float StartAngleDegrees
        {
            get => startAngleDegrees;
            set { startAngleDegrees = value; SetVerticesDirty(); }
        }

        public float SweepAngleDegrees
        {
            get => sweepAngleDegrees;
            set { sweepAngleDegrees = value; SetVerticesDirty(); }
        }

        public void Configure(float innerRatio, float outerRatio, float startDeg, float sweepDeg, int arcSegments = 24)
        {
            innerRadiusRatio = Mathf.Clamp01(innerRatio);
            outerRadiusRatio = Mathf.Clamp01(outerRatio);
            startAngleDegrees = startDeg;
            sweepAngleDegrees = sweepDeg;
            segments = Mathf.Clamp(arcSegments, 4, 64);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();

            Rect rect = GetPixelAdjustedRect();
            float maxRadius = Mathf.Min(rect.width, rect.height) * 0.5f;
            if (maxRadius <= 0.1f || Mathf.Abs(sweepAngleDegrees) < 0.01f)
                return;

            float rInner = maxRadius * innerRadiusRatio;
            float rOuter = maxRadius * outerRadiusRatio;
            Vector2 center = rect.center;

            int steps = Mathf.Max(2, segments);
            Color32 col = color;

            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                // Clockwise from top (12 o'clock = 90 deg in standard math)
                float deg = 90f - (startAngleDegrees + sweepAngleDegrees * t);
                float rad = deg * Mathf.Deg2Rad;
                float cos = Mathf.Cos(rad);
                float sin = Mathf.Sin(rad);

                Vector2 pIn = center + new Vector2(cos * rInner, sin * rInner);
                Vector2 pOut = center + new Vector2(cos * rOuter, sin * rOuter);

                vh.AddVert(pIn, col, new Vector2(t, 0f));
                vh.AddVert(pOut, col, new Vector2(t, 1f));
            }

            for (int i = 0; i < steps; i++)
            {
                int idx = i * 2;
                vh.AddTriangle(idx, idx + 1, idx + 3);
                vh.AddTriangle(idx, idx + 3, idx + 2);
            }
        }
    }
}
