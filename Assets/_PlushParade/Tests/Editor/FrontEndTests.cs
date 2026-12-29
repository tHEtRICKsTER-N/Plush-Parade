using NUnit.Framework;
using UnityEngine;

namespace PlushParade.Tests
{
    /// <summary>
    /// Edit Mode tests for mobile frame-rate resolution, Resources menu artwork loading,
    /// and dynamic N-level campaign save progression.
    /// </summary>
    public class FrontEndTests
    {
        [TestCase(60, 120, 60)]
        [TestCase(120, 90, 60)]
        [TestCase(120, 120, 120)]
        [TestCase(90, 60, 90)]
        [TestCase(90, 30, 30)]
        [TestCase(0, 120, 60)]
        [TestCase(120, 0, 60)]
        public void RateMatchesActiveRefresh(int hz, int saved, int expected)
        {
            Assert.AreEqual(expected, FrameRatePolicy.Resolve(hz, saved));
        }

        [TestCase("Bear")]
        [TestCase("Curtain")]
        [TestCase("Workshop")]
        [TestCase("Logo")]
        public void MenuArtLoads(string name)
        {
            Assert.IsNotNull(Resources.Load<Texture2D>("ParadeUI/" + name));
        }

        [Test]
        public void UnlockReplayAndAddedLevelsAdaptAutomatically()
        {
            string[] keys = { "Parade.Stage", "Parade.Completed" };
            var saved = System.Array.ConvertAll(keys, k => PlayerPrefs.HasKey(k) ? (int?)PlayerPrefs.GetInt(k) : null);
            try
            {
                CampaignSave.Begin();
                CampaignSave.Win(1, 3);
                CampaignSave.Win(1, 3); // duplicate win ignored
                Assert.AreEqual(2, CampaignSave.Level(3));
                CampaignSave.Win(2, 3);
                CampaignSave.Win(3, 3);
                Assert.IsTrue(CampaignSave.IsFinished(3));
                Assert.IsTrue(CampaignSave.Completed);

                // Adding a 4th level unlocks Level 4 immediately for a player who finished 3 levels.
                Assert.IsFalse(CampaignSave.IsFinished(4));
                Assert.AreEqual(4, CampaignSave.Level(4));
                CampaignSave.Win(4, 4);
                Assert.IsTrue(CampaignSave.IsFinished(4));

                // Replay resets back to Level 1 while preserving Completed.
                CampaignSave.Begin();
                Assert.IsFalse(CampaignSave.IsFinished(4));
                Assert.IsTrue(CampaignSave.Completed);
                Assert.AreEqual(1, CampaignSave.Level(4));
            }
            finally
            {
                for (int i = 0; i < keys.Length; i++)
                    if (saved[i].HasValue) PlayerPrefs.SetInt(keys[i], saved[i].Value);
                    else PlayerPrefs.DeleteKey(keys[i]);
                PlayerPrefs.Save();
            }
        }
    }
}
