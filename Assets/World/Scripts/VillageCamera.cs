using UnityEngine;

namespace FastForwardHero.World
{
    /// <summary>Frames a 960 x 540 pixel area at 16:9. The target marks the player's feet.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class VillageCamera : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer map;
        [SerializeField] private Transform target;
        private Camera view;
        public int CellSize { get; set; } = 1;

        private const int ReferenceHeight = 1080;
        private const int Zoom = 2;
        private const float WorldPixelsPerUnit = 16f;
        private const float FootPositionFromTop = 0.595f;

        public void SetMap(SpriteRenderer nextMap) => map = nextMap;

        private void Awake()
        {
            view = GetComponent<Camera>();
            view.orthographic = true;
        }

        private void LateUpdate()
        {
            if (!map || !target) return;
            Bounds bounds = map.bounds;
            float unit = CellSize * map.transform.lossyScale.y / map.sprite.pixelsPerUnit;
            float halfHeight = ReferenceHeight / (2 * Zoom * WorldPixelsPerUnit);
            float halfWidth = halfHeight * view.aspect;
            view.orthographicSize = halfHeight;

            // Round the viewport origin to the sprite grid before clamping to the map.
            float left = target.position.x - halfWidth;
            float top = target.position.y + 2 * halfHeight * FootPositionFromTop;
            left = bounds.min.x + Mathf.Round((left - bounds.min.x) / unit) * unit;
            top = bounds.max.y - Mathf.Round((bounds.max.y - top) / unit) * unit;
            transform.position = new Vector3(
                ClampAxis(left + halfWidth, bounds.center.x, bounds.extents.x, halfWidth),
                ClampAxis(top - halfHeight, bounds.center.y, bounds.extents.y, halfHeight),
                transform.position.z);
        }

        private static float ClampAxis(float requested, float center, float mapHalfSize, float viewHalfSize)
        {
            float travel = mapHalfSize - viewHalfSize;
            return travel > 0 ? Mathf.Clamp(requested, center - travel, center + travel) : center;
        }
    }
}
