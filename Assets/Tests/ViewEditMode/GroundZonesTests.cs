using System.Collections.Generic;
using NUnit.Framework;
using Thesis.Core;
using Thesis.Sim;
using Thesis.View;

namespace Thesis.Tests.View
{
    // Which ground a tile shows (Docs/superpowers/specs/2026-12-11-daylight-ground-ui-design.md §3).
    // These run in Unity only: the view assembly is not part of the headless build.
    public class GroundZonesTests
    {
        private static readonly int[] None = new int[0];

        // 16 x 16, a two-tile margin, one rock at (8,8), one deposit of yield 3 at (5,5), entries at
        // (0,6) and (15,6).
        private static MapData Map(params Deposit[] extra)
        {
            var rows = new string[16];
            for (int y = 0; y < 16; y++)
            {
                var row = new char[16];
                for (int x = 0; x < 16; x++) row[x] = x == 8 && y == 8 ? '#' : '.';
                rows[15 - y] = new string(row);
            }
            var deposits = new List<Deposit> { new Deposit { Tile = new TileCoord(5, 5), Yield = 3 } };
            deposits.AddRange(extra);
            return new MapData
            {
                Name = "zones", Width = 16, Height = 16, NodeRadius = 1f, Rows = rows, BuildMargin = 2,
                Spawns = new[] { new TileCoord(0, 6), new TileCoord(15, 6) }, Deposits = deposits.ToArray(),
            };
        }

        private static readonly TileCoord Core = new TileCoord(10, 10);

        private static GroundZone Zone(MapData map, int x, int y, TileCoord core, IReadOnlyList<int> scorched)
        {
            return GroundZones.ZoneOf(map, new TileCoord(x, y), core, scorched);
        }

        [Test]
        public void EdgeTileIsRoad()
        {
            Assert.AreEqual(GroundZone.EdgeRoad, Zone(Map(), 1, 7, Core, None));
        }

        [Test]
        public void ScorchBeatsRoad()
        {
            MapData map = Map();
            var scorched = new[] { 0 };
            Assert.AreEqual(GroundZone.EntryScorch, Zone(map, 0, 6, Core, scorched));
            Assert.AreEqual(GroundZone.EntryScorch, Zone(map, 0, 7, Core, scorched));
            Assert.AreEqual(GroundZone.EdgeRoad, Zone(map, 0, 9, Core, scorched));
            Assert.AreEqual(GroundZone.EdgeRoad, Zone(map, 15, 6, Core, scorched), "only this wave's entries burn");
        }

        [Test]
        public void QuarryAroundDeposit()
        {
            MapData map = Map();
            Assert.AreEqual(GroundZone.Quarry, Zone(map, 4, 4, Core, None));
            Assert.AreEqual(GroundZone.Quarry, Zone(map, 5, 5, Core, None));
            Assert.AreEqual(GroundZone.Quarry, Zone(map, 6, 6, Core, None));
            Assert.AreNotEqual(GroundZone.Quarry, Zone(map, 7, 7, Core, None));
            Assert.AreEqual(3, GroundZones.QuarryYield(map, new TileCoord(4, 5)));
            Assert.AreEqual(0, GroundZones.QuarryYield(map, new TileCoord(7, 7)));
        }

        [Test]
        public void RockTileAndNeighboursAreScree()
        {
            MapData map = Map();
            Assert.AreEqual(GroundZone.Scree, Zone(map, 8, 8, Core, None));
            Assert.AreEqual(GroundZone.Scree, Zone(map, 9, 8, Core, None));
            Assert.AreEqual(GroundZone.Scree, Zone(map, 8, 7, Core, None));
            // Only the four sides: with the corners too, scree greyed most of a 22-ridge board.
            Assert.AreEqual(GroundZone.Field, Zone(map, 7, 9, Core, None));
        }

        [Test]
        public void FieldIsMostlyMeadow()
        {
            foreach (ulong seed in new ulong[] { 109, 116, 103 })
            {
                int meadow = 0, dirt = 0;
                for (int x = 0; x < 48; x++)
                for (int y = 0; y < 48; y++)
                {
                    FieldKind k = GroundZones.FieldOf(seed, new TileCoord(x, y));
                    if (k == FieldKind.Meadow) meadow++;
                    if (k == FieldKind.Dirt) dirt++;
                }
                Assert.Greater(meadow, 48 * 48 * 45 / 100, "seed " + seed + ": meadow is the board's ground");
                Assert.That(dirt, Is.InRange(48 * 48 * 3 / 100, 48 * 48 * 30 / 100), "seed " + seed + ": dirt is patches");
            }
        }

        [Test]
        public void QuarryBeatsScree()
        {
            MapData map = Map(new Deposit { Tile = new TileCoord(7, 8), Yield = 2 });
            Assert.AreEqual(GroundZone.Quarry, Zone(map, 7, 8, Core, None));
        }

        [Test]
        public void YardFollowsCore()
        {
            MapData map = Map();
            Assert.AreEqual(GroundZone.CoreYard, Zone(map, 12, 12, Core, None));
            Assert.AreEqual(GroundZone.Field, Zone(map, 13, 10, Core, None));
            Assert.AreEqual(GroundZone.Field, Zone(map, 12, 12, new TileCoord(4, 10), None));
        }

        [Test]
        public void FieldIsStableAndVaried()
        {
            var seen = new HashSet<FieldKind>();
            int differ = 0;
            for (int x = 0; x < 16; x++)
            for (int y = 0; y < 16; y++)
            {
                var t = new TileCoord(x, y);
                FieldKind a = GroundZones.FieldOf(109, t);
                Assert.AreEqual(a, GroundZones.FieldOf(109, t));
                seen.Add(a);
                if (a != GroundZones.FieldOf(116, t)) differ++;
            }
            Assert.AreEqual(3, seen.Count, "meadow, dry grass and dirt all occur");
            Assert.GreaterOrEqual(differ, 64, "two seeds give two different maps");
        }

        [Test]
        public void VariantInRange()
        {
            for (int x = 0; x < 16; x++)
            for (int y = 0; y < 16; y++)
            {
                int v = GroundZones.Variant(109, new TileCoord(x, y), 4);
                Assert.That(v, Is.InRange(0, 3));
            }
        }
    }
}
