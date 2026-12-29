using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Tool=PlushParade.Core.Tool;

namespace PlushParade.Tests
{
    public class GarlandTests
    {
        [TestCase(Tool.Hint,2,false)]
        [TestCase(Tool.Thimble,2,false)]
        [TestCase(Tool.Scissors,2,false)]
        [TestCase(Tool.Spyglass,2,true)]
        [TestCase(Tool.Stopper,3,true)]
        public void CatalogMatchesArtworkAndProgression(Tool tool,int level,bool experimental)
        {
            var catalog=AssetDatabase.LoadAssetAtPath<PowerUpCatalog>("Assets/_PlushParade/PowerUps/Catalog.asset");
            Assert.AreEqual(5,catalog.tools.Length);
            var entry=catalog.Find(tool);
            Assert.AreEqual(level,entry.stage);
            Assert.AreEqual(experimental,entry.experimental);
            Assert.AreEqual(1,entry.charges);
            Assert.IsNotNull(entry.icon);
            Assert.AreEqual(256,entry.icon.texture.width);
            var parts=entry.model.GetComponentsInChildren<MeshFilter>();
            Assert.AreEqual(tool==Tool.Scissors?3:1,parts.Length);
            int vertices=0;
            foreach(var part in parts)
            {
                Assert.AreEqual("Stylized/Stylized Lit",part.GetComponent<MeshRenderer>().sharedMaterial.shader.name);
                vertices+=part.sharedMesh.vertexCount;
            }
            Assert.Less(vertices,16000);
        }

        [Test]
        public void StitchedFaceCreatesItsCanvasRenderer()
        {
            var face=new GameObject("Test",typeof(RectTransform),typeof(GarlandButton));
            try
            {
                Assert.IsNotNull(face.GetComponent<CanvasRenderer>());
                face.GetComponent<GarlandButton>().Style(Color.red,Color.blue,true,false,false,false);
            }
            finally { Object.DestroyImmediate(face); }
        }
    }
}
