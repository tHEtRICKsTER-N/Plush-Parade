using UnityEngine;
using UnityEngine.UI;

namespace PlushParade
{
    public sealed class TapSplash : Graphic
    {
        readonly (Vector2 point,float end)[] bursts = new (Vector2,float)[6];
        int cursor;
        bool activeBursts;

        public void Burst(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,screen,null,out var point);
            bursts[cursor] = (point,Time.unscaledTime+.32f);
            cursor = (cursor+1)%bursts.Length;
            activeBursts = true;
            SetVerticesDirty();
        }

        void Update()
        {
            if (activeBursts) SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            activeBursts = false;
            foreach (var burst in bursts)
            {
                float life = (burst.end-Time.unscaledTime)/.32f;
                if (life<=0) continue;
                activeBursts = true;
                float radius = 12+72*(1-life*life);
                var blue = new Color(.22f,.76f,1,life);
                var white = new Color(.94f,1,1,life);
                for (int i=0;i<12;i++)
                {
                    float angle = i*Mathf.PI/6;
                    var dir = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                    var normal = new Vector2(-dir.y,dir.x);
                    var tip = burst.point+dir*radius*(i%2==0 ? 1 : .72f);
                    float size = (i%2==0 ? 10 : 6)*life;
                    int start = mesh.currentVertCount;
                    mesh.AddVert(tip-dir*size*2.7f,blue,Vector2.zero);
                    mesh.AddVert(tip+normal*size,blue,Vector2.zero);
                    mesh.AddVert(tip+dir*size,white,Vector2.zero);
                    mesh.AddVert(tip-normal*size,white,Vector2.zero);
                    mesh.AddTriangle(start,start+1,start+2);
                    mesh.AddTriangle(start,start+2,start+3);
                }
            }
        }
    }
}
