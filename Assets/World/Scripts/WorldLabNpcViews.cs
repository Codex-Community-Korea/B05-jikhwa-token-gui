using UnityEngine;

namespace FastForwardHero.World
{
    public sealed class WorldLabNpcViews : MonoBehaviour
    {
        [SerializeField] private WorldView world;
        [SerializeField] private SpriteRenderer child;
        [SerializeField] private SpriteRenderer guard;
        [SerializeField] private SpriteRenderer blacksmith;

        public Vector2 BlacksmithPosition => blacksmith.transform.position;

        private void OnEnable()
        {
            world.ProgressChanged += Refresh;
            Refresh();
        }

        private void OnDisable() => world.ProgressChanged -= Refresh;

        public void HelpChildNear(Vector2 position)
        {
            if (!child.enabled || Vector2.Distance(position, child.transform.position) > 2f)
                return;

            bool alreadyHelped = world.Progress.GuardHelped;
            world.HelpGuard();
            Debug.Log(alreadyHelped
                ? "WorldLab · 꼬마와 한 약속은 이미 기록했습니다."
                : "WorldLab · 꼬마를 도왔습니다. 20년 뒤 성 옆문에서 만날 수 있습니다.");
        }

        private void Refresh()
        {
            child.enabled = !world.Progress.GuardIsAdult;
            guard.enabled = world.Progress.GuardIsAdult;
            blacksmith.enabled = world.Progress.BlacksmithPresent;
        }
    }
}
