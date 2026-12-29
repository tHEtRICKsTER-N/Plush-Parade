using UnityEngine;

namespace PlushParade
{
    // Overlay units use a 1080 x 1920 reference. Camera bounds are in physical pixels.
    /// <summary>
    /// Computes shared HUD scale, safe-area bounds, playable board viewport, and orthographic camera placement
    /// for any portrait or tablet aspect ratio.
    /// </summary>
    public readonly struct PortraitFrame
    {
        /// <summary>Full screen pixel dimensions.</summary>
        public readonly Vector2 ScreenSize;

        /// <summary>Device safe-area rectangle in screen pixels (falls back to full screen if invalid).</summary>
        public readonly Rect Safe;

        /// <summary>Pixel rectangle reserved for the conveyor board between the top HUD and bottom tray.</summary>
        public readonly Rect Board;

        /// <summary>Uniform canvas scale factor relative to a 1080 x 1920 portrait reference.</summary>
        public readonly float Scale;

        /// <summary>Calculates the safe rectangle, shared UI scale, and playable board window.</summary>
        public PortraitFrame(Vector2 screenSize, Rect safe)
        {
            ScreenSize = screenSize;
            Safe = safe.width > 0 && safe.height > 0 ? safe : new Rect(Vector2.zero, screenSize);
            Scale = Mathf.Min(Safe.width / 1080f, Safe.height / 1920f);
            // Leave room for the extended capacity warning and two-line guidance.
            Board = Rect.MinMaxRect(Safe.xMin + 18 * Scale, Safe.yMin + 248 * Scale,
                Safe.xMax - 18 * Scale, Safe.yMax - 348 * Scale);
        }

        /// <summary>
        /// Sizes and positions the orthographic camera so a board of <paramref name="platform"/> world units
        /// fits cleanly inside <see cref="Board"/> regardless of screen cutouts or aspect ratio.
        /// </summary>
        public void FitCamera(Camera camera, Vector2 platform)
        {
            // Project the board depth and 2 units of toy height onto the tilted camera plane.
            float tilt = camera.transform.eulerAngles.x * Mathf.Deg2Rad;
            float depth = platform.y * Mathf.Sin(tilt) + 2 * Mathf.Cos(tilt);
            float units = Mathf.Max(platform.x / Board.width, depth / Board.height);
            camera.orthographicSize = ScreenSize.y * units * .5f;
            // Shift the camera opposite the board-rect center offset so the board centers inside Safe/Board.
            var offset = Board.center - ScreenSize * .5f;
            camera.transform.position = -camera.transform.forward * 40 -
                (camera.transform.right * offset.x + camera.transform.up * offset.y) * units;
        }
    }
}
