using UnityEngine;

namespace PlushParade
{
    // One moving mesh over the baked tread. Rails and bridges stay on the FBX.
    /// <summary>
    /// Builds and animates a single dynamic conveyor tread mesh with slats, seams, and directional chevrons,
    /// and computes exact riding seat positions synced to the logical slot clock.
    /// </summary>
    internal sealed class MovingBelt
    {
        /// <summary>Number of slats drawn per conveyor slot span.</summary>
        const int Slats = 8;

        /// <summary>Corner bend centerline radius and belt half-width in world units.</summary>
        const float Radius = 2, HalfWidth = .625f;

        /// <summary>Dynamic tread mesh destroyed when the board is disposed.</summary>
        readonly Mesh mesh;

        /// <summary>Reusable vertex buffer overwritten every frame inside <see cref="Draw"/>.</summary>
        readonly Vector3[] vertices;

        /// <summary>Arc-length distance along the rounded rectangle corresponding to each logical slot.</summary>
        readonly float[] marks;

        /// <summary>Half-straight spans (x, z), total loop perimeter, and quarter-turn arc length.</summary>
        readonly float x, z, length, quarter;

        /// <summary>Layout root used to transform local belt coordinates into world space.</summary>
        readonly Transform root;

        /// <summary>Write index into <see cref="vertices"/> during a single mesh rebuild.</summary>
        int cursor;

        /// <summary>Matches logical slot transforms onto the analytical loop and builds static UVs, normals, and triangles.</summary>
        public MovingBelt(BoardLayout layout, Material cotton)
        {
            root = layout.transform;
            x = (layout.size.x-2.6f)*.5f-Radius;
            z = (layout.size.y-14.2f)*.5f-Radius;
            quarter = Mathf.PI*Radius*.5f;
            length = 4*(x+z+quarter);
            int count = layout.slots.Length;
            marks = new float[count+1];

            // Match the logical clock to the existing port positions, even where
            // the spacing between slots varies around a bend.
            var samples = new Vector3[1024];
            for (int i=0;i<samples.Length;i++) samples[i]=Point(length*i/samples.Length,0);
            for (int i=0;i<count;i++)
            {
                var p = layout.slots[i].localPosition;
                float best = float.MaxValue;
                for (int j=0;j<samples.Length;j++)
                {
                    float d = length*j/samples.Length;
                    float error = (samples[j]-p).sqrMagnitude;
                    if (error>=best) continue;
                    best = error;
                    marks[i] = d;
                }
                if (i>0 && marks[i]<marks[i-1]) marks[i]+=length;
            }
            marks[count] = marks[0]+length;

            // Create the child mesh renderer sharing the cotton palette material.
            var go = new GameObject("Moving trays",typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(root,false);
            mesh = new Mesh { name="Conveyor tread" };
            mesh.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = cotton;

            // Pre-allocate normals, palette UVs, and triangle indices once; only vertices change per frame.
            int quads = count*(Slats*2+2);
            vertices = new Vector3[quads*4];
            var normals = new Vector3[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var indices = new int[quads*6];
            for (int q=0;q<quads;q++)
            {
                int k=q*4, j=q*6;
                int part = q%(Slats*2+2);
                // Cotton palette row two contains the chevron, tread and seam swatches.
                float u = part>=Slats*2 ? .0625f : part%2==0 ? .1875f : .3125f;
                for (int i=0;i<4;i++)
                {
                    normals[k+i]=Vector3.up;
                    uv[k+i]=new Vector2(u,.375f);
                }
                indices[j]=k; indices[j+1]=k+1; indices[j+2]=k+2;
                indices[j+3]=k; indices[j+4]=k+2; indices[j+5]=k+3;
            }
            Draw(0);
            mesh.normals=normals;
            mesh.uv=uv;
            mesh.triangles=indices;
            mesh.bounds=new Bounds(Vector3.zero,new Vector3(2*x+6,1,2*z+6));
        }

        /// <summary>Evaluates a local-space position at arc-length <paramref name="d"/> and lateral offset <paramref name="across"/>.</summary>
        Vector3 Point(float d,float across)
        {
            d=Mathf.Repeat(d,length);
            float radius=Radius+across;
            for (int side=0;side<4;side++)
            {
                float w=side%2==0 ? x : z, h=side%2==0 ? z : x;
                if (d<=2*w+quarter)
                {
                    float a=Mathf.Max(0,d-2*w)/Radius;
                    float u=d<=2*w ? d-w : w+radius*Mathf.Sin(a);
                    float v=h+radius*Mathf.Cos(a);
                    return side switch {
                        0=>new Vector3(u,0,v), 1=>new Vector3(v,0,-u),
                        2=>new Vector3(-u,0,-v), _=>new Vector3(-v,0,u)
                    };
                }
                d-=2*w+quarter;
            }
            return new Vector3(-x,0,z+radius);
        }

        /// <summary>Interpolates the arc-length distance between slot <paramref name="slot"/> and the next slot.</summary>
        float Distance(int slot,float t) => Mathf.Lerp(marks[slot],marks[slot+1],t);

        /// <summary>Returns the world-space riding position on top of the tread for a toy in <paramref name="slot"/>.</summary>
        public Vector3 Seat(int slot,float t) =>
            root.TransformPoint(Point(Distance(slot,t),0)+Vector3.up*.258f);

        /// <summary>Writes one vertex at the given arc-length, lateral offset, and surface height.</summary>
        void Edge(float d,float offset,float y=.25f) =>
            vertices[cursor++]=Point(d,offset)+Vector3.up*y;

        /// <summary>Writes a full-width tread quad spanning arc-length interval [<paramref name="a"/>, <paramref name="b"/>].</summary>
        void Strip(float a,float b)
        {
            Edge(a,-HalfWidth); Edge(a,HalfWidth); Edge(b,HalfWidth); Edge(b,-HalfWidth);
        }

        /// <summary>Updates all slat, seam, and chevron vertices for tick interpolation fraction <paramref name="t"/> (0..1).</summary>
        public void Draw(float t)
        {
            cursor=0;
            int count=marks.Length-1;
            for (int i=0;i<count;i++)
            {
                float start=Distance(i,t), end=Distance((i+1)%count,t);
                if (end<start) end+=length;
                float step=(end-start)/Slats;
                // Emit alternating wide tread slats and narrow seam strips.
                for (int j=0;j<Slats;j++)
                {
                    float a=start+j*step, b=a+step;
                    Strip(a,b-.014f);
                    Strip(b-.014f,b);
                }
                // Two arms of the arrow stay centered under their passenger.
                Edge(start-.21f,-.26f,.255f); Edge(start+.04f,0,.255f);
                Edge(start+.19f,0,.255f); Edge(start-.06f,-.26f,.255f);
                Edge(start+.04f,0,.255f); Edge(start-.21f,.26f,.255f);
                Edge(start-.06f,.26f,.255f); Edge(start+.19f,0,.255f);
            }
            mesh.SetVertices(vertices,0,vertices.Length,UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
        }

        /// <summary>Destroys the dynamically allocated conveyor tread mesh.</summary>
        public void Dispose() => Object.Destroy(mesh);
    }
}
