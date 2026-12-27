using UnityEngine;

namespace PlushParade
{
    // Overlay units use a 1080 x 1920 reference. Camera bounds are in physical pixels.
    public readonly struct PortraitFrame
    {
        public readonly Vector2 ScreenSize;
        public readonly Rect Safe;
        public readonly Rect Board;
        public readonly float Scale;

        public PortraitFrame(Vector2 screenSize, Rect safe)
        {
            ScreenSize = screenSize;
            Safe = safe.width > 0 && safe.height > 0 ? safe : new Rect(Vector2.zero, screenSize);
            Scale = Mathf.Min(Safe.width / 1080f, Safe.height / 1920f);
            // Leave room for the extended capacity warning and two-line guidance.
            Board = Rect.MinMaxRect(Safe.xMin + 18 * Scale, Safe.yMin + 248 * Scale,
                Safe.xMax - 18 * Scale, Safe.yMax - 348 * Scale);
        }

        public void FitCamera(Camera camera, Vector2 platform)
        {
            float tilt = camera.transform.eulerAngles.x * Mathf.Deg2Rad;
            float depth = platform.y * Mathf.Sin(tilt) + 2 * Mathf.Cos(tilt);
            float units = Mathf.Max(platform.x / Board.width, depth / Board.height);
            camera.orthographicSize = ScreenSize.y * units * .5f;
            var offset = Board.center - ScreenSize * .5f;
            camera.transform.position = -camera.transform.forward * 40 -
                (camera.transform.right * offset.x + camera.transform.up * offset.y) * units;
        }
    }
}
