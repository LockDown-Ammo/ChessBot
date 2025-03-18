namespace ChessBot.Core
{
    public static class BoardHelper
    {
        public static readonly Coord[] RookDirections =
            { new Coord(-1, 0), new Coord(1, 0), new Coord(0, 1), new Coord(0, -1) };

        public static readonly Coord[] BishopDirections =
            { new Coord(-1, 1), new Coord(1, 1), new Coord(1, -1), new Coord(-1, -1) };

        public const string files = "abcdefgh";
        public const string ranks = "12345678";

        public const int a1 = 0;
        public const int b1 = 1;
        public const int c1 = 2;
        public const int d1 = 3;
        public const int e1 = 4;
        public const int f1 = 5;
        public const int g1 = 6;
        public const int h1 = 7;

        public const int a8 = 56;
        public const int b8 = 57;
        public const int c8 = 58;
        public const int d8 = 59;
        public const int e8 = 60;
        public const int f8 = 61;
        public const int g8 = 62;
        public const int h8 = 63;

        public static int fileIndex(int sqIndex)
        {
            return sqIndex & 0b000111;
        }
        public static int rankIndex(int sqIndex)
        {
            return sqIndex >> 3;
        }

        public static int IndexFromCoord(int fileIndex, int rankIndex)
        {
            return rankIndex * 8 + fileIndex;
        }
        public static int IndexFromCoord(Coord coord)
        {
            return IndexFromCoord(coord.fileIndex, coord.rankIndex);
        }
        public static Coord CoordFromIndex(int sqIndex)
        {
            return new Coord(fileIndex(sqIndex), rankIndex(sqIndex));
        }

        public static bool LightSquare(int fileIndex, int rankIndex)
        {
            return (fileIndex + rankIndex) % 2 != 0;
        }
        public static bool LightSquare(int sqIndex)
        {
            return LightSquare(fileIndex(sqIndex), rankIndex(sqIndex));
        }

        public static string SqNameFromCoord(int fileIndex, int rankIndex)
        {
            return files[fileIndex] + "" + ranks[rankIndex];
        }
        public static string SqNameFromCoord(Coord coord)
        {
            return SqNameFromCoord(coord.fileIndex, coord.rankIndex);
        }
        public static string SqNameFromIndex(int sqIndex)
        {
            return SqNameFromCoord(CoordFromIndex(sqIndex));
        }

        public static int SqIndexFromName(string name)
        {
            char fileName = name[0];
            char rankName = name[1];
            int fileIndex = files.IndexOf(fileName);
            int rankIndex = ranks.IndexOf(rankName);
            return IndexFromCoord(fileIndex, rankIndex);
        }

        public static bool isValidCoord(int file, int rank)
        {
            return file >= 0 && file < 8 && rank >= 0 && rank < 8;
        }
    }
}