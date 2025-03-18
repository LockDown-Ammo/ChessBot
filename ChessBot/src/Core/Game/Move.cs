namespace ChessBot.Core
{
    public readonly struct Move
    {
        private readonly ushort moveValue;

        public const int NormalFlag = 0b0000;
        public const int CastleFlag = 0b001;
        public const int EnPassantFlag = 0b0010;
        public const int PawnTwoMoveFlag = 0b0011;

        public const int PromoteToQueenFlag = 0b0100;
        public const int PromoteToRookFlag = 0b0101;
        public const int PromoteToBishopFlag = 0b0110;
        public const int PromoteToKnightFlag = 0b0111;

        private const ushort StartSquareMask = 0b0000000000111111;
        private const ushort TargetSquareMask = 0b0000111111000000;
        private const ushort MoveFlagMask = 0b1111000000000000;

        public Move(ushort moveValue)
        {
            this.moveValue = moveValue;
        }

        public Move(int startSq, int targetSq)
        {
            moveValue = (ushort)((startSq) | (targetSq << 6));
        }
        
        public Move(int startSq, int targetSq, int moveFlag)
        {
            moveValue = (ushort)(startSq | (targetSq << 6) | (moveFlag << 12));
        }

        public ushort Value => moveValue;
        public bool isNull => moveValue == 0;

        public int startSquare => moveValue & StartSquareMask;
        public int targetSquare => (moveValue & TargetSquareMask) >> 6;
        public int MoveFlag => moveValue >> 12;
        public bool isPromotion => MoveFlag >= PromoteToQueenFlag;

        public int PromotionPiece
        {
            get
            {
                switch (MoveFlag)
                {
                    case PromoteToQueenFlag:
                        return Piece.Queen;
                    case PromoteToRookFlag:
                        return Piece.Rook;
                    case PromoteToBishopFlag:
                        return Piece.Bishop;
                    case PromoteToKnightFlag:
                        return Piece.Knight;
                    default:
                        return Piece.None;
                }
            }
        }
        public static Move NullMove => new Move(0);
        public static bool IsMoveEqual(Move a, Move b) => a.moveValue == b.moveValue;
    }
}