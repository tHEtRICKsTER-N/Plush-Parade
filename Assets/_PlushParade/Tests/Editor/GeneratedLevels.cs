using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace PlushParade.Tests
{
    public class GeneratedLevels
    {
        [TestCase(1,14,3)]
        [TestCase(2,22,5)]
        [TestCase(3,20,6)]
        public void GeneratesPlayableBoards(int stage,int capacity,int boxes)
        {
            var level = ScriptableObject.CreateInstance<LevelAsset>();
            level.layout = RouteBuilder.Build(stage,code=>new GameObject(code));
            try
            {
                Assert.AreEqual(capacity,level.layout.slots.Length);
                Assert.AreEqual(boxes,level.layout.docks.Length);
                var variants = new System.Collections.Generic.HashSet<string>();
                for (int seed=1;seed<=32;seed++)
                {
                    PuzzleGenerator.Generate(level,stage,seed);
                    Assert.IsEmpty(LevelChecks.Level(level).Errors);
                    Assert.IsTrue(PuzzleGenerator.CanWin(level,stage));
                    string Snapshot() => string.Join("|",level.boxes.Select(b=>JsonUtility.ToJson(b)));
                    var board = Snapshot();
                    variants.Add(board);
                    PuzzleGenerator.Generate(level,stage,seed);
                    Assert.AreEqual(board,Snapshot());
                }
                Assert.Greater(variants.Count,8);
            }
            finally
            {
                Object.DestroyImmediate(level.layout.gameObject);
                Object.DestroyImmediate(level);
            }
        }
    }
}
