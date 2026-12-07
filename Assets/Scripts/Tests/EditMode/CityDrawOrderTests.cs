using System.Collections.Generic;
using Crookedile.Gameplay.City;
using NUnit.Framework;
using UnityEngine;

namespace Crookedile.Tests
{
    /// <summary>City buildings draw back to front, including touching lots of different sizes.</summary>
    public class CityDrawOrderTests
    {
        // RectInt(row, column, rows, columns).
        private static int[] Order(params RectInt[] lots)
        {
            List<CityMapData.Building> buildings = new List<CityMapData.Building>();
            foreach (RectInt lot in lots)
            {
                buildings.Add(new CityMapData.Building(lot, 1f));
            }

            return CityMapView.DrawOrder(buildings);
        }

        [Test]
        public void TouchingLotsWithTheSameFrontDepthSortByPosition()
        {
            // A two-row lot and a one-cell lot beside its back half: both front cells sit at the same depth.
            int[] order = Order(new RectInt(1, 1, 1, 1), new RectInt(0, 0, 2, 1));
            Assert.Less(order[1], order[0]);
        }

        [Test]
        public void SmallLotBesideALongLotsBackDrawsInFront()
        {
            // Its front cell is behind the long lot's front cell, but the small lot stands in front of the long lot.
            int[] order = Order(new RectInt(0, 0, 5, 3), new RectInt(3, 4, 1, 1));
            Assert.Less(order[0], order[1]);
        }

        [Test]
        public void PackedRandomLotsRespectEveryPair()
        {
            System.Random rng = new System.Random(7);
            List<RectInt> lots = new List<RectInt>();
            bool[,] taken = new bool[24, 24];
            for (int attempt = 0; attempt < 600; attempt++)
            {
                RectInt lot = new RectInt(
                    rng.Next(23),
                    rng.Next(23),
                    rng.Next(1, 3),
                    rng.Next(1, 3)
                );
                if (Fits(taken, lot))
                {
                    foreach (Vector2Int cell in lot.allPositionsWithin)
                    {
                        taken[cell.x, cell.y] = true;
                    }

                    lots.Add(lot);
                }
            }

            int[] order = Order(lots.ToArray());
            for (int a = 0; a < lots.Count; a++)
            {
                for (int b = 0; b < lots.Count; b++)
                {
                    if (CityMapView.Behind(lots[a], lots[b]))
                    {
                        Assert.Less(order[a], order[b], $"{lots[a]} should draw before {lots[b]}");
                    }
                }
            }
        }

        private static bool Fits(bool[,] taken, RectInt lot)
        {
            if (lot.xMax > taken.GetLength(0) || lot.yMax > taken.GetLength(1))
            {
                return false;
            }

            foreach (Vector2Int cell in lot.allPositionsWithin)
            {
                if (taken[cell.x, cell.y])
                {
                    return false;
                }
            }

            return true;
        }
    }
}
