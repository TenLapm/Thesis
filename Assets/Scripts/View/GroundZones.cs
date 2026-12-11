using System;
using System.Collections.Generic;
using Thesis.Core;
using Thesis.Sim;

namespace Thesis.View
{
    // The ground a board tile shows (2026-12-11; Docs/superpowers/specs/2026-12-11-daylight-ground-ui-design.md
    // §3). The student wanted zones that "match the gameplay": they come from what the map holds,
    // so they are as random as the map is. View only: nothing here feeds back into the game.
    public enum GroundZone { Field, EdgeRoad, EntryScorch, Quarry, Scree, CoreYard }

    // The ground between the features: patches of three kinds from the map's seed.
    public enum FieldKind { Meadow, DryGrass, Dirt }

    public static class GroundZones
    {
        // A field patch is about this many tiles across.
        private const int Lattice = 6;

        // First match wins, in this order: this wave's entries, the edge ring nothing is built on,
        // ore, rock, the core's yard, and the field. Ore before rock so a deposit at a ridge's foot
        // still shows as ore: the player looks for ore, and rubble only dresses the ridge.
        public static GroundZone ZoneOf(MapData map, TileCoord tile, TileCoord core, IReadOnlyList<int> scorchedSpawns)
        {
            if (scorchedSpawns != null)
            {
                for (int i = 0; i < scorchedSpawns.Count; i++)
                {
                    int s = scorchedSpawns[i];
                    if (s >= 0 && s < map.Spawns.Length && Distance(tile, map.Spawns[s]) <= 1) return GroundZone.EntryScorch;
                }
            }
            if (map.InBuildMargin(tile)) return GroundZone.EdgeRoad;
            if (QuarryYield(map, tile) > 0) return GroundZone.Quarry;
            if (NearRock(map, tile)) return GroundZone.Scree;
            if (Distance(tile, core) <= 2) return GroundZone.CoreYard;
            return GroundZone.Field;
        }

        // The richest deposit within one tile, or 0. The quarry's veins show it, so the rich ore
        // (toward the edge, MapGenerator.PlaceClusters) can be seen from across the board.
        public static int QuarryYield(MapData map, TileCoord tile)
        {
            int best = 0;
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                int d = map.DepositAt(new TileCoord(tile.X + dx, tile.Y + dy));
                if (d >= 0) best = Math.Max(best, map.Deposits[d].Yield);
            }
            return best;
        }

        // Value noise on a coarse lattice, smoothed, cut at thirds. Its own hash of the seed, never
        // the simulation's random streams (I1).
        public static FieldKind FieldOf(ulong mapSeed, TileCoord tile)
        {
            int lx = tile.X / Lattice, ly = tile.Y / Lattice;
            float fx = Smooth((float)(tile.X - lx * Lattice) / Lattice);
            float fy = Smooth((float)(tile.Y - ly * Lattice) / Lattice);
            float a = Lerp(Value(mapSeed, lx, ly), Value(mapSeed, lx + 1, ly), fx);
            float b = Lerp(Value(mapSeed, lx, ly + 1), Value(mapSeed, lx + 1, ly + 1), fx);
            float v = Lerp(a, b, fy);
            // Meadow is the board's ground and dry grass and dirt are patches in it. Cut at thirds,
            // dry grass covered most of the board: smoothed noise gathers round the middle.
            if (v < 0.5f) return FieldKind.Meadow;
            if (v < 0.68f) return FieldKind.DryGrass;
            return FieldKind.Dirt;
        }

        // Which of `count` models a tile uses: 0 .. count-1.
        public static int Variant(ulong mapSeed, TileCoord tile, int count)
        {
            if (count <= 1) return 0;
            return (int)(Hash(mapSeed, tile.X, tile.Y, 7) % (ulong)count);
        }

        // The rock's own tile and its four sides. With the corners too (the first version), scree
        // greyed most of a board of 22 ridges and the field hardly showed.
        private static readonly int[] SideX = { 0, 1, -1, 0, 0 };
        private static readonly int[] SideY = { 0, 0, 0, 1, -1 };

        private static bool NearRock(MapData map, TileCoord tile)
        {
            for (int k = 0; k < SideX.Length; k++)
            {
                int x = tile.X + SideX[k], y = tile.Y + SideY[k];
                if (x < 0 || y < 0 || x >= map.Width || y >= map.Height) continue;
                if (!map.IsWalkable(x, y)) return true;
            }
            return false;
        }

        private static int Distance(TileCoord a, TileCoord b)
        {
            return Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
        }

        private static float Value(ulong seed, int x, int y)
        {
            return (float)(Hash(seed, x, y, 3) % 10007UL) / 10007f;
        }

        private static ulong Hash(ulong seed, int x, int y, int salt)
        {
            var h = new Fnv1a64();
            h.Add(seed);
            h.Add(x);
            h.Add(y);
            h.Add(salt);
            return h.Value;
        }

        private static float Smooth(float t) { return t * t * (3f - 2f * t); }

        private static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
    }
}
