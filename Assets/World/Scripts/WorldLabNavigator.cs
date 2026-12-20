using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace FastForwardHero.World
{
    // Free inspection marker for WorldLab only. The Main player is controlled by Core.
    public sealed class WorldLabNavigator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer map;
        [SerializeField] private SpriteRenderer marker;
        [SerializeField] private Sprite standing;
        [SerializeField] private Sprite[] walking;
        [SerializeField] private Image area;
        [SerializeField] private Sprite plaza, castle, hill, house, river, gate, wall, village;
        [SerializeField] private GameObject testButtons;

        private Vector2 point;
        private float distance;
        private static readonly Vector2[] Places =
        {
            new Vector2(584, 509), new Vector2(655, 167), new Vector2(268, 882),
            new Vector2(866, 442), new Vector2(912, 797)
        };

        private void Start() => Visit(0);

        public Vector2 CapturePosition() => transform.position;

        public void RestorePosition(Vector2 position)
        {
            Vector2 local = map.transform.InverseTransformPoint(position);
            Vector2 pivot = map.sprite.pivot;
            float pixelsPerUnit = map.sprite.pixelsPerUnit;
            point = new Vector2(local.x * pixelsPerUnit + pivot.x,
                map.sprite.rect.height - pivot.y - local.y * pixelsPerUnit);
            PlaceMarker();
        }

        public void Visit(int index)
        {
            if (index < 0 || index >= Places.Length) return;
            point = Places[index];
            marker.sprite = standing;
            marker.flipX = false;
            PlaceMarker();
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.tabKey.wasPressedThisFrame) ToggleButtons();
            for (int i = 0; i < Places.Length; i++)
                if (keys[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) Visit(i);
            bool left = keys.aKey.isPressed || keys.leftArrowKey.isPressed;
            bool right = keys.dKey.isPressed || keys.rightArrowKey.isPressed;
            bool up = keys.wKey.isPressed || keys.upArrowKey.isPressed;
            bool down = keys.sKey.isPressed || keys.downArrowKey.isPressed;
#else
            if (Input.GetKeyDown(KeyCode.Tab)) ToggleButtons();
            for (int i = 0; i < Places.Length; i++)
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) Visit(i);
            bool left = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
            bool right = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
            bool up = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
            bool down = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
#endif
            var direction = new Vector2((right ? 1 : 0) - (left ? 1 : 0), (down ? 1 : 0) - (up ? 1 : 0));
            if (direction == Vector2.zero)
            {
                marker.sprite = standing;
                marker.flipX = false;
                return;
            }
            Vector2 delta = direction.normalized * (52f * Time.unscaledDeltaTime);
            point += delta;
            distance += delta.magnitude;
            marker.sprite = walking[(int)(distance / 6.5f) % walking.Length];
            if (direction.x != 0) marker.flipX = direction.x < 0;
            PlaceMarker();
        }

        public void ToggleButtons() => testButtons.SetActive(!testButtons.activeSelf);

        private void PlaceMarker()
        {
            Rect pixels = map.sprite.rect;
            point.x = Mathf.Clamp(point.x, 18, pixels.width - 18);
            point.y = Mathf.Clamp(point.y, 23, pixels.height - 3);
            float x = Mathf.Round(point.x), y = Mathf.Round(point.y);
            var local = new Vector3(x - map.sprite.pivot.x, pixels.height - y - map.sprite.pivot.y, 0);
            transform.position = map.transform.TransformPoint(local / map.sprite.pixelsPerUnit);
            area.sprite = AreaAt(x, y);
        }

        private Sprite AreaAt(float x, float y)
        {
            if (x > 497 && x < 810 && y < 266) return y < 187 ? castle : gate;
            if (x >= 945 && x < 1125 && Mathf.Abs(y - 507) < 55) return river;
            if (x > 778 && x < 945 && y > 280 && y < 490) return hill;
            if (x > 520 && x <= 778 && y > 315 && y < 594) return plaza;
            if (x < 964 && y > 742) return house;
            if (x < 173 && y < 480) return wall;
            return village;
        }
    }
}
