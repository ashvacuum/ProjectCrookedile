using System;
using UnityEngine;

namespace Crookedile.Gameplay.City
{
    // Picks an avenue cell's piece from the avenue atlas (docs/reference/avenue-atlas-prompts.csv) and how to turn it.
    // An avenue is two cells wide and each cell draws half of it, so a piece is chosen from where the cell's partner
    // and the rest of the avenue lie, not from a four-neighbour mask like a street. Every piece is painted with the
    // avenue running top to bottom (N-S), its outer curb on the left (W) and its partner cell on the right (E).
    public static class AvenuePieces
    {
        // Atlas cells (row, column) in the avenue atlas.
        public static readonly Vector2Int Straight = new Vector2Int(0, 0);
        public static readonly Vector2Int Crosswalk = new Vector2Int(0, 1);
        public static readonly Vector2Int StreetJoins = new Vector2Int(0, 2);
        public static readonly Vector2Int StreetCrosses = new Vector2Int(0, 3);
        public static readonly Vector2Int JunctionEdge = new Vector2Int(1, 0);
        public static readonly Vector2Int OuterCorner = new Vector2Int(1, 1);
        public static readonly Vector2Int Island = new Vector2Int(1, 2);
        public static readonly Vector2Int Box = new Vector2Int(1, 3);
        public static readonly Vector2Int End = new Vector2Int(2, 0);
        public static readonly Vector2Int Manhole = new Vector2Int(2, 1);
        public static readonly Vector2Int JeepneyStop = new Vector2Int(2, 2);
        public static readonly Vector2Int StormDrain = new Vector2Int(2, 3);
        public static readonly Vector2Int Bridge = new Vector2Int(3, 0);

        // Directions in the map's frame, matching CityMapView: N = +column, E = +row.
        public const int N = 0;
        public const int E = 1;
        public const int S = 2;
        public const int W = 3;

        private static readonly Vector2Int[] Steps =
        {
            new Vector2Int(0, 1),
            new Vector2Int(1, 0),
            new Vector2Int(0, -1),
            new Vector2Int(-1, 0),
        };

        // Each side's midpoint in cell uv (uv.x along +row, uv.y along +column).
        private static readonly Vector2[] SideMidpoints =
        {
            new Vector2(0.5f, 1f),
            new Vector2(1f, 0.5f),
            new Vector2(0.5f, 0f),
            new Vector2(0f, 0.5f),
        };

        public readonly struct Piece
        {
            public readonly Vector2Int Cell;
            public readonly int QuarterTurns;
            public readonly bool Flip;

            public Piece(Vector2Int cell, int quarterTurns, bool flip)
            {
                Cell = cell;
                QuarterTurns = quarterTurns;
                Flip = flip;
            }
        }

        // The half-cube shader's TransformAtlasUV for baked cells: quarter turns, then a mirror across uv.x.
        public static Vector2 TransformUv(Vector2 uv, int quarterTurns, bool flip)
        {
            switch (quarterTurns)
            {
                case 1:
                    uv = new Vector2(uv.y, 1f - uv.x);
                    break;
                case 2:
                    uv = new Vector2(1f - uv.x, 1f - uv.y);
                    break;
                case 3:
                    uv = new Vector2(1f - uv.y, uv.x);
                    break;
            }

            return flip ? new Vector2(1f - uv.x, uv.y) : uv;
        }

        public static Piece Pick(
            Vector2Int cell,
            Func<Vector2Int, CityMapData.Road> roadAt,
            Func<Vector2Int, bool> isRiver
        )
        {
            bool Avenue(Vector2Int at) => roadAt(at) == CityMapData.Road.Avenue;
            bool Street(Vector2Int at) => roadAt(at) == CityMapData.Road.Street;

            int count = 0;
            int missing = -1;
            for (int side = 0; side < 4; side++)
            {
                if (Avenue(cell + Steps[side]))
                {
                    count++;
                }
                else
                {
                    missing = side;
                }
            }

            if (count == 4)
            {
                // Inside a junction: an island where exactly one diagonal is open land, else plain asphalt.
                int openCorner = -1;
                int openCorners = 0;
                for (int side = 0; side < 4; side++)
                {
                    if (!Avenue(cell + Steps[side] + Steps[(side + 1) % 4]))
                    {
                        openCorner = side;
                        openCorners++;
                    }
                }

                // The island sits in the piece's E-S corner, put between world sides openCorner and openCorner + 1.
                return openCorners == 1
                    ? Corner(Island, openCorner)
                    : new Piece(Box, 0, false);
            }

            if (count == 3)
            {
                int outer = missing;
                int inner = (outer + 2) % 4;
                int along = (outer + 1) % 4;
                Vector2Int partner = cell + Steps[inner];
                bool straight =
                    Avenue(partner + Steps[along])
                    && Avenue(partner + Steps[(along + 2) % 4])
                    && !Avenue(partner + Steps[inner]);
                Vector2Int piece = straight
                    ? StraightLook(cell, partner, outer, inner, along, Street, isRiver)
                    : JunctionEdge;
                return Orient(piece, W, outer, N, along);
            }

            if (count == 2 && missing >= 0)
            {
                int first = -1;
                int second = -1;
                for (int side = 0; side < 4; side++)
                {
                    if (Avenue(cell + Steps[side]))
                    {
                        if (first < 0)
                        {
                            first = side;
                        }
                        else
                        {
                            second = side;
                        }
                    }
                }

                // Opposite neighbours would be a one-cell avenue, which the generator never paints.
                if ((first + 2) % 4 == second)
                {
                    return new Piece(Box, 0, false);
                }

                bool firstRuns = Avenue(cell + (Steps[first] * 2));
                bool secondRuns = Avenue(cell + (Steps[second] * 2));
                if (firstRuns == secondRuns)
                {
                    // Both arms run on: the outside of a bend. Its sidewalk is on the piece's N and W, its asphalt
                    // on E and S, which go to the two arms.
                    return Corner(OuterCorner, (first + 1) % 4 == second ? first : second);
                }

                // Only one arm runs on: the avenue stops here, its partner across the other arm.
                int runs = firstRuns ? first : second;
                int across = firstRuns ? second : first;
                return Orient(End, S, runs, E, across);
            }

            return new Piece(Box, 0, false);
        }

        // A straight half: a bridge over a river, an opening where a street joins, else a seeded straight variant.
        private static Vector2Int StraightLook(
            Vector2Int cell,
            Vector2Int partner,
            int outer,
            int inner,
            int along,
            Func<Vector2Int, bool> street,
            Func<Vector2Int, bool> isRiver
        )
        {
            if (isRiver(cell))
            {
                return Bridge;
            }

            // A street on both sides crosses the avenue, so both halves open the median; on one side it only joins.
            if (street(cell + Steps[outer]))
            {
                return street(partner + Steps[inner]) ? StreetCrosses : StreetJoins;
            }

            // Cosmetic only. The crosswalk hashes the pair's position, so both halves of the avenue carry it.
            bool alongColumns = along == N || along == S;
            int alongCoord = alongColumns ? cell.y : cell.x;
            int pairCoord = alongColumns ? Mathf.Min(cell.x, partner.x) : Mathf.Min(cell.y, partner.y);
            if (Hash(alongCoord, pairCoord, 0x41) % 14 == 0)
            {
                return Crosswalk;
            }

            switch (Hash(cell.x, cell.y, 0x13) % 24)
            {
                case 0:
                    return Manhole;
                case 1:
                    return StormDrain;
                case 2:
                    return JeepneyStop;
                default:
                    return Straight;
            }
        }

        // A corner piece (painted between its E and S sides) turned so that corner lies between world sides
        // clockwise and clockwise + 1. A plain turn, never a mirror.
        private static Piece Corner(Vector2Int cell, int clockwise)
        {
            return Orient(cell, E, clockwise, S, (clockwise + 1) % 4);
        }

        // The turn and mirror that put the piece's side pieceA on world side worldA and pieceB on worldB (two
        // perpendicular sides fix it). Tries the eight ways a square can lie, the same transforms the shader applies.
        private static Piece Orient(Vector2Int cell, int pieceA, int worldA, int pieceB, int worldB)
        {
            for (int flip = 0; flip < 2; flip++)
            {
                for (int turns = 0; turns < 4; turns++)
                {
                    if (
                        Shows(worldA, pieceA, turns, flip == 1)
                        && Shows(worldB, pieceB, turns, flip == 1)
                    )
                    {
                        return new Piece(cell, turns, flip == 1);
                    }
                }
            }

            return new Piece(cell, 0, false);
        }

        private static bool Shows(int worldSide, int pieceSide, int turns, bool flip)
        {
            Vector2 sampled = TransformUv(SideMidpoints[worldSide], turns, flip);
            return (sampled - SideMidpoints[pieceSide]).sqrMagnitude < 1e-4f;
        }

        private static int Hash(int a, int b, int salt)
        {
            unchecked
            {
                int hash = (a * 73856093) ^ (b * 19349663) ^ (salt * 83492791);
                return hash & 0x7fffffff;
            }
        }
    }
}
