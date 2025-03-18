using System;
namespace ChessBot.Core
{
    public readonly struct Coord: IComparable<Coord>
    {
        public readonly int fileIndex;
        public readonly int rankIndex;

        public Coord(int fileIndex, int rankIndex)
        {
            this.fileIndex = fileIndex;
            this.rankIndex = rankIndex;
        }

        public Coord(int sqIndex)
        {
            this.fileIndex = BoardHelper.fileIndex(sqIndex);
            this.rankIndex = BoardHelper.fileIndex(sqIndex);
        }

        public bool isLightSquare()
        {
            return (fileIndex + rankIndex) % 2 != 0;
        }

        public int CompareTo(Coord coordB)
        {
            return (fileIndex == coordB.fileIndex && rankIndex == coordB.rankIndex) ? 0 : 1;
        }
        
        public static Coord operator +(Coord a, Coord b) => new Coord(a.fileIndex + b.fileIndex, a.rankIndex + b.rankIndex);
        public static Coord operator -(Coord a, Coord b) => new Coord(a.fileIndex - b.fileIndex, a.rankIndex - b.rankIndex);
        public static Coord operator *(int m, Coord a) => new Coord(a.fileIndex * m, a.rankIndex * m);
        public static Coord operator *(Coord a, int m) => new Coord(a.fileIndex * m, a.rankIndex * m);
        public static Coord operator /(Coord a, int m) => new Coord(a.fileIndex / m, a.rankIndex / m);

        public bool isValidSquare()
        {
            return fileIndex >= 0 && fileIndex < 8 && rankIndex >= 0 && rankIndex < 8;
        }

        public int SquareIndex => BoardHelper.IndexFromCoord(this);

    }
}