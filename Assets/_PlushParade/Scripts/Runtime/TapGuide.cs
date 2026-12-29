using UnityEngine;
using UnityEngine.UI;

namespace PlushParade
{
    // Draw the glove and expanding contact ring in canvas units.
    public sealed class TapGuide : Graphic
    {
        // Target selection uses a continuous halo without the tutorial glove.
        public bool ringOnly;
        public Color accent = new Color32(96,255,210,255);
        float elapsed;

        protected override void OnEnable()
        {
            base.OnEnable();
            elapsed=0;
        }

        void Update()
        {
            elapsed+=Time.unscaledDeltaTime;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float phase=Mathf.Repeat(elapsed,1.32f);
            if(ringOnly)
            {
                float wave=.5f+.5f*Mathf.Cos(phase*(2*Mathf.PI/1.32f));
                float radius=54+9*wave;
                Ring(mesh,radius-6,19,new Color32(52,26,69,220));
                Ring(mesh,radius,8,accent);
                Ring(mesh,radius+15+wave*16,5,new Color(1,1,.85f,1-wave));
                return;
            }
            float press=Mathf.SmoothStep(0,1,phase/.32f)*(1-Mathf.SmoothStep(0,1,(phase-.43f)/.4f));
            float pulse=Mathf.Clamp01((phase-.27f)/.71f);
            if (pulse>0 && pulse<1)
            {
                float radius=Mathf.Lerp(14,84,Mathf.Sqrt(pulse));
                var tint=new Color(1,.96f,.75f,1-pulse);
                for (int i=0;i<=48;i++)
                {
                    float a=i*Mathf.PI/24;
                    var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                    int k=mesh.currentVertCount;
                    mesh.AddVert(d*radius,tint,Vector2.zero);
                    mesh.AddVert(d*(radius+8*(1-pulse)),tint,Vector2.zero);
                    if (i==0) continue;
                    mesh.AddTriangle(k-2,k,k-1);
                    mesh.AddTriangle(k-1,k,k+1);
                }
            }

            Vector2 Point(float x,float y) =>
                new Vector2(21*(1-press),-30*(1-press))+
                new Vector2(x*.91f-y*.415f,x*.415f+y*.91f)*(1-.12f*press);

            void Pill(float x,float y,float dy,float radius,Color32 tint)
            {
                int k=mesh.currentVertCount;
                mesh.AddVert(Point(x,y-dy*.5f),tint,Vector2.zero);
                for (int i=0;i<22;i++)
                {
                    float a=(i%11)*Mathf.PI/10+(i>=11 ? Mathf.PI : 0);
                    mesh.AddVert(Point(x+Mathf.Cos(a)*radius,y+Mathf.Sin(a)*radius-(i>=11 ? dy : 0)),tint,Vector2.zero);
                    mesh.AddTriangle(k,k+1+(i+1)%22,k+1+i);
                }
            }
            var ink=new Color32(65,42,87,255);
            for (int pass=0;pass<2;pass++)
            {
                var fill=pass==0 ? ink : new Color32(255,251,238,255);
                float pad=pass==0 ? 6 : 0;
                Pill(17,-80,9,37+pad,fill);
                Pill(0,-11,66,12+pad,fill);
                Pill(20,-53,28,11+pad,fill);
                Pill(38,-59,23,10+pad,fill);
                Pill(52,-70,15,9+pad,fill);
                Pill(-17,-75,17,14+pad,fill);
            }
            Pill(19,-121,4,17,ink);
            Pill(19,-121,4,12,new Color32(255,159,175,255));
        }

        static void Ring(VertexHelper mesh,float radius,float width,Color color)
        {
            for(int i=0;i<=48;i++)
            {
                float angle=i*Mathf.PI/24;
                var axis=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                int k=mesh.currentVertCount;
                mesh.AddVert(axis*radius,color,Vector2.zero);
                mesh.AddVert(axis*(radius+width),color,Vector2.zero);
                if(i==0) continue;
                mesh.AddTriangle(k-2,k,k-1);
                mesh.AddTriangle(k-1,k,k+1);
            }
        }
    }
}
