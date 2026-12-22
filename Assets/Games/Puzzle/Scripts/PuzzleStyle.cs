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
            Danger=Hex("FF4B3E"), Success=Hex("3FCB5E"), Focus=Hex("FF9C49"), Info=Hex("2E9BFF"),
            Cyan=Hex("4DE3E0");
        public static readonly Color[] Valves={Hex("579ACB"),Hex("D96860"),Hex("60B77A"),Hex("E3BD60")};
        public static readonly Font Face=Resources.Load<Font>("GothicA1-Bold");
        // IMGUI texture tints go straight to the linear render target.
        public static readonly Font Display=Resources.Load<Font>("Audiowide-Regular");
        public static readonly Color Glass=new(.043f,.071f,.125f,.8f);
        public static readonly Color Edge=new(.30f,.89f,.88f,.72f);
        static Color Tint(Color color)=>QualitySettings.activeColorSpace==ColorSpace.Linear ? color.linear : color;
        public static void Card(Rect rect,Color color,int radius=19)
        {
            int cut=Mathf.Min(8,(int)rect.height/5);
            void Slice(Rect r,Color c)=>GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Tint(c),0,0);
            var glow=Edge;
            glow.a=.10f;
            Slice(new Rect(rect.x-2,rect.y+cut,rect.width+4,rect.height-2*cut),glow);
            var body=color==Panel || color==Cream ? Glass : color;
            Slice(new Rect(rect.x+1,rect.y+cut,rect.width-2,rect.height-2*cut),body);
            for(int side=0;side<2;side++)
            {
                Slice(new Rect(side==0?rect.x:rect.xMax-1,rect.y+cut,1,rect.height-2*cut),Edge);
                for(int i=0;i<cut;i++)
                {
                    float y=side==0?rect.y+i:rect.yMax-i-1;
                    float x=rect.x+cut-i;
                    float w=rect.width-2*(cut-i);
                    Slice(new Rect(x,y,w,1),i==0?Edge:body);
                    if(i==0)continue;
                    Slice(new Rect(x,y,1,1),Edge);
                    Slice(new Rect(x+w-1,y,1,1),Edge);
                }
            }
        }
    }
}
