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

        public void Draw(PlayerHealthModel hp)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color old = GUI.color;
            Matrix4x4 matrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
            if (scale <= 0) return;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
            Box(new Rect(20,20,270,66),Navy);
            Box(new Rect(20,20,4,66),Gold);
            Text(new Rect(35,24,143,30),$"HP   {hp.HP} / {hp.MaxHP}",17,Color.white,TextAnchor.MiddleLeft);
            Text(new Rect(176,24,101,30),$"残機  {hp.Attempts}",16,Gold,TextAnchor.MiddleRight);
            Box(new Rect(36,57,239,14),new Color32(95,68,97,255));
            Box(new Rect(36,57,239f*hp.HP/hp.MaxHP,14),Pink);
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
