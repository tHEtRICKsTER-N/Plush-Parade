using UnityEngine;
using UnityEngine.UI;

namespace PlushParade
{
    // One vertex stream for the padded face, stitched rim, charge badge and lock.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GarlandButton : MaskableGraphic
    {
        Color cloth, ink;
        bool available, selected, locked, spent;
        public void Style(Color fabric,Color edge,bool active,bool chosen,bool padlock,bool empty)
        {
            if(cloth==fabric && ink==edge && available==active && selected==chosen &&
               locked==padlock && spent==empty) return;
            cloth=fabric; ink=edge;
            available=active; selected=chosen; locked=padlock; spent=empty;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float scale=Mathf.Min(rectTransform.rect.width,rectTransform.rect.height)/200f;
            Vector2 P(float x,float y)=>new Vector2(x,y)*scale;
            void Disk(float x,float y,float r,Color c,Color shade,int sides=40)
            {
                int first=vh.currentVertCount;
                vh.AddVert(P(x,y),Color.Lerp(c,shade,.5f),Vector2.zero);
                for(int i=0;i<sides;i++)
                {
                    float a=i*2*Mathf.PI/sides;
                    float v=Mathf.Sin(a);
                    vh.AddVert(P(x+r*Mathf.Cos(a),y+r*v),Color.Lerp(shade,c,v*.5f+.5f),Vector2.zero);
                    vh.AddTriangle(first,first+1+i,first+1+(i+1)%sides);
                }
            }
            void Line(Vector2 a,Vector2 b,float w,Color c)
            {
                int k=vh.currentVertCount;
                var n=Vector2.Perpendicular((b-a).normalized)*scale*w*.5f;
                vh.AddVert(a-n,c,Vector2.zero); vh.AddVert(a+n,c,Vector2.zero);
                vh.AddVert(b+n,c,Vector2.zero); vh.AddVert(b-n,c,Vector2.zero);
                vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k,k+2,k+3);
            }
            Color cream=new Color32(255,248,220,255);
            Color soft=available?cloth:new Color32(204,192,209,255);
            Color dark=available?ink:new Color32(113,95,132,255);
            if(selected) Disk(0,2,99,cream,new Color32(37,179,163,255));
            Disk(0,-8,91,dark,dark);
            Disk(0,3,91,Color.Lerp(soft,Color.white,.23f),soft);
            Disk(0,3,78,selected?new Color32(198,255,235,255):cream,selected?new Color32(84,224,176,255):soft);
            for(int i=0;i<28;i++)
            {
                float a=i*2*Mathf.PI/28;
                Vector2 At(float t)=>P(82*Mathf.Cos(t),3+82*Mathf.Sin(t));
                Line(At(a),At(a+.135f),3.4f,cream);
            }
            Disk(68,-63,32,cream,cream,24);
            Disk(68,-63,27,dark,dark,24);
            if(!locked || spent) return;
            Disk(-64,-60,28,cream,cream,20);
            Disk(-64,-60,24,dark,dark,20);
            Disk(-64,-55,11,cream,cream,16);
            Disk(-64,-55,6,dark,dark,16);
            Line(P(-64,-56),P(-64,-72),25,cream);
        }
    }
}
