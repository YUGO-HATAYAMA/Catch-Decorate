using UnityEngine;
using UnityEngine.UI;

namespace CatchAndDecorate.Views
{
    // A hollow heart with a pinpoint at the exact screen centre.
    public sealed class HeartReticle : MaskableGraphic
    {
        public bool ShowTicks { get; set; }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            const int segments = 64;
            Rect rect = rectTransform.rect;
            float radius = Mathf.Min(rect.width, rect.height) * (ShowTicks ? .235f : .45f);
            Vector2 Point(int i)
            {
                float t = i * Mathf.PI * 2f / segments;
                float x = Mathf.Sin(t);
                float y = 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2*t) -
                          2f * Mathf.Cos(3*t) - Mathf.Cos(4*t);
                return new Vector2(x*x*x, (y + 2f) / 16f);
            }

            void Band(float inner, float outer, Color32 tint, bool circle = false)
            {
                for (int i = 0; i <= segments; i++)
                {
                    float angle = i * 2f * Mathf.PI / segments;
                    Vector2 dir = circle ? new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) : Point(i) * (ShowTicks ? 1.3f : 1f);
                    int index = mesh.currentVertCount;
                    mesh.AddVert(rect.center + dir * (radius * inner), tint, Vector2.zero);
                    mesh.AddVert(rect.center + dir * (radius * outer), tint, Vector2.zero);
                    if (i == 0) continue;
                    mesh.AddTriangle(index-2, index-1, index);
                    mesh.AddTriangle(index, index-1, index+1);
                }
            }

            Color32 outline = new Color32(5, 19, 53, 255);
            if (!ShowTicks)
            {
                Band(.53f, 1.08f, outline);
                Band(.61f, 1f, Color.white);
                Band(.67f, .94f, color);
                Band(0, .16f, outline, true);
                Band(0, .09f, Color.white, true);
                return;
            }

            // A dark silhouette against cream and a white rim against shaded scenery.
            outline = new Color32(4, 6, 20, 255);
            // Soft white halo independent of camera bloom.
            Band(1.1f, 1.27f, new Color32(235, 249, 255, 25));
            Band(1.1f, 1.19f, new Color32(245, 252, 255, 48));
            Band(.55f, 1.11f, outline);
            Band(.60f, 1f, Color.white);
            Band(.71f, .89f, color);
            Band(0, .235f, outline, true);
            Band(0, .127f, Color.white, true);
            void Tick(Vector2 axis, float halfWidth, float margin, Color32 tint)
            {
                Vector2 side = new Vector2(-axis.y, axis.x) * (halfWidth * radius);
                Vector2 a = rect.center + axis * ((1.77f - margin) * radius);
                Vector2 b = rect.center + axis * ((2.37f + margin) * radius);
                int first = mesh.currentVertCount;
                mesh.AddVert(a - side, tint, Vector2.zero);
                mesh.AddVert(a + side, tint, Vector2.zero);
                mesh.AddVert(b + side, tint, Vector2.zero);
                mesh.AddVert(b - side, tint, Vector2.zero);
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first, first + 2, first + 3);
            }
            for (int i = 0; i < 4; i++)
            {
                Vector2 axis = i == 0 ? Vector2.up : i == 1 ? Vector2.down : i == 2 ? Vector2.right : Vector2.left;
                Tick(axis, .21f, .1f, outline);
                Tick(axis, .103f, 0, Color.white);
            }
        }
    }
}
