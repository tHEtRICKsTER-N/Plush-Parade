using System;
using UnityEngine;

namespace PlushParade
{
    [Serializable]
    public class Dock
    {
        public string id;
        public Transform box, port;
    }

    public sealed class BoardLayout : MonoBehaviour
    {
        [Tooltip("Conveyor points in travel order, including each dock crossing.")]
        public Transform[] slots = Array.Empty<Transform>();
        [Tooltip("Each dock ties a box to one of the conveyor slots.")]
        public Dock[] docks = Array.Empty<Dock>();
        [Tooltip("Board width and depth used to fit the portrait camera.")]
        public Vector2 size;
        public int Index(Dock dock) => Array.IndexOf(slots, dock.port);

        // Closed Catmull-Rom spline passes through every physical crossing.
        public Vector3 Point(int index, float fraction)
        {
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
