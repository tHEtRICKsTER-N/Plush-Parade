using NUnit.Framework;
using UnityEngine;

namespace PlushParade.Tests
{
    public class FrontEndTests
    {
        [TestCase(60,120,60)]
        [TestCase(120,90,60)]
        [TestCase(120,120,120)]
        [TestCase(90,60,90)]
        [TestCase(90,30,30)]
        [TestCase(0,120,60)]
        [TestCase(120,0,60)]
        public void RateMatchesActiveRefresh(int hz,int saved,int expected)
        {
            Assert.AreEqual(expected,FrameRatePolicy.Resolve(hz,saved));
        }

        [TestCase("Bear")]
        [TestCase("Curtain")]
        [TestCase("Workshop")]
        [TestCase("Logo")]
        public void MenuArtLoads(string name)
        {
            Assert.IsNotNull(Resources.Load<Texture2D>("ParadeUI/"+name));
        }

        [Test]
        public void UnlockAndReplayPreserveTheRightSeed()
        {
            string[] keys={"Parade.Stage","Parade.Seed","Parade.Completed"};
            var saved=System.Array.ConvertAll(keys,k=>PlayerPrefs.HasKey(k) ? (int?)PlayerPrefs.GetInt(k) : null);
            try
            {
                CampaignSave.Begin(427);
                CampaignSave.Win(1,427);
                CampaignSave.Win(1,427);
                CampaignSave.Win(2,99);
                Assert.AreEqual(2,CampaignSave.Level);
                Assert.AreEqual(427,CampaignSave.Seed);
                CampaignSave.Win(2,427);
                CampaignSave.Win(3,427);
                Assert.IsTrue(CampaignSave.Finished);
                CampaignSave.Begin(321);
                Assert.IsFalse(CampaignSave.Finished);
                Assert.IsTrue(CampaignSave.Completed);
                Assert.AreEqual(1,CampaignSave.Level);
                Assert.AreEqual(321,CampaignSave.Seed);
            }
            finally
            {
                for(int i=0;i<keys.Length;i++)
                    if(saved[i].HasValue) PlayerPrefs.SetInt(keys[i],saved[i].Value);
                    else PlayerPrefs.DeleteKey(keys[i]);
                PlayerPrefs.Save();
            }
        }
    }
}
