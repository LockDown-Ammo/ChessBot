using System.Numerics;

namespace ChessBot.Core
{
    public static class BitBoard
    {
        
        public const ulong notAFile = ~Bits.FileA;
        public const ulong notHFile = ~(Bits.FileA << 7);

        public static int PopLSB(ref ulong bb)
        {
            int i = BitOperations.TrailingZeroCount(bb);
            bb &= (bb - 1);
            return i;
        }

        public static int BitScan(ulong bb, bool reverse = false)
        {
            return reverse ? 63 - BitOperations.LeadingZeroCount(bb) : BitOperations.TrailingZeroCount(bb);
        }
        public static void SetSquare(ref ulong bb, int sqIndex)
        {
            bb |= 1ul << sqIndex;
        }
        public static void ClearSquare(ref ulong bb, int sqIndex)
        {
            bb &= ~(1ul << sqIndex);
        }
        public static void ToggleSquare(ref ulong bb, int sqIndex)
        {
            bb ^= 1ul << sqIndex;
        }
        
        public static void ToggleSquare(ref ulong bb, int sqIndex1, int sqIndex2)
        {
            bb ^= (1ul << sqIndex1) | (1ul << sqIndex2);
        }

        public static bool HasSquare(ulong bb, int sqIndex)
        {
            return ((bb >> sqIndex) & 1ul) != 0;
        }
        public static ulong Shift(ulong bb, int num)
        {
            if (num > 0)
            {
                return bb << num;
            }
            return bb >> -num;
        }
        
        public static ulong PawnAttacks(ulong pawnBB, bool isWhite)
        {
            if (isWhite)
            {
                return ((pawnBB << 9) & notAFile) | ((pawnBB << 7) & notHFile);
            }
            return ((pawnBB >> 7) & notAFile) | ((pawnBB >> 9) & notHFile);
        }
    }
}