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
        [SerializeField] private WorldView ageWorld;
        [SerializeField] private Sprite[] ageFrames;
        private Sprite Frame(int index)
        {
            int years = ageWorld ? ageWorld.Progress.ElapsedYears : 0;
            int group = years >= 57 ? 2 : years >= 40 ? 1 : years >= 20 ? 0 : -1;
            if (group >= 0 && ageFrames != null && ageFrames.Length == 15 && ageFrames[group * 5 + index])
                return ageFrames[group * 5 + index];
            return index == 0 ? standing : walking[index - 1];
        }
        [SerializeField] private Image area;
        [SerializeField] private Sprite plaza, castle, hill, house, river, gate, wall, village;
        [SerializeField] private GameObject testButtons;
        [SerializeField] private SpriteRenderer forestMap;
        [SerializeField] private PolygonCollider2D forestWalkable;
        [SerializeField] private VillageCamera cameraRig;
        [SerializeField] private Sprite forestLabel;
        [SerializeField] private Vector2 forestEntry;
        [SerializeField] private Vector2 villageEntry;
        [SerializeField] private RuinsApproach ruins;
        [SerializeField] private Vector2 forestRuinsExit;
        [SerializeField] private float mapLayoutScale = 1f;
        [SerializeField] private BoxCollider2D[] villageFootprints;

        private Vector2 point;
        private const float MoveSpeed = 88f;
        private SpriteRenderer villageMap;
        private float distance;
        private static readonly Vector2[] Places =
        {
            new Vector2(584, 509), new Vector2(655, 167), new Vector2(268, 882),
            new Vector2(866, 442), new Vector2(912, 797)
        };

        private void Awake() => villageMap = map;
        private void Start() => Visit(0);

        public Vector2 CapturePosition() => transform.position;

        public void RestorePosition(Vector2 position, bool oldLayout = false)
        {
            if (oldLayout && mapLayoutScale != 1f)
                position = UpgradePosition(position);
            bool isRuins = ruins && IsOnMap(ruins.Map, position);
            bool isForest = IsOnMap(forestMap, position);
            SetMap(isRuins ? ruins.Map : isForest ? forestMap : villageMap);
            Vector2 local = map.transform.InverseTransformPoint(position);
            Vector2 pivot = map.sprite.pivot;
            float pixelsPerUnit = map.sprite.pixelsPerUnit;
            point = new Vector2(local.x * pixelsPerUnit + pivot.x,
                map.sprite.rect.height - pivot.y - local.y * pixelsPerUnit);
            Vector2 fallback = isRuins ? ruins.Entry : forestEntry;
            if (Walkable && !CanWalkAt(point) && position != fallback)
            {
                RestorePosition(fallback);
                return;
            }
            SnapOutsideVillageBuildings();
            marker.sprite = Frame(0);
            PlaceMarker();
        }

        private Vector2 UpgradePosition(Vector2 saved)
        {
            // WorldLab v1–3 used these centers. New map anchors may be farther apart.
            if (ruins && InOldBounds(ruins.Map, saved, new Vector2(270, 0)))
                return (Vector2)ruins.Map.bounds.center + (saved - new Vector2(270, 0)) * mapLayoutScale;
            if (forestMap && InOldBounds(forestMap, saved, new Vector2(155, 0)))
                return (Vector2)forestMap.bounds.center + (saved - new Vector2(155, 0)) * mapLayoutScale;
            return saved * mapLayoutScale;
        }

        private bool InOldBounds(SpriteRenderer region, Vector2 saved, Vector2 oldCenter)
        {
            Vector2 extents = region.bounds.extents / mapLayoutScale;
            Vector2 offset = saved - oldCenter;
            return Mathf.Abs(offset.x) <= extents.x && Mathf.Abs(offset.y) <= extents.y;
        }

        private static bool IsOnMap(SpriteRenderer region, Vector2 position) =>
            region && region.bounds.Contains(new Vector3(position.x, position.y, region.bounds.center.z));

        public void Visit(int index)
        {
            if (index < 0 || index >= Places.Length) return;
            SetMap(villageMap);
            point = Places[index] * mapLayoutScale;
            SnapOutsideVillageBuildings();
            marker.sprite = Frame(0);
            marker.flipX = false;
            PlaceMarker();
        }

        private void SetMap(SpriteRenderer destination)
        {
            map = destination;
            bool inRuins = ruins && map == ruins.Map;
            transform.localScale = Vector3.one * (inRuins ? 1.5f : 1f);
            if (cameraRig) cameraRig.CellSize = inRuins ? 3 : map == forestMap ? 2 : 1;
            if (cameraRig)
                cameraRig.SetMap(map);
        }

        public void VisitForest()
        {
            if (forestMap)
                RestorePosition(forestEntry);
        }

        public void VisitRuins()
        {
            if (ruins)
                RestorePosition(ruins.Entry);
        }

        public void UsePassage()
        {
            if (ruins && map == ruins.Map)
            {
                if (Vector2.Distance(transform.position, ruins.Entry) <= 4f)
                    RestorePosition(forestRuinsExit);
                else if (ruins.TryGate(transform.position, out Vector2 destination))
                    RestorePosition(destination);
                return;
            }
            if (!forestMap)
                return;
            bool inForest = map == forestMap;
            if (inForest && ruins && Vector2.Distance(transform.position, forestRuinsExit) <= 4f)
            {
                VisitRuins();
                return;
            }
            Vector2 entrance = inForest ? forestEntry : villageEntry;
            if (Vector2.Distance(transform.position, entrance) <= 4f)
                RestorePosition(inForest ? villageEntry : forestEntry);
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.tabKey.wasPressedThisFrame) ToggleButtons();
            if (keys.fKey.wasPressedThisFrame) UsePassage();
            if (keys.digit6Key.wasPressedThisFrame) VisitForest();
            if (keys.digit7Key.wasPressedThisFrame) VisitRuins();
            for (int i = 0; i < Places.Length; i++)
                if (keys[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) Visit(i);
            bool left = keys.leftArrowKey.isPressed;
            bool right = keys.rightArrowKey.isPressed;
            bool up = keys.upArrowKey.isPressed;
            bool down = keys.downArrowKey.isPressed;
#else
            if (Input.GetKeyDown(KeyCode.Tab)) ToggleButtons();
            if (Input.GetKeyDown(KeyCode.F)) UsePassage();
            if (Input.GetKeyDown(KeyCode.Alpha6)) VisitForest();
            if (Input.GetKeyDown(KeyCode.Alpha7)) VisitRuins();
            for (int i = 0; i < Places.Length; i++)
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) Visit(i);
            bool left = Input.GetKey(KeyCode.LeftArrow);
            bool right = Input.GetKey(KeyCode.RightArrow);
            bool up = Input.GetKey(KeyCode.UpArrow);
            bool down = Input.GetKey(KeyCode.DownArrow);
#endif
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            bool sprint = keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed;
#else
            bool sprint = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#endif
            var direction = new Vector2((right ? 1 : 0) - (left ? 1 : 0), (down ? 1 : 0) - (up ? 1 : 0));
            if (direction == Vector2.zero)
            {
                marker.sprite = Frame(0);
                return;
            }
            Vector2 delta = direction.normalized * (MoveSpeed * (sprint ? 1.65f : 1f) * Time.unscaledDeltaTime);
            Vector2 previous = point;
            Move(delta);
            distance += Vector2.Distance(previous, point);
            marker.sprite = Frame(1 + (int)(distance / 6.5f) % walking.Length);
            if (direction.x != 0) marker.flipX = direction.x < 0;
            PlaceMarker();
        }

        private void Move(Vector2 delta)
        {
            if (!Walkable && (map != villageMap || villageFootprints == null || villageFootprints.Length == 0))
            {
                point += delta;
                return;
            }

            Vector2 next = point + delta;
            if (CanWalkAt(next))
            {
                point = next;
                return;
            }

            // Allow the marker to slide along terrain when the diagonal is blocked.
            next = point + new Vector2(delta.x, 0);
            if (CanWalkAt(next))
                point = next;
            next = point + new Vector2(0, delta.y);
            if (CanWalkAt(next))
                point = next;
        }

        private PolygonCollider2D Walkable => map == forestMap ? forestWalkable :
            ruins && map == ruins.Map ? ruins.Walkable : null;

        private void SnapOutsideVillageBuildings()
        {
            if (map != villageMap || villageFootprints == null || villageFootprints.Length == 0 || CanWalkAt(point))
                return;

            // Old saves and preview shortcuts could place the marker inside a building.
            const int step = 4;
            for (int radius = step; radius <= 128; radius += step)
                for (int offset = -radius; offset <= radius; offset += step)
                    if (TryVillagePoint(new Vector2(offset, radius)) ||
                        TryVillagePoint(new Vector2(offset, -radius)) ||
                        TryVillagePoint(new Vector2(radius, offset)) ||
                        TryVillagePoint(new Vector2(-radius, offset)))
                        return;
        }

        private bool TryVillagePoint(Vector2 offset)
        {
            Vector2 candidate = point + offset;
            Rect dimensions = map.sprite.rect;
            if (candidate.x < 18 || candidate.y < 23 ||
                candidate.x > dimensions.width - 18 || candidate.y > dimensions.height - 3 ||
                !CanWalkAt(candidate))
                return false;
            point = candidate;
            return true;
        }

        private bool CanWalkAt(Vector2 pixels)
        {
            Vector2 pivot = map.sprite.pivot;
            var local = new Vector3(Mathf.Round(pixels.x) - pivot.x,
                map.sprite.rect.height - Mathf.Round(pixels.y) - pivot.y, 0);
            Vector2 position = map.transform.TransformPoint(local / map.sprite.pixelsPerUnit);
            var terrain = Walkable;
            if (terrain)
                return terrain.OverlapPoint(position);
            foreach (var footprint in villageFootprints)
                if (footprint && footprint.OverlapPoint(position))
                    return false;
            return true;
        }

        public void ToggleButtons() => testButtons.SetActive(!testButtons.activeSelf);

        private void PlaceMarker()
        {
            Rect pixels = map.sprite.rect;
            point.x = Mathf.Clamp(point.x, 18, pixels.width - 18);
            point.y = Mathf.Clamp(point.y, 23, pixels.height - 3);
            float x = Mathf.Round(point.x), y = Mathf.Round(point.y);
            if (map == forestMap)
            {
                x = 2 * Mathf.Round(x / 2);
                y = 2 * Mathf.Round(y / 2);
            }
            var local = new Vector3(x - map.sprite.pivot.x, pixels.height - y - map.sprite.pivot.y, 0);
            transform.position = map.transform.TransformPoint(local / map.sprite.pixelsPerUnit);
            area.sprite = map == forestMap ? forestLabel : ruins && map == ruins.Map ? castle :
                AreaAt(x / mapLayoutScale, y / mapLayoutScale);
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
