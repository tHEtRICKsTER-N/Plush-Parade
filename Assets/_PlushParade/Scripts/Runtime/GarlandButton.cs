using UnityEngine;
using UnityEngine.UI;

namespace PlushParade
{
    // One vertex stream for the padded face, stitched rim, charge badge and lock.
    /// <summary>
    /// Procedural UI graphic rendering a padded cloth button with dashed stitching, charge pill, and optional padlock.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GarlandButton : MaskableGraphic
    {
        /// <summary>Current fabric base tint and outline/badge ink color.</summary>
        Color cloth, ink;

        /// <summary>Cached visual state flags used to skip unnecessary mesh rebuilds.</summary>
        bool available, selected, locked, spent;

        /// <summary>Updates the button palette and state badges, marking the mesh dirty only when values change.</summary>
        public void Style(Color fabric,Color edge,bool active,bool chosen,bool padlock,bool empty)
        {
            // Skip vertex rebuild when nothing changed visually.
            if(cloth==fabric && ink==edge && available==active && selected==chosen &&
               locked==padlock && spent==empty) return;
            cloth=fabric; ink=edge;
            available=active; selected=chosen; locked=padlock; spent=empty;
            SetVerticesDirty();
        }

        /// <summary>Generates layered disks, dashed stitch lines, charge badge, and padlock geometry in UI coordinates.</summary>
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float scale=Mathf.Min(rectTransform.rect.width,rectTransform.rect.height)/200f;
            // Local helper converts 200-unit design space coordinates into actual RectTransform pixels.
            Vector2 P(float x,float y)=>new Vector2(x,y)*scale;

            // Local helper draws a vertically shaded circular fan.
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

            // Local helper emits an oriented quad segment used for stitches and the padlock body.
            void Line(Vector2 a,Vector2 b,float w,Color c)
            {
                int k=vh.currentVertCount;
                var n=Vector2.Perpendicular((b-a).normalized)*scale*w*.5f;
                vh.AddVert(a-n,c,Vector2.zero); vh.AddVert(a+n,c,Vector2.zero);
                vh.AddVert(b+n,c,Vector2.zero); vh.AddVert(b-n,c,Vector2.zero);
                vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k,k+2,k+3);
            }

            // Choose active pastel colors or muted lavender tones when unavailable.
            Color cream=new Color32(255,248,220,255);
            Color soft=available?cloth:new Color32(204,192,209,255);
            Color dark=available?ink:new Color32(113,95,132,255);

            // Draw optional selection halo, drop shadow, padded outer rim, and inner button dish.
            if(selected) Disk(0,2,99,cream,new Color32(37,179,163,255));
            Disk(0,-8,91,dark,dark);
            Disk(0,3,91,Color.Lerp(soft,Color.white,.23f),soft);
            Disk(0,3,78,selected?new Color32(198,255,235,255):cream,selected?new Color32(84,224,176,255):soft);

            // Draw 28 evenly spaced cream dash stitches around the rim.
            for(int i=0;i<28;i++)
            {
                float a=i*2*Mathf.PI/28;
                Vector2 At(float t)=>P(82*Mathf.Cos(t),3+82*Mathf.Sin(t));
                Line(At(a),At(a+.135f),3.4f,cream);
            }

            // Draw the bottom-right charge count badge.
            Disk(68,-63,32,cream,cream,24);
            Disk(68,-63,27,dark,dark,24);

            // Draw the bottom-left padlock icon only when locked and not yet spent.
            if(!locked || spent) return;
            Disk(-64,-60,28,cream,cream,20);
            Disk(-64,-60,24,dark,dark,20);
            Disk(-64,-55,11,cream,cream,16);
            Disk(-64,-55,6,dark,dark,16);
            Line(P(-64,-56),P(-64,-72),25,cream);
        }
    }
}
