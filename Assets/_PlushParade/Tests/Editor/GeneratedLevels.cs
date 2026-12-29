using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace PlushParade.Tests
{
    public class GeneratedLevels
    {
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void ToolsPreserveGeneratedReplay(int stage)
        {
            var level=ScriptableObject.CreateInstance<LevelAsset>();
            level.layout=RouteBuilder.Build(stage,code=>new GameObject(code));
            try
            {
                foreach(int seed in new[]{1,7,13,32,427})
                {
                    PuzzleGenerator.Generate(level,stage,seed);
                    var a=new Core.GameSession(level.Convert());
                    var b=new Core.GameSession(level.Convert());
                    a.Refill(32);
                    b.Refill(32);
                    var hint=a.Use(Core.Tool.Hint);
                    Assert.True(hint.Accepted,$"Seed {seed}");
                    Assert.AreEqual(hint.Target,b.Use(Core.Tool.Hint).Target);
                    Assert.True(a.State.Preview(hint.Target).Accepted);
                    Assert.Zero(a.State.Tick);
                    var id=a.State.Boxes.First(x=>a.Eligible(Core.Tool.Thimble,x)).Id;
                    Assert.True(a.Use(Core.Tool.Thimble,id).Accepted);
                    Assert.True(b.Use(Core.Tool.Thimble,id).Accepted);
                    a.Refill();
                    var preview=a.Use(Core.Tool.Spyglass);
                    foreach(var frame in preview.Frames.Skip(1))
                    {
                        b.Advance(b.State.Interval);
                        Assert.AreEqual(frame.Tick,b.State.Tick);
                        CollectionAssert.AreEqual(frame.Slots,b.State.Slots);
                        CollectionAssert.AreEqual(frame.Boxes.Select(x=>x.Count),b.State.Boxes.Select(x=>x.Count));
                    }
                    Assert.Zero(a.State.Tick);
                    Assert.AreEqual(1,a.State.Pending);
                    Assert.True(PuzzleGenerator.CanWin(level,stage));
                }
            }
            finally
            {
                Object.DestroyImmediate(level.layout.gameObject);
                Object.DestroyImmediate(level);
            }
        }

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
