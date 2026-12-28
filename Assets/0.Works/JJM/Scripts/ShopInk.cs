using UnityEngine;
using UnityEngine.UI;

namespace JJM.Shop
{
    public sealed class ShopInk : MaskableGraphic
    {
        public enum Shape { Side, Badge, Meter, Slash }
        public Shape shape;
        public int steps = 5;
        public int filled;
        static readonly Color32 Pink = new(247, 20, 133, 255);
        static readonly Color32 Orange = new(255, 125, 22, 255);
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color top, Color bottom)
            {
                int k = vh.currentVertCount;
                vh.AddVert(a,top*color,Vector2.zero);
                vh.AddVert(b,top*color,Vector2.zero);
                vh.AddVert(c,bottom*color,Vector2.zero);
                vh.AddVert(d,bottom*color,Vector2.zero);
                vh.AddTriangle(k,k+1,k+2); vh.AddTriangle(k,k+2,k+3);
            }
            void Strip(float x,float y,float w,float h,float skew,Color a,Color b)
                => Quad(new(x+skew,y+h),new(x+w+skew,y+h),new(x+w,y),new(x,y),a,b);
            if(shape==Shape.Meter)
            {
                int count=Mathf.Clamp(steps,1,50);
                float pitch=(r.width-5)/count;
                for(int i=0;i<count;i++){
                    Color empty=new Color32(107,104,123,185);
                    float h=r.height*(.35f+.65f*(i+1)/count);
                    Strip(r.xMin+i*pitch,r.yMin,pitch*.8f,h,h*.13f,i<filled?Pink:empty,i<filled?Orange:empty);
                }
            }
            else if(shape==Shape.Badge)
                Strip(r.xMin,r.yMin,r.width-9,r.height,9,Pink,Orange);
            else if(shape==Shape.Slash)
            {
                for(int i=0;i<3;i++){
                    float x=r.xMin+i*17;
                    Quad(new(x+38,r.yMax-i*6),new(x+26,5),new(x,r.yMin+i*5),new(x+14,0),Pink,Pink);
                }
            }
            else
            {
                float skew=r.height*.215f;
                Quad(new(r.xMin+skew,r.yMax),r.max,new(r.xMax,r.yMin),r.min,Pink,Orange);
                for(int j=0;j<Mathf.FloorToInt(r.height/76);j++){
                    float y=r.yMax-38-j*76;
                    for(int i=0;i<r.width/76;i++){
                        float x=r.xMax-30-i*76-(j%2)*21;
                        if(x<r.xMin+skew*(y-r.yMin)/r.height+27) continue;
                        var center=new Vector2(x,y);
                        int kind=(i+3*j+j/2)%4;
                        var ink=new Color(1,1,1,.55f);
                        void Line(Vector2 a,Vector2 b){
                            var n=Vector2.Perpendicular(b-a).normalized*2;
                            Quad(a+n,b+n,b-n,a-n,ink,ink);
                        }
                        if(kind==0){
                            Line(center+new Vector2(-10,-10),center+new Vector2(10,10));
                            Line(center+new Vector2(-10,10),center+new Vector2(10,-10));
                        }else{
                            int n=kind==1?24:kind==2?3:4;
                            Vector2 Point(int t){
                                float a=t*2*Mathf.PI/n+.22f+(n==4?.785f:0);
                                return center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(n==24?13:16);
                            }
                            for(int t=0;t<n;t++)Line(Point(t),Point(t+1));
                        }
                    }
                }
            }
        }
    }
}
