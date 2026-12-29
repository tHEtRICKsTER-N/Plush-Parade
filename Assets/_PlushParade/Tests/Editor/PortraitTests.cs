using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace PlushParade.Tests
{
    /// <summary>
    /// Edit Mode tests verifying HUD safe-area clearance and orthographic board framing across phone and tablet screens.
    /// </summary>
    public class PortraitTests
    {
        // Portrait safe rectangles from Device Simulator 1.0.1 and synthetic boundaries.
        /// <summary>Checks header, bottom guide, modal width, and all 8 projected board corners fit inside the safe viewport.</summary>
        [TestCase(1080,1920,0,0,0,0,TestName="Phone16by9")]
        [TestCase(1080,2280,0,116,0,0,TestName="GalaxyS10e")]
        [TestCase(960,2658,0,92,0,0,TestName="Fold2Cover")]
        [TestCase(1768,2208,0,88,0,0,TestName="Fold2Open")]
        [TestCase(1668,2388,0,0,0,40,TestName="IPadPro11")]
        [TestCase(1536,2048,0,24,0,20,TestName="Tablet4by3")]
        [TestCase(1284,2778,0,141,0,102,TestName="IPhone13ProMax")]
        [TestCase(720,1600,76,82,12,50,TestName="AsymmetricCutout")]
        public void FitsPortrait(int width,int height,int left,int top,int right,int bottom)
        {
            var screen = new Vector2(width,height);
            var safe = Rect.MinMaxRect(left,bottom,width-right,height-top);
            var frame = new PortraitFrame(screen,safe);
            var hud = AssetDatabase.LoadAssetAtPath<HudView>("Assets/_PlushParade/Prefabs/Hud.prefab");
            float scale = frame.Scale;

            // Verify top header, bottom hint strip, top bar width, and modal card clear the board frame.
            float headerBottom = safe.yMax + (hud.bar.anchoredPosition.y +
                hud.warning.transform.parent.GetComponent<RectTransform>().anchoredPosition.y -
                hud.warning.transform.parent.GetComponent<RectTransform>().rect.height/2)*scale;
            var strip = hud.hint.transform.parent.GetComponent<RectTransform>();
            Assert.That(headerBottom,Is.GreaterThan(frame.Board.yMax));
            Assert.That(safe.yMin+(strip.anchoredPosition.y+strip.rect.height/2)*scale,Is.LessThan(frame.Board.yMin));
            Assert.That(hud.bar.rect.width*scale,Is.LessThanOrEqualTo(safe.width));
            Assert.That(hud.card.rect.width*scale,Is.LessThan(safe.width));

            // Project all 8 corners of each stage's bounding box through the fitted orthographic camera.
            var camera = new GameObject("Projection check").AddComponent<Camera>();
            try
            {
                camera.orthographic=true;
                camera.aspect=(float)width/height;
                camera.transform.rotation=Quaternion.Euler(64,0,0);
                foreach (var level in Replays.Data.levels)
                {
                    var dimensions = level.BoardSize;
                    frame.FitCamera(camera,dimensions);
                    for (int i=0;i<8;i++)
                    {
                        var corner = new Vector3((i%2-.5f)*dimensions.x, (i/2%2-.5f)*2,
                            (i/4-.5f)*dimensions.y);
                        var point = camera.WorldToViewportPoint(corner);
                        Assert.That(point.x*width,Is.InRange(frame.Board.xMin-.1f,frame.Board.xMax+.1f));
                        Assert.That(point.y*height,Is.InRange(frame.Board.yMin-.1f,frame.Board.yMax+.1f));
                    }
                }
            }
            finally { Object.DestroyImmediate(camera.gameObject); }
        }
    }
}
