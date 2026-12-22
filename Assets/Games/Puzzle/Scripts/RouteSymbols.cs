using UnityEngine;

namespace Semicolon.Games.Puzzle
{
    // One small atlas shared by the HUD and the stationary console.
    internal static class RouteSymbols
    {
        static Texture2D atlas;
        const int Side=96;
        public static int Kind(PuzzleManager game,int cell,bool reveal)
        {
            if(cell==game.Cell.Value)return 1;
            if(cell==game.Destination)return 2;
            return reveal && game.Blocked(cell)?3:0;
        }
        public static Rect UV(int kind)=>new((kind+.01f)/4,.01f,.98f/4,.98f);
        public static Texture2D Atlas
        {
            get
            {
                if(atlas)return atlas;
                atlas=new Texture2D(Side*4,Side,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
                var pixels=new Color32[Side*Side*4];
                for(int k=0;k<4;k++)
                for(int y=0;y<Side;y++)
                for(int x=0;x<Side;x++)
                {
                    float u=(x-47.5f)/48,v=(y-47.5f)/48;
                    float a=Mathf.Abs(u),b=Mathf.Abs(v);
                    Color tint=k==1?PuzzleStyle.Focus:k==2?PuzzleStyle.Success:k==3?PuzzleStyle.Danger:PuzzleStyle.Ink;
                    Color color=PuzzleStyle.Panel;
                    if(new Vector2(Mathf.Max(0,a-.68f),Mathf.Max(0,b-.68f)).sqrMagnitude<.24f*.24f)
                    {
                        color=tint;
                        if(k==0 && a*a+b*b<.015f)color=PuzzleStyle.Cream;
                        if(k==1)
                        {
                            if(Mathf.Max(a,b)<.78f)color=PuzzleStyle.Panel;
                            float r2=u*u+v*v;
                            if(r2<.34f && r2>.13f)color=tint;
                            if(r2<.029f)color=PuzzleStyle.Cream;
                        }
                        if(k==2 && ((u>-.41f && u<-.28f && b<.58f) ||
                          (u>=-.28f && u<.56f && Mathf.Abs(v-.29f)<(.56f-u)*.35f)))color=PuzzleStyle.Panel;
                        if(k==3 && v<.64f-a*1.8f && v>-.51f)
                            color=a<.074f && (v>-.14f && v<.23f || Mathf.Abs(v+.32f)<.07f)?PuzzleStyle.Cream:PuzzleStyle.Panel;
                    }
                    pixels[y*Side*4+k*Side+x]=color;
                }
                atlas.SetPixels32(pixels);
                atlas.Apply(false,true);
                return atlas;
            }
        }
    }
}
