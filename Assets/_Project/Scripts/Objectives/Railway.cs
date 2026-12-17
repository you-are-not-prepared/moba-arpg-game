using System;
using UnityEngine;

namespace Moba.Objectives
{
    // Ironpass's railway: the line the War Cart runs on, from Blue's end to Red's. In the scene; the cart is spawned.
    public class Railway : MonoBehaviour
    {
        public static Railway Instance { get; private set; }

        public Vector3[] points = Array.Empty<Vector3>();

        public float Length { get; private set; }

        void Awake()
        {
            Instance = this;
            Length = 0f;
            for (int i = 1; i < points.Length; i++) Length += Vector3.Distance(points[i - 1], points[i]);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // The point `t` (0..1) of the way along, and the way to Red's end there.
        public Vector3 PointAt(float t, out Vector3 forward)
        {
            forward = Vector3.forward;
            if (points.Length < 2) return transform.position;
            float left = Mathf.Clamp01(t) * Length;
            for (int i = 1; i < points.Length; i++)
            {
                float piece = Vector3.Distance(points[i - 1], points[i]);
                forward = (points[i] - points[i - 1]).normalized;
                if (left <= piece || i == points.Length - 1)
                    return Vector3.Lerp(points[i - 1], points[i], piece > 0f ? left / piece : 0f);
                left -= piece;
            }
            return points[^1];
        }
    }
}
