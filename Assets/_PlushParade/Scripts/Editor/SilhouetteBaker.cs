using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PlushParade.Editor
{
    public static class SilhouetteBaker
    {
        const int Size = 128;
        const string Path = Workshop.Root+"Art/Textures/Silhouettes.png";

        [MenuItem("Plush Parade/Bake Toy Silhouettes")]
        public static void Bake()
        {
            var atlas = new Texture2D(4*Size,2*Size,TextureFormat.RGBA32,false,true);
            try
            {
                for (int i=0;i<7;i++)
                    atlas.SetPixels(i%4*Size,i/4*Size,Size,Size,Tile(Workshop.Model($"T0{i+1}")));
                atlas.Apply();
                File.WriteAllBytes(Path,atlas.EncodeToPNG());
            }
            finally { Object.DestroyImmediate(atlas); }
            AssetDatabase.ImportAsset(Path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(Path);
            importer.sRGBTexture = false;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }

        static Color[] Tile(GameObject model)
        {
            var solid = new bool[Size*Size];
            var inverse = Quaternion.Inverse(Quaternion.Euler(64,0,0));
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                var vertices = mesh.vertices;
                var points = new Vector2[vertices.Length];
                for (int i=0;i<points.Length;i++)
                {
                    var world = filter.transform.TransformPoint(vertices[i]);
                    points[i] = (Vector2)(inverse*(world-Vector3.up*.5f))*(Size/1.5f)
                        +Vector2.one*((Size-1)*.5f);
                }
                var indices = mesh.triangles;
                for (int i=0;i<indices.Length;i+=3)
                {
                    var a=points[indices[i]];
                    var b=points[indices[i+1]];
                    var c=points[indices[i+2]];
                    var lo=Vector2Int.CeilToInt(Vector2.Min(a,Vector2.Min(b,c)));
                    var hi=Vector2Int.FloorToInt(Vector2.Max(a,Vector2.Max(b,c)));
                    if (lo.x<0 || lo.y<0 || hi.x>=Size || hi.y>=Size)
                        throw new System.InvalidOperationException(model.name+" exceeds the silhouette tile.");
                    for (int y=lo.y;y<=hi.y;y++)
                    for (int x=lo.x;x<=hi.x;x++)
                    {
                        var p=new Vector2(x,y);
                        float u=Cross(b-a,p-a),v=Cross(c-b,p-b),w=Cross(a-c,p-c);
                        if ((u>=0 && v>=0 && w>=0)||(u<=0 && v<=0 && w<=0))
                            solid[y*Size+x]=true;
                    }
                }
            }

            // Only the background connected to the border can receive ink.
            var outside = new bool[solid.Length];
            var queue = new Queue<int>();
            void Visit(int i)
            {
                if (solid[i] || outside[i]) return;
                outside[i]=true;
                queue.Enqueue(i);
            }
            Visit(0);
            while (queue.Count>0)
            {
                int i=queue.Dequeue();
                if (i%Size>0) Visit(i-1);
                if (i%Size<Size-1) Visit(i+1);
                if (i>=Size) Visit(i-Size);
                if (i<solid.Length-Size) Visit(i+Size);
            }

            // Signed distance in texels. Only search near the contour.
            var pixels = new Color[solid.Length];
            for (int i=0;i<solid.Length;i++)
            {
                int x=i%Size,y=i/Size;
                int nearest=100;
                for (int dy=Mathf.Max(-10,-y);dy<=Mathf.Min(10,Size-1-y);dy++)
                for (int dx=Mathf.Max(-10,-x);dx<=Mathf.Min(10,Size-1-x);dx++)
                    if (outside[i+dy*Size+dx]!=outside[i])
                        nearest=Mathf.Min(nearest,dx*dx+dy*dy);
                float d=(Mathf.Sqrt(nearest)-.5f)*(outside[i]?1:-1);
                pixels[i]=new Color(.5f+d/20,0,0,1);
            }
            return pixels;
        }

        static float Cross(Vector2 a,Vector2 b) => a.x*b.y-a.y*b.x;
    }
}
