using UnityEngine;
using UnityEngine.UI;

namespace JJM.Shop
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ShopComicArt : MaskableGraphic
    {
        public enum Style { Card, Badge, Purchase, Heading, Wallet, Close }
        public Style style;
        public int icon;
        public bool highlighted;
        static readonly Color Black = new Color32(12,11,15,255);
        static readonly Color Honey = new Color32(255,210,45,255);
        static readonly Color Flame = new Color32(255,68,24,255);
        static readonly Color[] Palette = {
            new Color32(255,89,50,255), new Color32(255,196,26,255),
            new Color32(44,211,255,255), new Color32(73,241,167,255)
        };

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            void Draw(Color left, Color right, params float[] pts)
            {
                int k=mesh.currentVertCount;
                for(int j=0;j<pts.Length;j+=2)
                {
                    float x=pts[j]*.01f, y=pts[j+1]*.01f;
                    mesh.AddVert(new Vector2(rect.xMin+x*rect.width,rect.yMax-y*rect.height),
                        Color.Lerp(left,right,x)*color, Vector2.zero);
                    if(j>=4) mesh.AddTriangle(k,k+j/2-1,k+j/2);
                }
            }
            void Flat(Color c, params float[] pts) => Draw(c,c,pts);
            void Line(float x,float y,float u,float v,float w,Color c)
            {
                var n=new Vector2(y-v,u-x).normalized*w*.5f;
                Flat(c,x+n.x,y+n.y,u+n.x,v+n.y,u-n.x,v-n.y,x-n.x,y-n.y);
            }
            void Arc(float radius,int count)
            {
                for(int i=0;i<count;i++)
                {
                    float a=i*Mathf.PI/16, b=(i+1)*Mathf.PI/16;
                    Line(50+radius*Mathf.Cos(a),50+radius*Mathf.Sin(a),
                        50+radius*Mathf.Cos(b),50+radius*Mathf.Sin(b),7,Black);
                }
            }
            var white=Color.white;
            if(style==Style.Card)
            {
                Flat(Black,0,4,96,0,100,10,99,92,95,100,1,99);
                Color trim=highlighted?Honey:(Color)new Color32(78,77,86,255);
                Flat(trim,1,4,96,1,99,10,98,90,94,97,2,96);
                Draw(highlighted?new Color32(72,73,80,255):new Color32(41,42,48,255),
                     new Color32(27,26,33,255),2,6,95,3,98,11,97,89,93,95,3,94);
                for(int y=0;y<8;y++)
                    for(int x=0;x<10;x++){
                        float a=93-x*3.2f-y*.8f,b=10+y*6;
                        float r=.66f-x*.05f;
                        Flat(new Color(1,1,1,.125f),a-r,b,a,b-2*r,a+r,b,a,b+2*r);
                    }
                Flat(Black,3,65,51,64,47,90,3,91);
                Flat(Palette[icon],5,92,44,91,43,93,5,94);
            }
            else if(style==Style.Badge)
            {
                Flat(Black,0,30,19,5,80,0,100,29,91,86,39,100,5,83);
                Draw(Palette[icon],Color.Lerp(Palette[icon],white,.28f),6,30,22,11,77,6,94,31,85,78,40,91,11,77);
                Flat(new Color(1,1,1,.55f),11,30,24,14,62,11,27,19);
                if(icon==0){
                    Arc(21,32);
                    Line(50,18,50,39,7,Black);Line(50,61,50,82,7,Black);
                    Line(18,50,39,50,7,Black);Line(61,50,82,50,7,Black);
                }else if(icon==1){
                    for(int x=22;x<=56;x+=17){
                        Flat(Black,x,62,x+6,34,x+15,23,x+19,34,x+13,62);
                        Flat(Black,x-2,66,x+13,66,x+12,72,x-3,72);
                    }
                }else if(icon==2){
                    Arc(23,27);Flat(Black,56,42,79,28,76,53);
                }else{
                    Flat(Black,49,18,75,18,49,56,25,56);
                    Flat(Black,51,43,76,43,31,82);
                }
            }
            else if(style==Style.Heading)
            {
                Flat(Black,1,17,94,3,88,84,25,89,14,99,15,90,0,93);
                Draw(Honey,Flame,4,21,91,8,85,76,1,85);
                Flat(Flame,94,12,98,8,89,76);
                Flat(Honey,99,29,102,27,94,70);
                Flat(Honey,9,80,18,79,11,94);
            }
            else if(style==Style.Wallet){
                Flat(Black,3,10,100,0,95,94,0,100);
                Flat(Honey,5,15,8,14,4,87,2,88);
            }
            else if(style==Style.Close){
                Flat(Black,0,11,87,0,100,83,14,100);
                Flat(Flame,6,16,81,6,93,76,19,91);
            }
            else{
                Flat(Black,4,5,100,0,94,97,0,100);
                Draw(Honey,Flame,6,10,97,5,91,85,2,90);
                Flat(new Color(1,1,1,.6f),7,13,73,9,7,18);
                Flat(Black,90,83,94,58,93,83);
            }
        }
    }
}

