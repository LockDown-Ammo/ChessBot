using System;

namespace ChessBot.Core
{
    public static class GameResultChecker
    {

        public static bool isDraw(GameResult gameResult)
        {
            return gameResult == GameResult.Stalemate || gameResult == GameResult.Repetition ||
                   gameResult == GameResult.FiftyMoveRule;
        }
        
        public static GameResult GetGameResult(Board board)
        {
            MoveGenerator moveGenerator = new MoveGenerator();
            Span<Move> moves = moveGenerator.GenerateMoves(board);
            if (moves.Length == 0)
            {
                if (moveGenerator.inCheck)
                {
                    return board.IsWhiteToMove ? GameResult.WhiteMated : GameResult.BlackMated;
                }

                return GameResult.Stalemate;
            }

            if (board.fiftyMoveCounter >= 100)
            {
                return GameResult.FiftyMoveRule;
            }

            return GameResult.InProgress;
        }
    }
}