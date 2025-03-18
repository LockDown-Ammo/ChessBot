using System;
using static System.Math;

namespace ChessBot.Core
{
    public class MoveHelper
    {
        public static Move GetMoveFromUCIName(string moveName, Board board)
        {
            int startSq = BoardHelper.SqIndexFromName(moveName.Substring(0, 2));
            int targetSq = BoardHelper.SqIndexFromName(moveName.Substring(2, 2));

            int startPiece = board.Square[startSq];
            int startPieceType = Piece.PieceType(startPiece);
            int moveFlag = Move.NormalFlag;

            if (startPieceType == Piece.Pawn)
            {
                if (moveName.Length > 4)
                {
                    moveFlag = moveName[^1] switch
                    {
                        'q' => Move.PromoteToQueenFlag,
                        'r' => Move.PromoteToRookFlag,
                        'b' => Move.PromoteToBishopFlag,
                        'k' => Move.PromoteToKnightFlag,
                        _ => Move.NormalFlag
                    };
                }
                else if (Abs(targetSq - startSq) == 16)
                {
                    moveFlag = Move.PawnTwoMoveFlag;
                }
                else if (Abs(targetSq - startSq) != 8 && board.Square[targetSq] == Piece.None)
                {
                    moveFlag = Move.EnPassantFlag;
                }
            }
            else if (startPieceType == Piece.King && Abs(targetSq - startSq) > 1 && Abs(targetSq - startSq) < 7)
            {
                moveFlag = Move.CastleFlag;
            }
            return new Move(startSq, targetSq, moveFlag);
        }

        public static string GetUCINameFromMove(Move move)
        {
            string startSqName = BoardHelper.SqNameFromIndex(move.startSquare);
            string targetSqName = BoardHelper.SqNameFromIndex(move.targetSquare);
            string moveName = startSqName + targetSqName;
            if (move.isPromotion)
            {
                moveName += Piece.GetSymbol(move.PromotionPiece | Piece.Black);
            }
            return moveName;
        }
    }
}