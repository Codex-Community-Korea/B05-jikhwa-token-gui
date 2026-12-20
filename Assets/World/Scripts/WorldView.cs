using System;
using UnityEngine;

namespace FastForwardHero.World
{
    public sealed class WorldView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer roof;
        [SerializeField] private Sprite originalRoof;
        [SerializeField] private Sprite agedRoof;

        public WorldProgress Progress { get; private set; } = new WorldProgress();
        public event Action ProgressChanged;
        public event Action ProgressRestored;


        public void AdvanceYear(int elapsedYears)
        {
            // Zero is the existing new-game signal. Load restores the snapshot instead.
            if (elapsedYears == 0)
                Progress = new WorldProgress();
            else
                Progress.AdvanceTo(elapsedYears);
            Refresh();
            if (elapsedYears == 0)
                ProgressRestored?.Invoke();
        }

        // Same run only. Loading a slot must replace NPC history via Restore.
        public void SyncCombat(WorldProgress combat)
        {
            Progress = Progress.WithCombatState(combat);
            Refresh();
        }

        public void Restore(WorldProgress saved)
        {
            if (saved == null || !saved.IsValid())
                throw new ArgumentException("Invalid world progress", nameof(saved));

            Progress = saved.Copy();
            Refresh();
            ProgressRestored?.Invoke();
        }

        public bool RecordDefeat(string enemyId)
        {
            if (!Progress.RecordDefeat(enemyId))
                return false;
            Refresh();
            return true;
        }

        public void HelpGuard()
        {
            if (Progress.HelpGuard())
                Refresh();
        }

        public WorldProgress.ForgeStatus InteractWithBlacksmith()
        {
            if (Progress.InteractWithBlacksmith())
                Refresh();
            return Progress.BlacksmithOrder;
        }

        private void Refresh()
        {
            roof.sprite = Progress.ElapsedYears >= 10 ? agedRoof : originalRoof;
            ProgressChanged?.Invoke();
        }
    }
}
