using UnityEngine;
namespace Semicolon.Games.Puzzle
{
    public static class PuzzleStyle
    {
        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#"+hex,out var color);
            return color;
        }
        public static readonly Color Cream=Hex("FFF4DC"), Ink=Hex("1E2A4A"), Panel=Hex("0B1220"),
            Danger=Hex("FF4B3E"), Success=Hex("3FCB5E"), Focus=Hex("FFC93C"), Info=Hex("2E9BFF"),
            Cyan=Hex("82E7EF");
        public static readonly Color[] Valves={Info,Danger,Success,Focus};
        public static readonly Font Face=Resources.Load<Font>("Jua");
        // IMGUI texture tints go straight to the linear render target.
        static Color Tint(Color color)=>QualitySettings.activeColorSpace==ColorSpace.Linear ? color.linear : color;
        public static void Card(Rect rect,Color color,int radius=19)
        {
            GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Tint(Ink),0,radius);
            rect.xMin+=4; rect.xMax-=4; rect.yMin+=4; rect.yMax-=4;
            GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Tint(color),0,radius-4);
        }
    }
}
