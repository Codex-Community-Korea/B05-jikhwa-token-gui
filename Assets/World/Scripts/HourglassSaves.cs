using System;
using System.IO;
using UnityEngine;

namespace FastForwardHero.World
{
    [Serializable]
    public sealed class HourglassSnapshot
    {
        public const int CurrentVersion = 4;
        public int Version = CurrentVersion;
        internal bool UsesOldMapCoordinates;
        public Vector2 PlayerPosition;
        public int Health;
        public int TrainingYears;
        public float SlowSeconds;
        public WorldProgress World;

        internal bool IsValid() =>
            Version == CurrentVersion && World != null && World.IsValid() &&
            Health >= 0 && TrainingYears >= 0 && TrainingYears <= World.ElapsedYears &&
            float.IsFinite(SlowSeconds) && SlowSeconds >= 0 &&
            float.IsFinite(PlayerPosition.x) && float.IsFinite(PlayerPosition.y);
    }

    public sealed class HourglassSaves
    {
        public enum Result { Success, Empty, Occupied, Invalid, Unavailable }
        public const int SlotCount = 3;
        private const uint Signature = 0x48534646;
        private readonly string directory;

        public HourglassSaves(string directory)
        {
            this.directory = directory;
        }

        public Result Save(int slot, HourglassSnapshot snapshot, bool overwrite = false)
        {
            string path = SlotPath(slot);
            if (snapshot == null || !snapshot.IsValid())
                return Result.Invalid;

            string temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(directory);
                if (File.Exists(path) && !overwrite)
                    return Result.Occupied;

                using (var writer = new BinaryWriter(File.Open(temporaryPath, FileMode.CreateNew)))
                {
                    writer.Write(Signature);
                    writer.Write(snapshot.Version);
                    writer.Write(snapshot.PlayerPosition.x);
                    writer.Write(snapshot.PlayerPosition.y);
                    writer.Write(snapshot.Health);
                    writer.Write(snapshot.TrainingYears);
                    writer.Write(snapshot.SlowSeconds);
                    snapshot.World.Write(writer);
                }
                try
                {
                    if (overwrite && File.Exists(path))
                        File.Replace(temporaryPath, path, null);
                    else
                        File.Move(temporaryPath, path);
                }
                catch (IOException) when (!overwrite && File.Exists(path))
                {
                    return Result.Occupied;
                }

                return Result.Success;
            }
            catch (IOException) { return Result.Unavailable; }
            catch (UnauthorizedAccessException) { return Result.Unavailable; }
            finally
            {
                try { File.Delete(temporaryPath); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        public Result Load(int slot, out HourglassSnapshot snapshot)
        {
            string path = SlotPath(slot);
            snapshot = null;
            try
            {
                using var reader = new BinaryReader(File.OpenRead(path));
                if (reader.ReadUInt32() != Signature)
                    return Result.Invalid;
                int version = reader.ReadInt32();
                if (version < 1 || version > HourglassSnapshot.CurrentVersion)
                    return Result.Invalid;
                var candidate = new HourglassSnapshot
                {
                    UsesOldMapCoordinates = version < 4,
                    PlayerPosition = new Vector2(reader.ReadSingle(), reader.ReadSingle()),
                    Health = reader.ReadInt32(),
                    TrainingYears = reader.ReadInt32(),
                    SlowSeconds = reader.ReadSingle(),
                    World = WorldProgress.Read(reader, version)
                };
                if (!candidate.IsValid() || reader.BaseStream.Position != reader.BaseStream.Length)
                    return Result.Invalid;
                snapshot = candidate;
                return Result.Success;
            }
            catch (FileNotFoundException) { return Result.Empty; }
            catch (DirectoryNotFoundException) { return Result.Empty; }
            catch (EndOfStreamException) { return Result.Invalid; }
            catch (InvalidDataException) { return Result.Invalid; }
            catch (IOException) { return Result.Unavailable; }
            catch (UnauthorizedAccessException) { return Result.Unavailable; }
        }

        private string SlotPath(int slot)
        {
            if (slot < 1 || slot > SlotCount)
                throw new ArgumentOutOfRangeException(nameof(slot));
            return Path.Combine(directory, "slot-" + slot + ".sav");
        }
    }
}
