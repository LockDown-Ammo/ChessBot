namespace ChessBot.Core
{
    using System.Collections.Generic;
    using static System.Math;

    public static class PreComputedMoveData
    {
        public static readonly ulong[,] alignMask;
        public static readonly ulong[,] dirRayMask;
        public static readonly int[,] dirVectorOffset;

        public static readonly int[] dirOffsets = { 8, -8, -1, 1, 7, -7, 9, -9 };

        static readonly Coord[] dirOffsetCoords =
        {
            new Coord(0, 1),
            new Coord(0, -1),
            new Coord(-1, 0),
            new Coord(1, 0),
            new Coord(-1, 1),
            new Coord(1, -1),
            new Coord(1, 1),
            new Coord(-1, -1)
        };

        public static readonly int[][] numSqToEdge;

        public static readonly byte[][] knightMoves;
        public static readonly byte[][] kingMoves;

        public static readonly byte[][] pawnAttackDirections =
        {
            new byte[] { 4, 6 },
            new byte[] { 7, 5 }
        };

        public static readonly int[][] pawnAttacksWhite;
        public static readonly int[][] pawnAttacksBlack;
        public static readonly int[] dirLookup;

        public static readonly ulong[] kingAttackBitboards;
        public static readonly ulong[] knightAttackBitboards;
        public static readonly ulong[][] pawnAttackBitboards;

        public static readonly ulong[] rookMoves;
        public static readonly ulong[] bishopMoves;
        public static readonly ulong[] queenMoves;

        public static int[,] OrthogonalDistance;
        public static int[,] kingDistance;
        public static int[] CentreManhattanDistance;

        public static int NumRookMovesToReachSquare(int startSquare, int targetSquare)
        {
            return OrthogonalDistance[startSquare, targetSquare];
        }

        public static int NumKingMovesToReachSquare(int startSquare, int targetSquare)
        {
            return kingDistance[startSquare, targetSquare];
        }

        static PreComputedMoveData()
        {
            int[] knightDirections = { 15, 17, -17, -15, 10, -6, 6, -10 };
            numSqToEdge = new int[64][];
            knightMoves = new byte[64][];
            kingMoves = new byte[64][];
            pawnAttacksWhite = new int[64][];
            pawnAttacksBlack = new int[64][];
            kingAttackBitboards = new ulong[64];
            knightAttackBitboards = new ulong[64];
            pawnAttackBitboards = new ulong[64][];
            rookMoves = new ulong[64];
            bishopMoves = new ulong[64];
            queenMoves = new ulong[64];
            dirRayMask = new ulong[8, 64];

            for (int sqIndex = 0; sqIndex < 64; sqIndex++)
            {
                int y = sqIndex / 8;
                int x = sqIndex - y * 8;

                int north = 7 - y;
                int south = y;
                int east = 7 - x;
                int west = x;

                numSqToEdge[sqIndex] = new int[8];
                numSqToEdge[sqIndex][0] = north;
                numSqToEdge[sqIndex][1] = south;
                numSqToEdge[sqIndex][2] = west;
                numSqToEdge[sqIndex][3] = east;
                numSqToEdge[sqIndex][4] = Min(north, west);
                numSqToEdge[sqIndex][5] = Min(south, east);
                numSqToEdge[sqIndex][6] = Min(north, east);
                numSqToEdge[sqIndex][7] = Min(south, west);

                List<byte> sqKnightMoves = new List<byte>();
                knightAttackBitboards[sqIndex] = 0;
                foreach (int knightMoveDir in knightDirections)
                {
                    int knightMoveSq = sqIndex + knightMoveDir;
                    if (knightMoveSq >= 0 && knightMoveSq < 64)
                    {
                        int newY = knightMoveSq / 8;
                        int newX = knightMoveSq - newY * 8;
                        int maxMoveDelta = Max(Abs(newY - y), Abs(newX - x));
                        if (maxMoveDelta == 2)
                        {
                            sqKnightMoves.Add((byte)knightMoveSq);
                            knightAttackBitboards[sqIndex] |= 1ul << knightMoveSq;
                        }
                    }
                }
                knightMoves[sqIndex] = sqKnightMoves.ToArray();
                
                List<byte> sqKingMoves = new List<byte>();
                kingAttackBitboards[sqIndex] = 0;
                foreach (int kingMoveDir in dirOffsets)
                {
                    int kingMoveSq = sqIndex + kingMoveDir;
                    if (kingMoveSq >= 0 && kingMoveSq < 64)
                    {
                        int newY = kingMoveSq / 8;
                        int newX = kingMoveSq - newY * 8;
                        int maxMoveDelta = Max(Abs(newY - y), Abs(newX - x));
                        if (maxMoveDelta == 1)
                        {
                            sqKingMoves.Add((byte)kingMoveSq);
                            kingAttackBitboards[sqIndex] |= 1ul << kingMoveSq;
                        }
                    }
                }
                kingMoves[sqIndex] = sqKingMoves.ToArray();
                
                List<int> whitePawnAtck = new List<int>();
                List<int> blackPawnAtck = new List<int>();
                pawnAttackBitboards[sqIndex] = new ulong[2];
                if (x > 0)
                {
                    if (y < 7)
                    {
                        whitePawnAtck.Add(sqIndex + 7);
                        pawnAttackBitboards[sqIndex][Board.WhiteIndex] |= 1ul << (sqIndex + 7);
                    }

                    if (y > 0)
                    {
                        blackPawnAtck.Add(sqIndex - 9);
                        pawnAttackBitboards[sqIndex][Board.BlackIndex] |= 1ul << (sqIndex - 9);
                    }
                }
                if (x < 7)
                {
                    
                    if (y < 7)
                    {
                        whitePawnAtck.Add(sqIndex + 9);
                        pawnAttackBitboards[sqIndex][Board.WhiteIndex] |= 1ul << (sqIndex + 9);
                    }

                    if (y > 0)
                    {
                        blackPawnAtck.Add(sqIndex - 7);
                        pawnAttackBitboards[sqIndex][Board.BlackIndex] |= 1ul << (sqIndex - 7);
                    }
                }
                pawnAttacksWhite[sqIndex] = whitePawnAtck.ToArray();
                pawnAttacksBlack[sqIndex] = blackPawnAtck.ToArray();
                
                Coord sqCoord = BoardHelper.CoordFromIndex(sqIndex);
                for (int dirIndex = 0; dirIndex < dirOffsetCoords.Length; dirIndex++)
                {
                    for (int i = 0; i < numSqToEdge[sqIndex][dirIndex]; i++)
                    {
                        Coord newCoord = sqCoord + dirOffsetCoords[dirIndex] * (i + 1);
                        if (newCoord.isValidSquare())
                        {
                            dirRayMask[dirIndex, sqIndex] |= 1ul << (BoardHelper.IndexFromCoord(newCoord));
                        }
                        else
                        {
                            break;
                        }
                    }
                }
                
                rookMoves[sqIndex] = dirRayMask[0, sqIndex] | dirRayMask[1, sqIndex] | dirRayMask[2, sqIndex] | dirRayMask[3, sqIndex];
                bishopMoves[sqIndex] = dirRayMask[4, sqIndex] | dirRayMask[5, sqIndex] | dirRayMask[6, sqIndex] | dirRayMask[7, sqIndex];
                queenMoves[sqIndex] = rookMoves[sqIndex] | bishopMoves[sqIndex];


            }

            OrthogonalDistance = new int[64, 64];
            kingDistance = new int[64, 64];
            CentreManhattanDistance = new int[64];
            for (int sqA = 0; sqA < 64; sqA++)
            {
                Coord coordA = BoardHelper.CoordFromIndex(sqA);
                int delXFromCenter = Max(3 - coordA.fileIndex, coordA.fileIndex - 4);
                int delYFromCenter = Max(3 - coordA.rankIndex, coordA.rankIndex - 4);
                CentreManhattanDistance[sqA] = delYFromCenter + delXFromCenter;
                for (int sqB = 0; sqB < 64; sqB++)
                {
                    Coord coordB = BoardHelper.CoordFromIndex(sqB);
                    int delX = Abs(coordB.fileIndex - coordA.fileIndex);
                    int delY = Abs(coordB.rankIndex - coordA.rankIndex);
                    OrthogonalDistance[sqA, sqB] = delX + delY;
                    kingDistance[sqA, sqB] = Max(delX, delY);
                }
            }

            alignMask = new ulong[64, 64];
            dirVectorOffset = new int[64, 64];
            for (int sqA = 0; sqA < 64; sqA++)
            {
                Coord coordA = BoardHelper.CoordFromIndex(sqA);
                for (int sqB = 0; sqB < 64; sqB++)
                {
                    Coord coordB = BoardHelper.CoordFromIndex(sqB);
                    Coord delta = coordB - coordA;
                    Coord dir = new Coord(Sign(delta.fileIndex), Sign(delta.rankIndex));
                    if (Abs(delta.fileIndex) == Abs(delta.rankIndex) || delta.fileIndex == 0 || delta.rankIndex == 0)
                    {
                        dirVectorOffset[sqA, sqB] = dir.SquareIndex;
                    }
                    for (int i = -8; i < 8; i++)
                    {
                        Coord newCoord = coordA + dir * i;
                        if (newCoord.isValidSquare())
                        {
                            alignMask[sqA, sqB] |= 1ul << BoardHelper.IndexFromCoord(newCoord);
                        }
                    }
                }
            }
            
            dirLookup = new int[127];
            for (int i = 0; i < 127; i++)
            {
                int offset = i - 63;
                int absOffset = Abs(offset);
                int absDir = 1;
                if (absOffset % 9 == 0)
                {
                    absDir = 9;
                }
                else if (absOffset % 8 == 0)
                {
                    absDir = 8;
                }
                else if (absOffset % 7 == 0)
                {
                    absDir = 7;
                }
                dirLookup[i] = absDir * Sign(offset);
            }
            
        }
    }
}