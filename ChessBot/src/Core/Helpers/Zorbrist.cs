namespace ChessBot.Core
{
    using System;

    public static class Zorbrist
    {
        public static readonly ulong[,] PieceKeys = new ulong[Piece.MaxPieceIndex + 1, 64];
        public static readonly ulong[] CastlingKeys = new ulong[16];
        public static readonly ulong[] EnPassantKeys = new ulong[9];
        public static readonly ulong blackMove;


        static Zorbrist()
        {
            const int seed = 29426028; // From internet as I am assuming they found it as to make good key. I don't wanna test.
            Random rnd = new Random(seed);
            
            // Below order and number of each keys is also from same place in internet as changing would have resulted in different random numbers
            // Like why do we need 16 Castling keys? I could have done it in 8. But can't change. 
            // I mean I know I won't have any branching due to if statements with 16.
            // So I guess better performance. But it honestly would not have made that big of a difference as its not used enough times.
            for (int sqIndex = 0; sqIndex < 64; sqIndex++)
            {
                foreach (int piece in Piece.PieceIndices)
                {
                    PieceKeys[piece, sqIndex] = RandomUlong(rnd);
                }
            }
            for (int i = 0; i < CastlingKeys.Length; i++)
            {
                CastlingKeys[i] = RandomUlong(rnd);
            }
            for (int i = 0; i < EnPassantKeys.Length; i++)
            {
                EnPassantKeys[i] = i == 0 ? 0 : RandomUlong(rnd);
            }

            blackMove = RandomUlong(rnd);
        }

        public static ulong GenerateKeyForBoard(Board board)
        {
            ulong key = 0;
            for (int sqIndex = 0; sqIndex < 64; sqIndex++)
            {
                int piece = board.Square[sqIndex];
                if (Piece.PieceType(piece) != Piece.None)
                {
                    key ^= PieceKeys[piece, sqIndex];
                }
            }

            key ^= EnPassantKeys[board.CurrentGameState.enPassantFile];
            key ^= CastlingKeys[board.CurrentGameState.castlingRights];
            if (board.MoveColour == Piece.Black)
            {
                key ^= blackMove;
            }

            return key;
        }

        private static ulong RandomUlong(Random rnd)
        {
            byte[] buffer = new byte[8];
            rnd.NextBytes(buffer);
            return BitConverter.ToUInt64(buffer, 0);
        }
    }
}