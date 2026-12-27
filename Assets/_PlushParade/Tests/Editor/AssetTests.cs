using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace PlushParade.Tests
{
    public class AssetTests
    {
        [Test]
        public void CataloguePasses()
        {
            var report = LevelChecks.Campaign(Replays.Data);
            Assert.That(report.Errors,Is.Empty,string.Join("\n",report.Errors));
            Assert.That(report.Warnings,Is.Empty,string.Join("\n",report.Warnings));
        }

        [Test]
        public void ConversionCopiesValues()
        {
            var level = Object.Instantiate(Replays.Data.first.level);
            try
            {
                string json = JsonUtility.ToJson(level);
                var copy = level.Convert();
                Assert.That(JsonUtility.ToJson(level),Is.EqualTo(json));
                level.boxes[0].groups.Clear();
                Assert.That(copy.Boxes[0].Groups.Count,Is.EqualTo(2));
                Assert.That(copy.Boxes[0].Port,Is.EqualTo(level.layout.Index(level.layout.docks[0])));
            }
            finally { Object.DestroyImmediate(level); }
        }

        [Test]
        public void ReportsIndependentProblems()
        {
            var level = Object.Instantiate(Replays.Data.first.level);
            var route = Object.Instantiate(level.layout);
            try
            {
                level.layout = route;
                route.slots[0] = route.slots[1];
                route.docks[0].port = route.docks[1].port;
                level.boxes[0].groups[0] = new Row {count=-1};
                level.milliseconds = 0;
                var errors = LevelChecks.Level(level).Errors;
                foreach (string field in new[]{"Interval","Count","Species","port","clearance"})
                    Assert.That(errors.Any(e=>e.Contains(field)),Is.True,field);
                level.layout = null;
                Assert.That(LevelChecks.Level(level).Errors.Any(e=>e.Contains("Missing layout")));
            }
            finally
            {
                Object.DestroyImmediate(route.gameObject);
                Object.DestroyImmediate(level);
            }
        }

        [Test]
        public void CataloguePositionControlsStitch()
        {
            var campaign = Object.Instantiate(Replays.Data);
            try
            {
                (campaign.first.level,campaign.third.level) = (campaign.third.level,campaign.first.level);
                var errors = LevelChecks.Campaign(campaign).Errors;
                Assert.That(errors.Any(e=>e.Contains("MissingStitch")));
                Assert.That(errors.Any(e=>e.Contains("Placement")));
            }
            finally { Object.DestroyImmediate(campaign); }
        }
    }
}
