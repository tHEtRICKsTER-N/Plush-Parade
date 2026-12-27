using System;
using System.Linq;
using PlushParade.Core;

namespace PlushParade
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class PuzzleGenerator
    {
        static readonly string[][] Recipes =
        {
            new[] { "133", "133", "11" },
            new[] { "4411", "5522", "3312", "3551", "4423" },
            new[] { "2341", "3452", "4563", "5114", "6625", "1236" }
        };

        // Each digit represents two toys. Try pair swaps and dock permutations,
        // keeping only variations that still have a winning playthrough.
        static readonly (int tick,string box)[][] Solutions =
        {
            new (int,string)[] { (0,"A"), (0,"B"), (12,"A") },
            new (int,string)[] { (0,"E"), (2,"D"), (4,"C"), (6,"B"), (10,"C"), (14,"A"), (14,"E"), (22,"C"), (32,"E"), (46,"D"), (56,"D") },
            new (int,string)[] { (0,"F"), (1,"E"), (2,"D"), (3,"C"), (4,"B"), (5,"A"), (8,"B"), (8,"F"), (22,"C"), (27,"E"), (42,"B"), (52,"D"), (63,"F"), (73,"C"), (85,"A") }
        };

        public static void Generate(LevelAsset level,int n,int seed)
        {
            var rng = new Random(unchecked(seed*397 ^ n));
            var palette = (Species[])Enum.GetValues(typeof(Species));
            for (int i=palette.Length-1;i>0;i--)
            {
                int j=rng.Next(i+1);
                (palette[i],palette[j])=(palette[j],palette[i]);
            }
            var original = Recipes[n-1];
            for (int attempt=0;attempt<17;attempt++)
            {
                var pairs = original.Select(row=>row.ToCharArray()).ToArray();
                if (attempt<16)
                {
                    int a=rng.Next(pairs.Length), b=(a+rng.Next(1,pairs.Length))%pairs.Length;
                    if (n==1 || rng.Next(3)==0) (pairs[a],pairs[b])=(pairs[b],pairs[a]);
                    else
                    {
                        int i=rng.Next(4), j=rng.Next(4);
                        if (pairs[a][i]==pairs[b][j]) continue;
                        (pairs[a][i],pairs[b][j])=(pairs[b][j],pairs[a][i]);
                    }
                }
                Fill(level,n,pairs.Select(row=>new string(row)).ToArray(),palette);
                if (CanWin(level,n)) return;
            }
            throw new InvalidOperationException($"No winning route for stage {n}.");
        }

        public static bool CanWin(LevelAsset level,int n)
        {
            var definition = level.Convert();
            if (CampaignValidator.Validate(definition,n).Count != 0) return false;
            // The short starter stack can occupy any of the three docks.
            for (int offset=0;offset<(n==1 ? 3 : 1);offset++)
                if (Replay(definition,n,offset)) return true;
            return false;
        }

        static bool Replay(LevelDefinition definition,int n,int offset)
        {
            var game = new GameSession(definition);
            int last=0;
            foreach (var move in Solutions[n-1])
            {
                while (last<move.tick)
                {
                    game.Advance(game.State.Interval);
                    last++;
                }
                string id = offset==0 ? move.box : ((char)('A'+(move.box[0]-'A'+offset)%3)).ToString();
                if (!game.TryRelease(id).Accepted) return false;
            }
            for (int i=0;i<120 && game.State.Result==Status.Playing;i++)
                game.Advance(game.State.Interval);
            return game.State.Result==Status.Won;
        }

        public static void FillOriginal(LevelAsset level,int n) =>
            Fill(level,n,Recipes[n-1],(Species[])Enum.GetValues(typeof(Species)));

        static void Fill(LevelAsset level,int n,string[] pairsByBox,Species[] palette)
        {
            level.boxes.Clear();
            int i = 0;
            foreach (string pairs in pairsByBox)
            {
                var box = new Contents { id = ((char)('A'+i++)).ToString() };
                foreach (char c in pairs)
                {
                    var species = palette[c-'1'];
                    var rows = box.groups;
                    if (rows.Count > 0 && rows.Last().species == species)
                    {
                        var row = rows.Last();
                        row.count += 2;
                        rows[rows.Count-1] = row;
                    }
                    else rows.Add(new Row { species = species, count = 2,
                        link = n == 3 && box.id == "A" && rows.Count == 1 });
                }
                level.boxes.Add(box);
            }
        }
    }
}
