using System;
using System.Linq;
using PlushParade.Core;

namespace PlushParade
{
    /// <summary>
    /// Editor helper supplying starter canonical box layouts and a seedless species-color shuffler
    /// for authoring <see cref="LevelAsset"/> files. Gameplay loads assets directly without seeds.
    /// </summary>
    public static class PuzzleGenerator
    {
        static readonly string[][] Recipes =
        {
            new[] { "133", "133", "11" },
            new[] { "4411", "5522", "3312", "3551", "4423" },
            new[] { "2341", "3452", "4563", "5114", "6625", "1236" }
        };

        /// <summary>Populates <paramref name="level"/> with the built-in canonical recipe for preset 1, 2, or 3.</summary>
        public static void FillOriginal(LevelAsset level, int preset)
        {
            int index = Math.Clamp(preset, 1, Recipes.Length);
            level.route = RouteSpec.Preset(index);
            level.customLayoutPrefab = null;
            level.stitchPolicy = index == 3 ? StitchPolicy.Required : StitchPolicy.None;
            level.boxes.Clear();
            var palette = (Species[])Enum.GetValues(typeof(Species));
            int i = 0;
            foreach (string pairs in Recipes[index - 1])
            {
                var box = new Contents { id = ((char)('A' + i++)).ToString() };
                foreach (char c in pairs)
                {
                    var species = palette[c - '1'];
                    var rows = box.groups;
                    if (rows.Count > 0 && rows.Last().species == species)
                    {
                        var row = rows.Last();
                        row.count += 2;
                        rows[rows.Count - 1] = row;
                    }
                    else
                    {
                        rows.Add(new Row
                        {
                            species = species,
                            count = 2,
                            link = index == 3 && box.id == "A" && rows.Count == 1
                        });
                    }
                }
                level.boxes.Add(box);
            }
        }

        /// <summary>
        /// Remaps species colors inside <paramref name="level"/> using a fresh random permutation.
        /// Uses active toys from <paramref name="catalog"/> when supplied, or the built-in enum otherwise.
        /// </summary>
        public static void ShuffleSpecies(LevelAsset level, ToyCatalog catalog = null)
        {
            if (!level || level.boxes == null) return;
            var used = level.boxes.SelectMany(b => b.groups).Select(g => g.species).Distinct().ToArray();
            var pool = catalog && catalog.Count > 0
                ? catalog.ValidSpecies(activeOnly: true).ToArray()
                : (Species[])Enum.GetValues(typeof(Species));
            if (pool.Length < used.Length)
                pool = used;
            var shuffled = (Species[])pool.Clone();
            var rng = new Random();
            for (int i = shuffled.Length - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }
            for (int b = 0; b < level.boxes.Count; b++)
            {
                var groups = level.boxes[b]?.groups;
                if (groups == null) continue;
                for (int r = 0; r < groups.Count; r++)
                {
                    var row = groups[r];
                    int idx = Array.IndexOf(used, row.species);
                    if (idx >= 0 && idx < shuffled.Length) row.species = shuffled[idx];
                    groups[r] = row;
                }
            }
        }
    }
}
