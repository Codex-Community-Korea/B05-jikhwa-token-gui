using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace FastForwardHero.World
{
    [Serializable]
    public sealed class WorldProgress
    {
        public const int SlimeLimit = 8;
        public const int SlimeInterval = 10;
        public const int DragonHatchYear = 30;
        public const int GolemCrackYear = 30;
        public const int GolemCollapseYear = 50;
        public const int ForgeReadyYears = 20;
        public const int ForgeExpiryYears = 40;
        public const int MasterSwordBonus = 10;
        public const int LastYear = 62;
        public const string DragonId = "forest-dragon";
        public const string GolemId = "castle-golem";

        [SerializeField] private int elapsedYears;
        [SerializeField] private List<int> slimes = new List<int> { 1 };
        [SerializeField] private int nextSlimeId = 2;
        [SerializeField] private bool dragonDefeated;
        [SerializeField] private bool golemDefeated;
        [SerializeField] private int guardHelpYear = -1;
        [SerializeField] private int forgeOrderYear = -1;
        [SerializeField] private bool masterSwordClaimed;

        public enum ForgeStatus { Available, Waiting, Ready, Expired, Claimed }

        public int ElapsedYears => elapsedYears;
        public bool DragonAlive => !dragonDefeated;
        public bool DragonHatched => DragonAlive && elapsedYears >= DragonHatchYear;
        public bool GolemCracked => !golemDefeated && elapsedYears >= GolemCrackYear;
        public bool GolemDefeated => golemDefeated;
        public bool MainGateOpen => golemDefeated;
        public bool GuardHelped => guardHelpYear >= 0;
        public bool SideGateOpen => GuardHelped && elapsedYears - guardHelpYear >= 20;
        public bool GuardIsAdult => elapsedYears >= 20;
        public bool BlacksmithPresent => forgeOrderYear < 0 || elapsedYears - forgeOrderYear < ForgeExpiryYears;
        public int WeaponAttackBonus => masterSwordClaimed ? MasterSwordBonus : 0;
        public ForgeStatus BlacksmithOrder
        {
            get
            {
                if (masterSwordClaimed) return ForgeStatus.Claimed;
                if (forgeOrderYear < 0) return ForgeStatus.Available;
                int years = elapsedYears - forgeOrderYear;
                if (years >= ForgeExpiryYears) return ForgeStatus.Expired;
                return years >= ForgeReadyYears ? ForgeStatus.Ready : ForgeStatus.Waiting;
            }
        }

        internal bool InteractWithBlacksmith()
        {
            switch (BlacksmithOrder)
            {
                case ForgeStatus.Available:
                    forgeOrderYear = elapsedYears;
                    return true;
                case ForgeStatus.Ready:
                    masterSwordClaimed = true;
                    return true;
                default:
                    return false;
            }
        }

        internal bool HelpGuard()
        {
            if (GuardHelped)
                return false;
            guardHelpYear = elapsedYears;
            return true;
        }

        public static string SlimeId(int number) => "forest-slime-" + number;

        public IEnumerable<string> LivingSlimeIds()
        {
            foreach (int number in slimes)
                yield return SlimeId(number);
        }

        public void AdvanceTo(int totalYears)
        {
            int target = Mathf.Clamp(totalYears, 0, LastYear);
            while (elapsedYears < target)
            {
                elapsedYears++;
                if (elapsedYears >= GolemCollapseYear) golemDefeated = true;
                if (elapsedYears % SlimeInterval != 0)
                    continue;

                int births = Math.Min(slimes.Count, SlimeLimit - slimes.Count);
                for (int i = 0; i < births; i++)
                    slimes.Add(nextSlimeId++);
            }
        }

        public bool RecordDefeat(string enemyId)
        {
            if (enemyId == DragonId && DragonAlive)
            {
                dragonDefeated = true;
                return true;
            }

            if (enemyId == GolemId && GolemCracked)
            {
                golemDefeated = true;
                return true;
            }

            for (int i = 0; i < slimes.Count; i++)
            {
                if (enemyId != SlimeId(slimes[i]))
                    continue;
                slimes.RemoveAt(i);
                return true;
            }
            return false;
        }

        internal WorldProgress WithCombatState(WorldProgress combat)
        {
            if (combat == null || !combat.IsValid() || combat.elapsedYears < elapsedYears)
                throw new ArgumentException("Expected a valid combat update for this run", nameof(combat));

            var updated = combat.Copy();
            updated.guardHelpYear = guardHelpYear;
            updated.forgeOrderYear = forgeOrderYear;
            updated.masterSwordClaimed = masterSwordClaimed;
            return updated;
        }

        internal WorldProgress Copy() => new WorldProgress
        {
            elapsedYears = elapsedYears,
            slimes = new List<int>(slimes),
            nextSlimeId = nextSlimeId,
            dragonDefeated = dragonDefeated,
            golemDefeated = golemDefeated,
            guardHelpYear = guardHelpYear,
            forgeOrderYear = forgeOrderYear,
            masterSwordClaimed = masterSwordClaimed
        };

        internal void Write(BinaryWriter writer)
        {
            writer.Write(elapsedYears);
            writer.Write(nextSlimeId);
            writer.Write(dragonDefeated);
            writer.Write(golemDefeated);
            writer.Write(slimes.Count);
            foreach (int slime in slimes)
                writer.Write(slime);
            writer.Write(guardHelpYear);
            writer.Write(forgeOrderYear);
            writer.Write(masterSwordClaimed);
        }

        internal static WorldProgress Read(BinaryReader reader, int saveVersion)
        {
            var state = new WorldProgress
            {
                elapsedYears = reader.ReadInt32(),
                nextSlimeId = reader.ReadInt32(),
                dragonDefeated = reader.ReadBoolean(),
                golemDefeated = reader.ReadBoolean()
            };
            int count = reader.ReadInt32();
            if (count < 0 || count > SlimeLimit)
                throw new InvalidDataException("Invalid slime count");

            state.slimes.Clear();
            for (int i = 0; i < count; i++)
                state.slimes.Add(reader.ReadInt32());
            if (saveVersion >= 2)
                state.guardHelpYear = reader.ReadInt32();
            if (saveVersion >= 3)
            {
                state.forgeOrderYear = reader.ReadInt32();
                state.masterSwordClaimed = reader.ReadBoolean();
            }
            return state;
        }

        internal bool IsValid()
        {
            if (elapsedYears < 0 || elapsedYears > LastYear || slimes == null ||
                slimes.Count > SlimeLimit || nextSlimeId < 2 ||
                nextSlimeId > 2 + LastYear / SlimeInterval * SlimeLimit ||
                (golemDefeated && elapsedYears < GolemCrackYear) ||
                guardHelpYear < -1 || guardHelpYear > elapsedYears ||
                forgeOrderYear < -1 || forgeOrderYear > elapsedYears ||
                (masterSwordClaimed && (forgeOrderYear < 0 || elapsedYears - forgeOrderYear < ForgeReadyYears)))
                return false;

            var seen = new HashSet<int>();
            foreach (int number in slimes)
                if (number < 1 || number >= nextSlimeId || !seen.Add(number))
                    return false;
            return true;
        }
    }
}
