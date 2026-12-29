using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Tool=PlushParade.Core.Tool;

namespace PlushParade.Tests
{
    /// <summary>
    /// Edit Mode tests checking the Button Garland power-up catalog assets and procedural UI face setup.
    /// </summary>
    public class GarlandTests
    {
        /// <summary>Verifies each catalog entry matches its unlock level, icon size, shader, part count, and vertex budget.</summary>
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

            // Scissors consists of two blade halves plus a pivot (3 meshes); other tool props use 1 mesh.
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

        /// <summary>Verifies attaching <see cref="GarlandButton"/> automatically adds its required CanvasRenderer.</summary>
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
