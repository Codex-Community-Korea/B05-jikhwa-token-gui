using UnityEngine;

namespace FastForwardHero.World
{
    /// <summary>Frames a 640 x 360 pixel area at 16:9. Target is the feet, not the sprite centre.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class VillageCamera : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer map;
        [SerializeField] private Transform target;
        private Camera view;

        private const int ReferenceHeight = 1080;
        private const int Zoom = 3;
        private const float FootPositionFromTop = 0.595f;

        private void Awake()
        {
            view = GetComponent<Camera>();
            view.orthographic = true;
        }

        private void LateUpdate()
        {
            if (!map || !target) return;
            Bounds bounds = map.bounds;
            float unit = map.transform.lossyScale.y / map.sprite.pixelsPerUnit;
            float halfHeight = Mathf.Min(ReferenceHeight * unit / (2 * Zoom),
                Mathf.Min(bounds.extents.y, bounds.extents.x / view.aspect));
            float halfWidth = halfHeight * view.aspect;
            view.orthographicSize = halfHeight;

            // Round the viewport origin to the sprite grid before clamping to the map.
            float left = target.position.x - halfWidth;
            float top = target.position.y + 2 * halfHeight * FootPositionFromTop;
            left = bounds.min.x + Mathf.Round((left - bounds.min.x) / unit) * unit;
            top = bounds.max.y - Mathf.Round((bounds.max.y - top) / unit) * unit;
            transform.position = new Vector3(
                Mathf.Clamp(left + halfWidth, bounds.min.x + halfWidth, bounds.max.x - halfWidth),
                Mathf.Clamp(top - halfHeight, bounds.min.y + halfHeight, bounds.max.y - halfHeight),
                transform.position.z);
        }
    }
}
