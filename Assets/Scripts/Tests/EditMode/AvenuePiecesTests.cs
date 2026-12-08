using System.Collections.Generic;
using Crookedile.Gameplay.City;
using NUnit.Framework;
using UnityEngine;

namespace Crookedile.Tests
{
    /// <summary>Each avenue cell picks the right half-avenue piece and turns it to face the right way.</summary>
    public class AvenuePiecesTests
    {
        private static readonly Vector2[] Midpoints =
        {
            new Vector2(0.5f, 1f),
            new Vector2(1f, 0.5f),
            new Vector2(0.5f, 0f),
            new Vector2(0f, 0.5f),
        };

        private readonly HashSet<Vector2Int> _avenue = new HashSet<Vector2Int>();
        private readonly HashSet<Vector2Int> _street = new HashSet<Vector2Int>();
        private readonly HashSet<Vector2Int> _river = new HashSet<Vector2Int>();

        [SetUp]
        public void Clear()
        {
            _avenue.Clear();
            _street.Clear();
            _river.Clear();
        }

        private void Paint(RectInt cells)
        {
            foreach (Vector2Int cell in cells.allPositionsWithin)
            {
                _avenue.Add(cell);
            }
        }

        private AvenuePieces.Piece Pick(int row, int column)
        {
            return AvenuePieces.Pick(
                new Vector2Int(row, column),
                at =>
                    _avenue.Contains(at) ? CityMapData.Road.Avenue
                    : _street.Contains(at) ? CityMapData.Road.Street
                    : CityMapData.Road.None,
                at => _river.Contains(at)
            );
        }

        // The piece's side pieceSide shows on the cell's world side worldSide.
        private static void AssertShows(AvenuePieces.Piece piece, int worldSide, int pieceSide)
        {
            Vector2 sampled = AvenuePieces.TransformUv(
                Midpoints[worldSide],
                piece.QuarterTurns,
                piece.Flip
            );
            Assert.That(
                (sampled - Midpoints[pieceSide]).sqrMagnitude,
                Is.LessThan(1e-4f),
                $"world side {worldSide} should show piece side {pieceSide}"
            );
        }

        private static readonly Vector2Int[] StraightFamily =
        {
            AvenuePieces.Straight,
            AvenuePieces.Crosswalk,
            AvenuePieces.Manhole,
            AvenuePieces.StormDrain,
            AvenuePieces.JeepneyStop,
        };

        [Test]
        public void StraightHalvesPutTheirCurbOutside()
        {
            // Rows 2 and 3 are the avenue's two halves, running along the columns.
            Paint(new RectInt(2, 0, 2, 10));
            AvenuePieces.Piece west = Pick(2, 5);
            AvenuePieces.Piece east = Pick(3, 5);
            CollectionAssert.Contains(StraightFamily, west.Cell);
            CollectionAssert.Contains(StraightFamily, east.Cell);
            AssertShows(west, AvenuePieces.W, AvenuePieces.W);
            AssertShows(east, AvenuePieces.E, AvenuePieces.W);
        }

        [Test]
        public void StreetsJoinOnOneSideAndCrossOnBoth()
        {
            Paint(new RectInt(2, 0, 2, 10));
            _street.Add(new Vector2Int(1, 5));
            Assert.AreEqual(AvenuePieces.StreetJoins, Pick(2, 5).Cell);
            CollectionAssert.Contains(StraightFamily, Pick(3, 5).Cell);

            _street.Add(new Vector2Int(4, 5));
            Assert.AreEqual(AvenuePieces.StreetCrosses, Pick(2, 5).Cell);
            Assert.AreEqual(AvenuePieces.StreetCrosses, Pick(3, 5).Cell);
        }

        [Test]
        public void EndCapsCloseBothHalvesOneMirrored()
        {
            Paint(new RectInt(2, 0, 2, 6));
            AvenuePieces.Piece west = Pick(2, 5);
            AvenuePieces.Piece east = Pick(3, 5);
            Assert.AreEqual(AvenuePieces.End, west.Cell);
            Assert.AreEqual(AvenuePieces.End, east.Cell);
            // The closed top faces north on both; each half's partner side faces the other half.
            AssertShows(west, AvenuePieces.N, AvenuePieces.N);
            AssertShows(west, AvenuePieces.E, AvenuePieces.E);
            AssertShows(east, AvenuePieces.N, AvenuePieces.N);
            AssertShows(east, AvenuePieces.W, AvenuePieces.E);
            Assert.AreNotEqual(west.Flip, east.Flip);
        }

        [Test]
        public void BendsUseOuterCornerEdgesAndAnIsland()
        {
            // From the south along rows 2-3, turning east along columns 4-5.
            Paint(new RectInt(2, 0, 2, 6));
            Paint(new RectInt(2, 4, 8, 2));
            Assert.AreEqual(AvenuePieces.OuterCorner, Pick(2, 5).Cell);
            Assert.AreEqual(AvenuePieces.JunctionEdge, Pick(3, 5).Cell);
            Assert.AreEqual(AvenuePieces.JunctionEdge, Pick(2, 4).Cell);

            AvenuePieces.Piece island = Pick(3, 4);
            Assert.AreEqual(AvenuePieces.Island, island.Cell);
            // The open corner is to the east and south: the island's corner points there.
            AssertShows(island, AvenuePieces.S, AvenuePieces.S);
            AssertShows(island, AvenuePieces.E, AvenuePieces.E);
        }

        [Test]
        public void AvenueOverARiverIsABridge()
        {
            Paint(new RectInt(2, 0, 2, 10));
            _river.Add(new Vector2Int(2, 5));
            Assert.AreEqual(AvenuePieces.Bridge, Pick(2, 5).Cell);
        }
    }
}
