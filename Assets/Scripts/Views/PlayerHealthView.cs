using UnityEngine;
using CatchAndDecorate.Models;

namespace CatchAndDecorate.Views
{
    public sealed class PlayerHealthView
    {
        static readonly Color Navy = new Color32(35,27,58,242);
        static readonly Color Gold = new Color32(255,213,125,255);
        static readonly Color Pink = new Color32(255,117,151,255);
        readonly Renderer[] parts;
        readonly MaterialPropertyBlock tint = new();
        readonly Font font;
        bool red;
        GUIStyle label;

        public PlayerHealthView(Transform robot)
        {
            parts = robot.GetComponentsInChildren<Renderer>();
            tint.SetColor("_BaseColor", new Color(1,.045f,.07f));
            font = Font.CreateDynamicFontFromOSFont(new[]{"Yu Gothic","Meiryo","MS Gothic"}, 24);
        }

        public void Flash(bool active)
        {
            if (active == red) return;
            red = active;
            foreach (var part in parts)
                if (part) part.SetPropertyBlock(active ? tint : null);
        }

        static void Box(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
        }

        void Text(Rect area, string value, int size, Color color, TextAnchor align)
        {
            label ??= new GUIStyle(GUI.skin.label){font = font, fontStyle = FontStyle.Bold};
            label.fontSize = size;
            label.alignment = align;
            label.normal.textColor = color;
            GUI.color = Color.white;
            GUI.Label(area, value, label);
        }

        static readonly Color Cream = new Color32(255, 243, 220, 255);
        static readonly Color Track = new Color32(87, 63, 91, 255);
        static readonly Color Low = new Color32(255, 80, 63, 255);

        static void Round(float x, float y, float w, float h, float radius, Color color)
        {
            if (w <= 0) return;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture, ScaleMode.StretchToFill,
                true, 0, color, 0, Mathf.Min(radius, w * .5f));
        }

        static void RobotBadge()
        {
            Round(0, 0, 58, 58, 29, Gold);
            Round(2, 2, 54, 54, 27, Navy);
            Round(25, 6, 8, 10, 4, Gold);
            Round(27, 8, 4, 6, 2, Navy);
            Round(28, 14, 2, 5, 1, Gold);
            Round(6, 26, 46, 10, 4, Gold);
            Round(10, 17, 38, 28, 9, Pink);
            Round(13, 20, 32, 22, 8, Cream);
            Round(15, 22, 28, 18, 7, Navy);
            Round(21, 27, 4, 8, 2, Gold);
            Round(33, 27, 4, 8, 2, Gold);
        }

        void DrawGauge(PlayerHealthModel hp)
        {
            float ratio = (float)hp.HP / hp.MaxHP;
            bool danger = ratio <= .25f;
            Round(3, 4, 263, 57, 27, new Color(0,0,0,.25f));
            Round(19, 2, 247, 54, 18, Gold);
            Round(21, 4, 243, 50, 16, Navy);
            RobotBadge();
            Text(new Rect(65, 6, 33, 24), "HP", 14, Gold, TextAnchor.MiddleLeft);
            Text(new Rect(96, 5, 91, 25), $"{hp.HP} / {hp.MaxHP}", 15, Cream, TextAnchor.MiddleLeft);
            Text(new Rect(182, 5, 71, 25), $"残機  {hp.Attempts}", 14, Gold, TextAnchor.MiddleRight);
            Round(65, 31, 187, 15, 7, Track);
            Round(65, 31, 187 * ratio, 15, 7, danger ? Low : Pink);
            Round(69, 33, 187 * ratio - 8, 3, 1.5f, new Color(1,1,1,.42f));
            for (int i = 1; i < 4; i++)
                Round(64.5f + 187 * i / 4f, 31, 1, 15, 0, Navy);
        }

        public void Draw(PlayerHealthModel hp, float gaugeScale, Vector2 margin)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color old = GUI.color;
            Matrix4x4 matrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
            if (scale <= 0) return;
            float size = scale * gaugeScale;
            GUI.matrix = Matrix4x4.TRS(new Vector3(margin.x,margin.y,0) * scale,
                Quaternion.identity, new Vector3(size,size,1));
            DrawGauge(hp);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
            if (hp.Defeated)
            {
                float w = Screen.width / scale, h = Screen.height / scale;
                float x = w/2-185, y = h/2-86;
                Box(new Rect(0,0,w,h),new Color(0.06f,.04f,.12f,.56f));
                Box(new Rect(x,y,370,172),Navy);
                Box(new Rect(x,y,370,4),Gold);
                Text(new Rect(x,y+16,370,54),hp.GameOver ? "ゲームオーバー" : "チャレンジ失敗",
                     29,Color.white,TextAnchor.MiddleCenter);
                Text(new Rect(x,y+67,370,33),hp.GameOver ? "進行をリセットして準備室へ" : $"あと {hp.Attempts} 回挑戦できます",
                     17,Gold,TextAnchor.MiddleCenter);
                Text(new Rect(x,y+105,370,48),"× / P   "+(hp.GameOver ? "最初から" : "リトライ"),
                     21,Pink,TextAnchor.MiddleCenter);
            }
            GUI.matrix = matrix;
            GUI.color = old;
        }

        public void Dispose()
        {
            if (font) Object.Destroy(font);
        }
    }
}
