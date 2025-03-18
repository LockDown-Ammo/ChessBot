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
        
        public static GameResult GetGameResult(Board board, MoveGenerator moveGenerator = null, Span<Move> moves = new(), bool MovesCached = false)
        {
            if(!MovesCached || moveGenerator == null)
            {
                moveGenerator = new MoveGenerator();
                moves = moveGenerator.GenerateMoves(board);
            }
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
            
            int repCount = board.RepetitionPositionHistory.Count((x => x == board.CurrentGameState.hash));
            if (repCount >= 3)
            {
                return GameResult.Repetition;
            }

            return GameResult.InProgress;
        }
    }
}