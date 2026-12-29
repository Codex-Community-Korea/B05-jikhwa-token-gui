using UnityEngine;

namespace FastForwardHero.World
{
    public sealed class RuinsApproach : MonoBehaviour
    {
        [SerializeField] private WorldView world;
        [SerializeField] private Transform entry;
        [SerializeField] private Transform mainDoor;
        [SerializeField] private Transform sideDoor;
        [SerializeField] private Transform courtyardMain;
        [SerializeField] private Transform courtyardSide;
        [SerializeField] private SpriteRenderer golem;
        [SerializeField] private Sprite crackedGolem;
        [SerializeField] private Sprite destroyedGolem;
        [SerializeField] private Sprite moss10, moss20, moss30, moss40, moss50;

        private Sprite intactGolem;
        public Vector2 Entry => entry.position;
        public SpriteRenderer Map => GetComponent<SpriteRenderer>();
        public PolygonCollider2D Walkable => GetComponent<PolygonCollider2D>();

        private void OnEnable()
        {
            if (!intactGolem)
                intactGolem = golem.sprite;
            world.ProgressChanged += Refresh;
            Refresh();
        }

        private void OnDisable() => world.ProgressChanged -= Refresh;

        public bool TryGate(Vector2 from, out Vector2 destination)
        {
            destination = from;
            if (Near(from, mainDoor) || Near(from, courtyardMain))
            {
                if (world.Progress.MainGateOpen)
                {
                    destination = Near(from, mainDoor) ? courtyardMain.position : mainDoor.position;
                    return true;
                }
                if (world.RecordDefeat(WorldProgress.GolemId))
                    Debug.Log("WorldLab · 골렘 제거. F로 정문 통과");
                else
                    Debug.Log("WorldLab · 골렘은 경과 30년부터 금이 갑니다.");
            }
            else if (Near(from, sideDoor) || Near(from, courtyardSide))
            {
                if (world.Progress.SideGateOpen)
                {
                    destination = Near(from, sideDoor) ? courtyardSide.position : sideDoor.position;
                    return true;
                }
                Debug.Log(world.Progress.GuardHelped
                    ? "WorldLab · 꼬마와 약속한 뒤 20년을 기다리세요."
                    : "WorldLab · 이 문을 열어줄 마을 꼬마와 약속한 기록이 없습니다.");
            }
            return false;
        }

        private static bool Near(Vector2 point, Transform anchor) =>
            Vector2.Distance(point, anchor.position) <= 3.5f;

        private void Refresh()
        {
            var p = world.Progress;
            int year = p.ElapsedYears;
            Sprite stage = p.GolemDefeated ? (year >= WorldProgress.GolemCollapseYear ? moss50 : destroyedGolem) :
                year >= 40 ? moss40 : p.GolemCracked ? moss30 :
                year >= 20 ? moss20 : year >= 10 ? moss10 : intactGolem;
            if (!stage && !p.GolemDefeated) stage = p.GolemCracked ? crackedGolem : intactGolem;
            golem.sprite = stage;
            golem.enabled = stage != null;
        }
    }
}
