using UnityEngine;

namespace FastForwardHero.World
{
    public sealed class ForestOccupant : MonoBehaviour
    {
        public enum Form { Slime, Egg, Dragon, Hatchling }

        public string Id { get; private set; }
        public Form Appearance { get; private set; }

        private WorldView world;

        internal void Bind(WorldView owner, string id, Form appearance)
        {
            world = owner;
            Id = id;
            Appearance = appearance;
        }

        // Connect this to the combat prefab's death event.
        public void ReportDefeat()
        {
            if (isActiveAndEnabled && world && !string.IsNullOrEmpty(Id))
                world.RecordDefeat(Id);
        }
    }
}
