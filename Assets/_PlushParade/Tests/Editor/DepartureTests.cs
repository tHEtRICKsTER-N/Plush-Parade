using System;
using System.Linq;
using NUnit.Framework;
using PlushParade.Core;
using UnityEditor;
using UnityEngine;

namespace PlushParade.Tests
{
    public class DepartureTests
    {
        static GameSession Session(bool linked,int capacity=8) =>
            new(new LevelDefinition(capacity,TimeSpan.FromMilliseconds(180),
                new BoxDefinition("A",0,new Group(Species.Cat,4,linked),new Group(Species.Chick,4)),
                new BoxDefinition("B",1,new Group(Species.Chick,4),new Group(Species.Cat,4))));

        [TestCase(true,8)]
        [TestCase(false,8)]
        [TestCase(false,3)]
        public void OnlyFirstEntryOfEachGroupCalls(bool linked,int capacity)
        {
            var calls=new DepartureCalls();
            var session=Session(linked,capacity);
            Assert.IsTrue(session.TryRelease("A").Accepted);
            Assert.IsFalse(session.TryRelease("A").Accepted);
            foreach (var e in session.DrainEvents()) Assert.IsNull(calls.Consume(e));
            session.Advance(TimeSpan.FromMilliseconds(180*8));
            var events=session.DrainEvents();
            var heard=events.Select(calls.Consume).Where(s=>s.HasValue).Select(s=>s.Value).ToArray();
            CollectionAssert.AreEqual(linked ? new[]{Species.Cat,Species.Chick} : new[]{Species.Cat},heard);
            foreach (var e in events)
            {
                Assert.IsNull(calls.Consume(e));
                Assert.IsNull(new DepartureCalls().Consume(e));
            }
        }

        [Test]
        public void TwoAcceptedBoxesHaveIndependentCalls()
        {
            var session=Session(false);
            var calls=new DepartureCalls();
            Assert.IsTrue(session.TryRelease("A").Accepted);
            Assert.IsTrue(session.TryRelease("B").Accepted);
            session.Advance(TimeSpan.FromMilliseconds(180*8));
            CollectionAssert.AreEquivalent(new[]{Species.Cat,Species.Chick},session.DrainEvents()
                .Select(calls.Consume).Where(x=>x.HasValue).Select(x=>x.Value).ToArray());
        }

        [Test]
        public void AvailableCallsAreShortMonoClips()
        {
            foreach (Species species in Enum.GetValues(typeof(Species)))
            {
                var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(
                    $"Assets/_PlushParade/Audio/Calls/{species}.wav");
                if (species==Species.Bear && !clip) continue;
                Assert.IsNotNull(clip,species.ToString());
                Assert.AreEqual(1,clip.channels);
                Assert.That(clip.length,Is.InRange(.08f,.36f));
            }
        }
    }
}
