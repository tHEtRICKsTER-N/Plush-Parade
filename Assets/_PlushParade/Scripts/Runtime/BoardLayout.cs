using System;
using UnityEngine;

namespace PlushParade
{
    /// <summary>
    /// Pairs a logical box ID with its physical box root and matching conveyor port slot.
    /// </summary>
    [Serializable]
    public class Dock
    {
        /// <summary>Unique box identifier matching the level contents and Core BoxState ID.</summary>
        [Tooltip("Unique box identifier matching the level contents and Core BoxState ID.")]
        public string id;

        /// <summary>Root transform for the packing crate, parcel, and seated toys.</summary>
        [Tooltip("Root transform where the packing crate, parcel and seated toys are placed.")]
        public Transform box;

        /// <summary>Conveyor slot transform where this dock releases and collects toys.</summary>
        [Tooltip("Conveyor slot transform where this dock releases and collects toys.")]
        public Transform port;
    }

    /// <summary>
    /// Scene/prefab geometry describing a closed conveyor loop, its dock connections, and camera footprint.
    /// </summary>
    public sealed class BoardLayout : MonoBehaviour
    {
        /// <summary>Conveyor slot waypoints arranged clockwise in travel order.</summary>
        [Tooltip("Conveyor points in travel order, including each dock crossing.")]
        public Transform[] slots = Array.Empty<Transform>();

        /// <summary>Dock definitions connecting packing boxes to conveyor slots.</summary>
        [Tooltip("Each dock ties a box to one of the conveyor slots.")]
        public Dock[] docks = Array.Empty<Dock>();

        /// <summary>World-space board width (X) and depth (Y) used for portrait camera framing.</summary>
        [Tooltip("Board width and depth used to fit the portrait camera.")]
        public Vector2 size;

        /// <summary>Returns the zero-based slot index corresponding to <paramref name="dock"/>'s port transform, or -1 if missing.</summary>
        public int Index(Dock dock) => Array.IndexOf(slots, dock.port);

        // Closed Catmull-Rom spline passes through every physical crossing.
        /// <summary>
        /// Evaluates a smooth world position along the closed conveyor spline between slot <paramref name="index"/>
        /// and the next slot at normalized progress <paramref name="fraction"/> (0..1).
        /// </summary>
        public Vector3 Point(int index, float fraction)
        {
            // Wrap neighboring control points around the closed loop.
            Vector3 At(int i) => slots[(index + i + slots.Length) % slots.Length].position;
            var a = At(-1);
            var b = At(0);
            var c = At(1);
            var d = At(2);
            float t = fraction;
            return b + .5f*t*(c-a + t*(2*a-5*b+4*c-d + t*(3*(b-c)+d-a)));
        }
    }
}
