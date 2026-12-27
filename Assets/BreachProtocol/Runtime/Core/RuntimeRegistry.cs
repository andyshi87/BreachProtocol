using System.Collections.Generic;
using BreachProtocol.Core;
using UnityEngine;

namespace BreachProtocol
{
    public static class RuntimeRegistry
    {
        public static readonly List<PlayerController> Players = new List<PlayerController>(4);
        public static readonly List<EnemyController> Enemies = new List<EnemyController>(8);

        public static void Register(PlayerController player)
        {
            if (player && !Players.Contains(player))
                Players.Add(player);
        }

        public static void Unregister(PlayerController player)
        {
            Players.Remove(player);
        }

        public static void Register(EnemyController enemy)
        {
            if (enemy && !Enemies.Contains(enemy))
                Enemies.Add(enemy);
        }

        public static void Unregister(EnemyController enemy)
        {
            Enemies.Remove(enemy);
        }

        public static void RemoveDestroyedReferences()
        {
            for (int i = Players.Count - 1; i >= 0; i--)
                if (Players[i] == null)
                    Players.RemoveAt(i);
            for (int i = Enemies.Count - 1; i >= 0; i--)
                if (Enemies[i] == null)
                    Enemies.RemoveAt(i);
        }

        public static void ResetAll()
        {
            Players.Clear();
            Enemies.Clear();
            WorldFactory.ClearMaterialCache();
            LowPolyMeshLibrary.ClearCache();
        }
    }
}
