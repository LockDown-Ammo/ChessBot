using static System.Math;

namespace ChessBot.Core
{
    public static class Bits
    {
        public const ulong FileA = 0x101010101010101;
        public const ulong Rank1 = 0b11111111;

        public const ulong WhiteKingsideMask = 1ul << BoardHelper.f1 | 1ul << BoardHelper.g1;
        public const ulong BlackKingsideMask = 1ul << BoardHelper.f8 | 1ul << BoardHelper.g8;

        public const ulong WhiteQueensideMask = 1ul << BoardHelper.d1 | 1ul << BoardHelper.c1;
        public const ulong BlackQueensideMask = 1ul << BoardHelper.d8 | 1ul << BoardHelper.c8;
        
        public const ulong WhiteQueensideMask2 = WhiteQueensideMask | 1ul << BoardHelper.b1;
        public const ulong BlackQueensideMask2 = BlackQueensideMask | 1ul << BoardHelper.b8;

        public static readonly ulong[] WhitePassedPawnMask;
        public static readonly ulong[] BlackPassedPawnMask;

        public static readonly ulong[] WhitePawnSupportMask;
        public static readonly ulong[] BlackPawnSupportMask;

        public static readonly ulong[] RankMask;
        
        public static readonly ulong[] FileMask;
        public static readonly ulong[] AdjacentFileMasks;

        public static readonly ulong[] KingSafetyMask;

        public static readonly ulong[] WhiteForwardFileMask;
        public static readonly ulong[] BlackForwardFileMask;
        
        public static readonly ulong[] TripleFileMask;

        static Bits()
        {
            FileMask = new ulong[8];
            RankMask = new ulong[8];
            AdjacentFileMasks = new ulong[8];

            for (int i = 0; i < 8; i++)
            {
                FileMask[i] = FileA << i;
                RankMask[i] = Rank1 << i * 8;
                ulong left = i > 0 ? FileA << (i - 1) : 0;
                ulong right = i < 7 ? FileA << (i + 1) : 0;
                AdjacentFileMasks[i] = left | right;
            }

            TripleFileMask = new ulong[8];
            for (int i = 0; i < 8; i++)
            {
                int clampedFile = Clamp(i, 1, 6);
                TripleFileMask[i] = FileMask[clampedFile] | AdjacentFileMasks[clampedFile];
            }

            WhitePassedPawnMask = new ulong[64];
            BlackPassedPawnMask = new ulong[64];
            WhitePawnSupportMask = new ulong[64];
            BlackPawnSupportMask = new ulong[64];
            WhiteForwardFileMask = new ulong[64];
            BlackForwardFileMask = new ulong[64];

            for (int square = 0; square < 64; square++)
            {
                int file = BoardHelper.fileIndex(square);
                int rank = BoardHelper.rankIndex(square);
                ulong adjacentFiles = FileA << Max(0, file - 1) | FileA << Min(7, file + 1);
                ulong whiteForwardMask = ~(ulong.MaxValue >> (64 - 8 * (rank + 1)));
                ulong blackForwardMask = ((1ul << 8 * rank) - 1);

                WhitePassedPawnMask[square] = (FileA << file | adjacentFiles) & whiteForwardMask;
                BlackPassedPawnMask[square] = (FileA << file | adjacentFiles) & blackForwardMask;
                ulong adjacent = (1ul << (square - 1) | 1ul << (square + 1)) & adjacentFiles;
                WhitePawnSupportMask[square] = adjacent | BitBoard.Shift(adjacent, -8);
                BlackPawnSupportMask[square] = adjacent | BitBoard.Shift(adjacent, +8);

                WhiteForwardFileMask[square] = whiteForwardMask & FileMask[file];
                BlackForwardFileMask[square] = blackForwardMask & FileMask[file];
            }

            KingSafetyMask = new ulong[64];
            for (int i = 0; i < 64; i++)
            {
                KingSafetyMask[i] = PreComputedMoveData.kingAttackBitboards[i] | (1ul << i);
            }
        }
    }
}