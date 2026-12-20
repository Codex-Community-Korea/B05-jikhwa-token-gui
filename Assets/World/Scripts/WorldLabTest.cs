using System.Linq;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem.UI;
#endif

namespace FastForwardHero.World
{
    // Only the WorldLab scene owns the sample inputs and test controls.
    public sealed class WorldLabTest : MonoBehaviour
    {
        [SerializeField] private WorldView world;
        [SerializeField] private HudView hud;
        [SerializeField] private Button startButton;
        [SerializeField] private Button tenYearsButton;
        [SerializeField] private Sprite startIdle, startSelected, tenIdle, tenSelected;
        [SerializeField, Range(1, HourglassSaves.SlotCount)] private int saveSlot = 1;
        [SerializeField] private bool overwriteSlot;
        private float slowSeconds;
        private int trainingYears;
        private int health = 100;

        private void Awake()
        {
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var events = new GameObject("WorldLab EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
                events.AddComponent<InputSystemUIInputModule>();
#else
                events.AddComponent<StandaloneInputModule>();
#endif
            }
            startButton.onClick.AddListener(ShowStart);
            tenYearsButton.onClick.AddListener(ShowTenYears);
            ShowStart();
        }

        [ContextMenu("시작 상태 · 0년")]
        public void ShowStart()
        {
            world.AdvanceYear(0);
            trainingYears = 0;
            health = 100;
            slowSeconds = 0;
            RenderStats();
        }

        private void RenderStats()
        {
            int years = world.Progress.ElapsedYears;
            hud.Render(18 + years, 20 + trainingYears, 100 - years, slowSeconds);
            startButton.image.sprite = years == 0 ? startSelected : startIdle;
            tenYearsButton.image.sprite = years >= 10 ? tenSelected : tenIdle;
        }

        [ContextMenu("훈련 없이 · 10년 후")]
        public void ShowTenYears()
        {
            AdvanceTo(10);
        }

        [ContextMenu("훈련 없이 · 30년 후")]
        public void ShowThirtyYears() => AdvanceTo(30);

        private void AdvanceTo(int years)
        {
            int before = world.Progress.ElapsedYears;
            world.AdvanceYear(years);
            slowSeconds += world.Progress.ElapsedYears - before;
            RenderStats();
            LogProgress();
        }

        [ContextMenu("용의 알 또는 용 제거")]
        private void DefeatDragon() => Defeat(WorldProgress.DragonId);

        [ContextMenu("돌 골렘 제거")]
        private void DefeatGolem() => Defeat(WorldProgress.GolemId);

        [ContextMenu("슬라임 전부 제거")]
        private void DefeatSlimes()
        {
            foreach (string id in world.Progress.LivingSlimeIds().ToArray())
                world.RecordDefeat(id);
            LogProgress();
        }

        private void Defeat(string id)
        {
            world.RecordDefeat(id);
            LogProgress();
        }

        [ContextMenu("현재 슬롯에 저장 · Play 모드")]
        private void SaveSlot()
        {
            if (!Application.isPlaying)
                return;

            var snapshot = new HourglassSnapshot
            {
                World = world.Progress,
                Health = health,
                TrainingYears = trainingYears,
                SlowSeconds = slowSeconds,
                PlayerPosition = FindAnyObjectByType<WorldLabNavigator>().CapturePosition()
            };
            var result = LabSaves().Save(saveSlot, snapshot, overwriteSlot);
            overwriteSlot = false;
            Debug.Log($"WorldLab 저장 {saveSlot}번 · {result}");
        }

        [ContextMenu("현재 슬롯 불러오기 · Play 모드")]
        private void LoadSlot()
        {
            if (!Application.isPlaying)
                return;

            var result = LabSaves().Load(saveSlot, out var snapshot);
            Debug.Log($"WorldLab 불러오기 {saveSlot}번 · {result}");
            if (result != HourglassSaves.Result.Success)
                return;

            health = snapshot.Health;
            trainingYears = snapshot.TrainingYears;
            slowSeconds = snapshot.SlowSeconds;
            FindAnyObjectByType<WorldLabNavigator>().RestorePosition(snapshot.PlayerPosition);
            world.Restore(snapshot.World);
            RenderStats();
            LogProgress();
        }

        private static HourglassSaves LabSaves() =>
            new HourglassSaves(Path.Combine(Application.persistentDataPath, "WorldLabSaves"));

        [ContextMenu("세계 상태 출력")]
        private void LogProgress()
        {
            var state = world.Progress;
            string dragon = state.DragonAlive ? (state.DragonHatched ? "용" : "알") : "없음";
            Debug.Log($"WorldLab {state.ElapsedYears}년 · 슬라임 {state.LivingSlimeIds().Count()} · " +
                $"{dragon} · 골렘 균열 {state.GolemCracked} · 정문 개방 {state.MainGateOpen}");
        }
    }
}
