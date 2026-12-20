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
        public const int LastYear = 62;
        public const string DragonId = "forest-dragon";
        public const string GolemId = "castle-golem";

        [SerializeField] private int elapsedYears;
        [SerializeField] private List<int> slimes = new List<int> { 1 };
        [SerializeField] private int nextSlimeId = 2;
        [SerializeField] private bool dragonDefeated;
        [SerializeField] private bool golemDefeated;

        public int ElapsedYears => elapsedYears;
        public bool DragonAlive => !dragonDefeated;
        public bool DragonHatched => DragonAlive && elapsedYears >= DragonHatchYear;
        public bool GolemCracked => !golemDefeated && elapsedYears >= GolemCrackYear;
        public bool GolemDefeated => golemDefeated;
        public bool MainGateOpen => golemDefeated;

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

        internal WorldProgress Copy() => new WorldProgress
        {
            elapsedYears = elapsedYears,
            slimes = new List<int>(slimes),
            nextSlimeId = nextSlimeId,
            dragonDefeated = dragonDefeated,
            golemDefeated = golemDefeated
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
        }

        internal static WorldProgress Read(BinaryReader reader)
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
            return state;
        }

        internal bool IsValid()
        {
            if (elapsedYears < 0 || elapsedYears > LastYear || slimes == null ||
                slimes.Count > SlimeLimit || nextSlimeId < 2 ||
                nextSlimeId > 2 + LastYear / SlimeInterval * SlimeLimit ||
                (golemDefeated && elapsedYears < GolemCrackYear))
                return false;

            var seen = new HashSet<int>();
            foreach (int number in slimes)
                if (number < 1 || number >= nextSlimeId || !seen.Add(number))
                    return false;
            return true;
        }
    }
}
