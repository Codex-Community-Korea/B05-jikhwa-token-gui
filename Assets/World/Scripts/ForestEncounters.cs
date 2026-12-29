using System;
using System.Collections.Generic;
using UnityEngine;

namespace FastForwardHero.World
{
    public sealed class ForestEncounters : MonoBehaviour
    {
        [SerializeField] private WorldView world;
        [SerializeField] private ForestOccupant slimePrefab;
        [SerializeField] private ForestOccupant eggPrefab;
        private const int AdultYear = WorldProgress.DragonHatchYear + 10;
        [SerializeField] private ForestOccupant hatchlingPrefab;
        [SerializeField] private ForestOccupant dragonPrefab;
        [SerializeField] private Transform[] slimeSpawns = new Transform[WorldProgress.SlimeLimit];
        [SerializeField] private Transform eggSpawn;
        [SerializeField] private Transform dragonSpawn;

        private readonly Dictionary<string, ForestOccupant> occupants =
            new Dictionary<string, ForestOccupant>(StringComparer.Ordinal);
        private readonly HashSet<string> desired = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<string> removed = new List<string>();
        private readonly Dictionary<string, Transform> slimeAnchors =
            new Dictionary<string, Transform>(StringComparer.Ordinal);

        private void OnEnable()
        {
            if (!world || !slimePrefab || !eggPrefab || !dragonPrefab || !eggSpawn || !dragonSpawn ||
                slimeSpawns == null || slimeSpawns.Length != WorldProgress.SlimeLimit ||
                Array.Exists(slimeSpawns, point => !point) ||
                new HashSet<Transform>(slimeSpawns).Count != WorldProgress.SlimeLimit)
            {
                Debug.LogError("Forest Encounters requires one anchor per slime and separate egg and dragon prefab references.", this);
                return;
            }

            world.ProgressChanged += Reconcile;
            world.ProgressRestored += RestorePositions;
            Reconcile();
        }

        private void OnDisable()
        {
            if (!world)
                return;
            world.ProgressChanged -= Reconcile;
            world.ProgressRestored -= RestorePositions;
        }

        private void Reconcile()
        {
            WorldProgress progress = world.Progress;
            desired.Clear();
            foreach (string id in progress.LivingSlimeIds())
                desired.Add(id);
            if (progress.DragonAlive)
                desired.Add(WorldProgress.DragonId);

            removed.Clear();
            foreach (var entry in occupants)
                if (!desired.Contains(entry.Key))
                    removed.Add(entry.Key);
            foreach (string id in removed)
                Remove(id);

            foreach (string id in progress.LivingSlimeIds())
            {
                if (!slimeAnchors.TryGetValue(id, out Transform anchor))
                {
                    anchor = Array.Find(slimeSpawns, point => !slimeAnchors.ContainsValue(point));
                    slimeAnchors.Add(id, anchor);
                }
                EnsureOccupant(id, slimePrefab, anchor, ForestOccupant.Form.Slime);
            }

            if (progress.DragonAlive)
            {
                bool adult = IsAdult(progress);
                EnsureOccupant(WorldProgress.DragonId,
                    adult ? dragonPrefab : progress.DragonHatched ? hatchlingPrefab : eggPrefab,
                    adult ? dragonSpawn : eggSpawn,
                    adult ? ForestOccupant.Form.Dragon : progress.DragonHatched ? ForestOccupant.Form.Hatchling : ForestOccupant.Form.Egg);
            }
        }

        private bool IsAdult(WorldProgress progress)
        {
            return progress.DragonHatched && (!hatchlingPrefab || progress.ElapsedYears >= AdultYear);
        }

        private void RestorePositions()
        {
            int index = 0;
            foreach (string id in world.Progress.LivingSlimeIds())
            {
                Transform anchor = slimeSpawns[index++];
                slimeAnchors[id] = anchor;
                occupants[id].transform.SetPositionAndRotation(anchor.position, anchor.rotation);
            }
            if (world.Progress.DragonAlive)
            {
                Transform anchor = IsAdult(world.Progress) ? dragonSpawn : eggSpawn;
                occupants[WorldProgress.DragonId].transform.SetPositionAndRotation(anchor.position, anchor.rotation);
            }
        }

        private void EnsureOccupant(string id, ForestOccupant prefab, Transform spawn, ForestOccupant.Form form)
        {
            if (occupants.TryGetValue(id, out ForestOccupant current))
            {
                if (current && current.Appearance == form)
                    return;
                Despawn(current);
                occupants.Remove(id);
            }

            var instance = Instantiate(prefab, spawn.position, spawn.rotation, transform);
            instance.Bind(world, id, form);
            occupants.Add(id, instance);
        }

        private void Remove(string id)
        {
            var instance = occupants[id];
            occupants.Remove(id);
            slimeAnchors.Remove(id);
            Despawn(instance);
        }

        private static void Despawn(ForestOccupant instance)
        {
            if (!instance)
                return;
            instance.gameObject.SetActive(false);
            Destroy(instance.gameObject);
        }
    }
}
