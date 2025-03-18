using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace ChessBot.Core{ 
    public static class FENHelper
    {
        public const string StartingPos = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

        public static PositionData PositionFromFEN(string fen)
        {
            PositionData loadPos = new(fen);
            return loadPos;
        }

        // public static string FENFromBoard(Board board)
        // {
        //     
        // }

        public readonly struct PositionData
        {
            public readonly string fen;
            
            public readonly ReadOnlyCollection<int> squares;
            public readonly bool whiteMove;

            public readonly bool whiteKingSideCastleRights;
            public readonly bool whiteQueenSideCastleRights;
            public readonly bool blackKingSideCastleRights;
            public readonly bool blackQueenSideCastleRights;
            
            public readonly int enPassantFile; // 0 is for None. Don't want to use -1.
            
            public readonly int halfMoves;
            public readonly int fullMoves;
            

            public PositionData(string fen)
            {
                this.fen = fen;
                int[] squarePieces = new int[64];

                string[] fields = fen.Split(' ');
                int x = 0;
                int y = 7;
                foreach(char c in fields[0])
                {
                    if (c == '/')
                    {
                        y--;
                        x = 0;
                    }
                    else
                    {
                        if (char.IsDigit(c))
                        {
                            x += (int)char.GetNumericValue(c);
                        }
                        else
                        {
                            squarePieces[x + y * 8] = Piece.GetPieceFromSymbol(c);
                            x++;
                        }
                    }
                }
                squares = new(squarePieces);

                whiteMove = fields[1] == "w";

                string castleRights = fields[2];
                whiteKingSideCastleRights = castleRights.Contains('K');
                whiteQueenSideCastleRights = castleRights.Contains('Q');
                blackKingSideCastleRights = castleRights.Contains('k');
                blackQueenSideCastleRights = castleRights.Contains('q');

                if (fields[3] == "-")
                {
                    enPassantFile = 0;
                }
                else
                {
                    enPassantFile = BoardHelper.files.IndexOf(fields[3][0].ToString()) + 1;
                }

                halfMoves = 0;
                fullMoves = 0;
                int.TryParse(fields[4], out halfMoves);
                int.TryParse(fields[5], out fullMoves);
            }
        }
    }
}