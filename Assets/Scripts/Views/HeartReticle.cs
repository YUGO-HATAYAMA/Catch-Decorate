using UnityEngine;
using UnityEngine.UI;

namespace CatchAndDecorate.Views
{
    // A hollow heart with a pinpoint at the exact screen centre.
    public sealed class HeartReticle : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            const int segments = 64;
            Rect rect = rectTransform.rect;
            float radius = Mathf.Min(rect.width, rect.height) * 0.45f;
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
                    Vector2 dir = circle ? new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) : Point(i);
                    int index = mesh.currentVertCount;
                    mesh.AddVert(rect.center + dir * (radius * inner), tint, Vector2.zero);
                    mesh.AddVert(rect.center + dir * (radius * outer), tint, Vector2.zero);
                    if (i == 0) continue;
                    mesh.AddTriangle(index-2, index-1, index);
                    mesh.AddTriangle(index, index-1, index+1);
                }
            }

            Color32 outline = new Color32(5, 19, 53, 255);
            Band(.53f, 1.08f, outline);
            Band(.61f, 1f, Color.white);
            Band(.67f, .94f, color);
            Band(0, .16f, outline, true);
            Band(0, .09f, Color.white, true);
        }
    }
}
