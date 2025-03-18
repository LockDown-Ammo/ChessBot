namespace ChessBot.Core
{
    using System;
    using static System.Math;
    
    public class Searcher
    {
        private readonly Board board;
        private readonly MoveGenerator moveGen;
        
        public bool searchCancelled;
        public event Action<Move>? OnSearchComplete;
        
        private Move bestMove;
        
        public Searcher(Board board)
        {
            this.board = board;
            moveGen = new MoveGenerator();
        }

        public void StartSearch()
        {
            searchCancelled = false;
            bestMove = Move.NullMove;

            RunSearch();
            
            if (bestMove.isNull)
            {
                bestMove = moveGen.GenerateMoves(board)[0];
            }
            OnSearchComplete?.Invoke(bestMove);
            searchCancelled = false;

        }

        private void RunSearch()
        {
            Search();
        }

        private int Search()
        {
            if (searchCancelled)
            {
                return 0;
            }

            var moves = moveGen.GenerateMoves(board);
            Random rnd = new Random();
            bestMove = moves[rnd.Next(0, moves.Length - 1)];
            return 0;
        }
        public void EndSearch()
        {
            searchCancelled = true;
        }

        public Move GetSearchResult()
        {
            return bestMove;
        }
        
        public void ResetForNewPosition()
        {
            return;
        }
    }
}