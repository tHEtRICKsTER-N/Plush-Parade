using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace PlushParade.Tests
{
    /// <summary>
    /// Edit Mode tests checking Maple Workshop prop hierarchies, materials, colliders, bench size, and guard tap clipping.
    /// </summary>
    public class WorkshopTests
    {
        /// <summary>Verifies <see cref="WorkshopRoom.ClipTarget"/> keeps the guard hit rectangle strictly within its slot.</summary>
        [Test]
        public void GuardHitStaysInsideSlot()
        {
            var slot = new Rect(10,20,70,80);
            var area = WorkshopRoom.ClipTarget(new Vector2(25,32),new Vector2(120,90),slot);
            Assert.IsTrue(area.Contains(new Vector2(25,32)));
            Assert.IsFalse(area.Contains(new Vector2(9,32)));
            Assert.IsFalse(area.Contains(new Vector2(25,19)));
            Assert.IsFalse(area.Contains(new Vector2(81,32)));
            Assert.AreEqual(0,WorkshopRoom.ClipTarget(Vector2.zero,Vector2.one,slot).width);
        }

        /// <summary>Verifies the guard glint model has no colliders and GuardClack is a short mono WAV clip.</summary>
        [Test]
        public void GuardEffectsHaveNoInputOrLoopDependency()
        {
            const string root = "Assets/_PlushParade/";
            var star = AssetDatabase.LoadAssetAtPath<GameObject>(root+"Art/Models/Workshop/S12_Glint.fbx");
            Assert.IsEmpty(star.GetComponentsInChildren<Collider>(true));
            var clack = AssetDatabase.LoadAssetAtPath<AudioClip>(root+"Audio/GuardClack.wav");
            Assert.That(clack.length,Is.InRange(.05f,.3f));
            Assert.AreEqual(1,clack.channels);
        }

        /// <summary>Verifies the packing box shade mesh uses vertex color falloff and has no colliders.</summary>
        [Test]
        public void PackingShadeHasVertexFalloff()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_PlushParade/Art/Models/Workshop/S11_PackingShade.fbx");
            Assert.IsEmpty(model.GetComponentsInChildren<Collider>(true));
            Assert.IsTrue(model.GetComponentInChildren<MeshFilter>().sharedMesh
                .HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color));
            Assert.AreEqual("PackingShade", model.GetComponentInChildren<Renderer>().sharedMaterial.name);
        }

        /// <summary>Verifies every workshop FBX has no colliders, expected Maple/contact materials, and valid bench dimensions.</summary>
        [Test]
        public void WorkshopModelsAreVisualOnly()
        {
            const string root = "Assets/_PlushParade/Art/";
            var maple = AssetDatabase.LoadAssetAtPath<Material>(root+"Materials/Maple.mat");
            Assert.AreEqual("Stylized/Stylized Lit",maple.shader.name);
            Assert.AreEqual("Maple",maple.GetTexture("_BaseMap").name);
            foreach (string id in new[] {"S02_Floor","S03_Bench","S04_Shelf","S05_Blocks",
                "S06_Guard","S07_Teddy","S08_Thread","S09_Train","S10_Rings"})
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(root+"Models/Workshop/"+id+".fbx");
                Assert.IsEmpty(model.GetComponentsInChildren<Collider>(true),id);
                var renderers = model.GetComponentsInChildren<Renderer>(true);
                // S06_Guard has three renderers: body, pivoting salute arm, and contact shadow plane.
                if (id=="S06_Guard")
                {
                    var body=model.transform.Find("GuardRig/GuardBody");
                    Assert.IsNotNull(body);
                    Assert.AreEqual(3,renderers.Length);
                    Assert.AreEqual(maple,body.GetComponent<Renderer>().sharedMaterial);
                    Assert.AreEqual(maple,body.Find("SaluteArm").GetComponent<Renderer>().sharedMaterial);
                    Assert.IsTrue(System.Array.Exists(renderers,r=>r.sharedMaterial.name=="MapleContact"));
                    continue;
                }
                Assert.AreEqual(id=="S02_Floor" ? 1 : 2,renderers.Length,id);
                if (renderers.Length == 2)
                {
                    var shadow = renderers[1].sharedMaterial;
                    Assert.AreEqual("Stylized/FX Particle",shadow.shader.name,id);
                    Assert.AreEqual("MapleContact",shadow.mainTexture.name,id);
                }
                Assert.AreEqual(maple,renderers[0].sharedMaterial,id);
                // Confirm the bench FBX keeps its exact 16.6 x 16.6 unit footprint aligned at y = 0.
                if (id=="S03_Bench")
                {
                    var bounds = renderers[0].bounds;
                    Assert.AreEqual(16.6f,bounds.size.x,.01f);
                    Assert.AreEqual(16.6f,bounds.size.z,.01f);
                    Assert.AreEqual(0,bounds.max.y,.03f);
                }
            }
        }
    }
}
