using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PlushParade.Editor
{
    /// <summary>
    /// Editor baker rasterizing every toy in <see cref="ToyCatalog"/> into a dynamic linear
    /// signed-distance silhouette atlas (4 columns × N rows) and updating Silhouette.mat properties.
    /// </summary>
    public static class SilhouetteBaker
    {
        /// <summary>Resolution (pixels per side) of each species tile in the dynamic atlas.</summary>
        const int Size = 128;

        /// <summary>Output PNG path for the baked silhouette atlas texture.</summary>
        const string AtlasPath = Workshop.Root + "Art/Textures/Silhouettes.png";

        /// <summary>Material updated with the baked atlas grid dimensions.</summary>
        const string MaterialPath = Workshop.Root + "Art/Materials/Silhouette.mat";

        /// <summary>Projects all catalog toy prefabs (or T01..T07 fallback) into a dynamic linear atlas PNG.</summary>
        [MenuItem("Plush Parade/Bake Toy Silhouettes")]
        public static void Bake()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ToyCatalog>(ToyCatalog.DefaultPath);
            var models = new List<GameObject>();
            if (catalog && catalog.Count > 0)
            {
                foreach (var toy in catalog.toys)
                    models.Add(toy ? toy.prefab : null);
            }
            else
            {
                for (int i = 0; i < 7; i++)
                    models.Add(Workshop.Model($"T0{i + 1}"));
            }

            int cols = ToyCatalog.AtlasColumns;
            int rows = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(1, models.Count) / (float)cols));
            int atlasW = cols * Size;
            int atlasH = rows * Size;

            var atlas = new Texture2D(atlasW, atlasH, TextureFormat.RGBA32, false, true);
            try
            {
                var clear = new Color[atlasW * atlasH];
                for (int k = 0; k < clear.Length; k++) clear[k] = new Color(1, 0, 0, 1);
                atlas.SetPixels(clear);
                for (int i = 0; i < models.Count; i++)
                {
                    if (!models[i]) continue;
                    atlas.SetPixels(i % cols * Size, i / cols * Size, Size, Size, Tile(models[i]));
                }
                atlas.Apply();
                File.WriteAllBytes(AtlasPath, atlas.EncodeToPNG());
            }
            finally { Object.DestroyImmediate(atlas); }

            // Import as linear data with clamping and no mipmaps so shader distance thresholds stay crisp.
            AssetDatabase.ImportAsset(AtlasPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(AtlasPath);
            importer.sRGBTexture = false;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();

            // Sync grid dimensions directly onto Silhouette.mat so shader UVs match any number of toys.
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat)
            {
                mat.SetFloat("_Cols", cols);
                mat.SetFloat("_Rows", rows);
                mat.SetFloat("_AtlasWidth", atlasW);
                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssetIfDirty(mat);
            }
        }

        /// <summary>Rasterizes a toy model from the 64-degree camera angle and computes its exterior signed distance field.</summary>
        static Color[] Tile(GameObject model)
        {
            var solid = new bool[Size * Size];
            var inverse = Quaternion.Inverse(Quaternion.Euler(64, 0, 0));

            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                if (!mesh) continue;
                var vertices = mesh.vertices;
                var points = new Vector2[vertices.Length];
                for (int i = 0; i < points.Length; i++)
                {
                    var world = filter.transform.TransformPoint(vertices[i]);
                    points[i] = (Vector2)(inverse * (world - Vector3.up * .5f)) * (Size / 1.5f)
                        + Vector2.one * ((Size - 1) * .5f);
                }
                var indices = mesh.triangles;
                for (int i = 0; i < indices.Length; i += 3)
                {
                    var a = points[indices[i]];
                    var b = points[indices[i + 1]];
                    var c = points[indices[i + 2]];
                    var lo = Vector2Int.CeilToInt(Vector2.Min(a, Vector2.Min(b, c)));
                    var hi = Vector2Int.FloorToInt(Vector2.Max(a, Vector2.Max(b, c)));
                    lo.x = Mathf.Max(0, lo.x); lo.y = Mathf.Max(0, lo.y);
                    hi.x = Mathf.Min(Size - 1, hi.x); hi.y = Mathf.Min(Size - 1, hi.y);
                    for (int y = lo.y; y <= hi.y; y++)
                    for (int x = lo.x; x <= hi.x; x++)
                    {
                        var p = new Vector2(x, y);
                        float u = Cross(b - a, p - a), v = Cross(c - b, p - b), w = Cross(a - c, p - c);
                        if ((u >= 0 && v >= 0 && w >= 0) || (u <= 0 && v <= 0 && w <= 0))
                            solid[y * Size + x] = true;
                    }
                }
            }

            var outside = new bool[solid.Length];
            var queue = new Queue<int>();
            void Visit(int i)
            {
                if (solid[i] || outside[i]) return;
                outside[i] = true;
                queue.Enqueue(i);
            }
            Visit(0);
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                if (i % Size > 0) Visit(i - 1);
                if (i % Size < Size - 1) Visit(i + 1);
                if (i >= Size) Visit(i - Size);
                if (i < solid.Length - Size) Visit(i + Size);
            }

            var pixels = new Color[solid.Length];
            for (int i = 0; i < solid.Length; i++)
            {
                int x = i % Size, y = i / Size;
                int nearest = 100;
                for (int dy = Mathf.Max(-10, -y); dy <= Mathf.Min(10, Size - 1 - y); dy++)
                for (int dx = Mathf.Max(-10, -x); dx <= Mathf.Min(10, Size - 1 - x); dx++)
                    if (outside[i + dy * Size + dx] != outside[i])
                        nearest = Mathf.Min(nearest, dx * dx + dy * dy);
                float d = (Mathf.Sqrt(nearest) - .5f) * (outside[i] ? 1 : -1);
                pixels[i] = new Color(.5f + d / 20, 0, 0, 1);
            }
            return pixels;
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    }
}
