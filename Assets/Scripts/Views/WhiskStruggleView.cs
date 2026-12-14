using CatchAndDecorate.Models;
using UnityEngine;

namespace CatchAndDecorate.Views
{
    public sealed class WhiskStruggleView
    {
        GUIStyle label;
        static readonly Color Cream = new Color32(255, 243, 221, 255);
        static readonly Color Gold = new Color32(255, 202, 71, 255);
        static readonly Color Rose = new Color32(255, 86, 109, 255);

        static void Box(Rect area, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
        }

        void Gauge(string title, float value, Color color, float y)
        {
            GUI.color = Cream;
            GUI.Label(new Rect(5, y, 125, 30), title, label);
            Box(new Rect(135, y + 8, 250, 14), new Color32(116, 86, 99, 255));
            Box(new Rect(135, y + 8, value * 2.5f, 14), color);
        }

        static void DrawDirection(WhiskStruggleModel model)
        {
            var matrix = GUI.matrix;
            var center = new Vector3(205, -45, 0);
            Color arrow = model.Correct ? new Color32(105, 255, 195, 255) : Gold;
            GUI.matrix = matrix * Matrix4x4.Translate(center);
            for (int i = 0; i < 32; i++)
            {
                Box(new Rect(36, -2, 4, 4), Cream);
                GUI.matrix *= Matrix4x4.Rotate(Quaternion.Euler(0, 0, 360f / 32));
            }
            Vector2 target = -model.Pull;
            float angle = Mathf.Atan2(-target.y, target.x) * Mathf.Rad2Deg;
            GUI.matrix = matrix * Matrix4x4.TRS(center, Quaternion.Euler(0, 0, angle), Vector3.one);
            for (int i = 0; i < 2; i++)
            {
                float width = i == 0 ? 11 : 6;
                Color c = i == 0 ? new Color32(46, 21, 48, 255) : arrow;
                Box(new Rect(-4, -width / 2, 35, width), c);
                var shaft = GUI.matrix;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    GUI.matrix = shaft * Matrix4x4.TRS(new Vector3(30, 0), Quaternion.Euler(0, 0, sign * 44), Vector3.one);
                    Box(new Rect(-16, -width / 2, 18, width), c);
                }
                GUI.matrix = shaft;
            }
            GUI.matrix = matrix * Matrix4x4.Translate(center);
            Vector2 dot = model.Stick * 37;
            Box(new Rect(dot.x - 6, -dot.y - 6, 12, 12), Color.black);
            Box(new Rect(dot.x - 4, -dot.y - 4, 8, 8), Color.cyan);
            GUI.matrix = matrix;
        }

        public void Draw(WhiskStruggleModel model, bool escaped)
        {
            if (Event.current.type != EventType.Repaint) return;
            label ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter, fontSize = 18, fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            var old = GUI.matrix;
            var tint = GUI.color;
            float scale = Mathf.Min(Screen.width / 750f, Screen.height / 650f);
            GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width / 2f - 205 * scale, Screen.height * .68f, 0),
                Quaternion.identity, Vector3.one * scale);
            Box(new Rect(0, 0, 410, 109), new Color32(47, 25, 47, 230));
            if (!escaped && !model.Tired) DrawDirection(model);
            const string hint = "左スティックを矢印の方向へ";
            GUI.color = escaped ? Rose : model.Correct ? new Color32(136, 255, 207, 255) : Cream;
            GUI.Label(new Rect(0, 4, 410, 34), escaped ? "逃げられた！" :
                model.Tired ? "疲労完了   R2 で放す" : hint, label);
            Gauge("疲労", model.Fatigue, Gold, 38);
            Gauge("テンション", model.Tension, Rose, 70);
            GUI.color = tint;
            GUI.matrix = old;
        }
    }
}
