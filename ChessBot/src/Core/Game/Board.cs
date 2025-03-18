using System;
using System.Collections.Generic;

namespace ChessBot.Core
{
    public sealed class Board
    {
        public string initialFEN;
        public List<string> HistoryMoveUCI;
        
        public const int WhiteIndex = 0;
        public const int BlackIndex = 1;

        public readonly int[] Square;
        public int[] KingSquare;

        public ulong[] PieceBitboards;
        public ulong[] ColourBitboards;
        public ulong AllPiecesBitboard;
        public ulong FriendlyOrthogonalSliders;
        public ulong FriendlyDiagonalSliders;
        public ulong EnemyOrthogonalSliders;
        public ulong EnemyDiagonalSliders;
        public int TotalPieceCountWithoutPawnsAndKings;

        public bool IsWhiteToMove;
        public int MoveColour => IsWhiteToMove ? Piece.White : Piece.Black;
        public int OpponentColour => IsWhiteToMove ? Piece.Black : Piece.White;
        public int MoveColourIndex => IsWhiteToMove ? WhiteIndex : BlackIndex;
        public int OpponentColourIndex => IsWhiteToMove ? BlackIndex : WhiteIndex;

        public Stack<ulong> RepetitionPositionHistory;

        public int HalfMoves;
        public int fiftyMoveCounter => CurrentGameState.fiftyMoveCounter;
        public GameState CurrentGameState;

        Stack<GameState> gameStateHistory;
        FENHelper.PositionData StartPositionInfo;
        bool cachedInCheckValue;
        bool hasCachedInCheckValue;

        public Board()
        {
            Square = new int[64];
        }

        public void MakeMove(Move move)
        {
            int startSq = move.startSquare;
            int targetSq = move.targetSquare;
            int moveFlag = move.MoveFlag;

            bool isEnPassant = moveFlag == Move.EnPassantFlag;
            bool isCastle = moveFlag == Move.CastleFlag;
            bool isPromotion = move.isPromotion;

            int startPiece = Square[startSq];
            int startPieceType = Piece.PieceType(startPiece);
            int targetPiece = isEnPassant ? Piece.MakePiece(Piece.Pawn, OpponentColour) : Square[targetSq];
            int targetPieceType = Piece.PieceType(targetPiece);

            int oldCastleRights = CurrentGameState.castlingRights;
            int newCastleRights = oldCastleRights;
            ulong newHash = CurrentGameState.hash;
            int newEnPassantFile = 0;
            int oldEnPassantFile = CurrentGameState.enPassantFile;

            MovePiece(startPiece, startSq, targetSq);

            if (targetPieceType != Piece.None)
            {
                int capturedPieceSq = targetSq;
                if (isEnPassant)
                {
                    capturedPieceSq += (IsWhiteToMove ? -8 : 8);
                    Square[capturedPieceSq] = Piece.None;
                }

                if (targetPieceType != Piece.Pawn)
                {
                    TotalPieceCountWithoutPawnsAndKings--;
                }

                BitBoard.ToggleSquare(ref ColourBitboards[OpponentColourIndex], capturedPieceSq);
                BitBoard.ToggleSquare(ref PieceBitboards[targetPiece], capturedPieceSq);
                newHash ^= Zorbrist.PieceKeys[targetPiece, capturedPieceSq];
            }

            if (isPromotion)
            {
                TotalPieceCountWithoutPawnsAndKings++;
                int promotedToPiece = move.PromotionPiece | MoveColour;
                BitBoard.ToggleSquare(ref PieceBitboards[startPiece], targetSq);
                BitBoard.ToggleSquare(ref PieceBitboards[promotedToPiece], targetSq);
                Square[targetSq] = promotedToPiece;
            }

            else if (moveFlag == Move.PawnTwoMoveFlag)
            {
                newEnPassantFile = BoardHelper.fileIndex(targetSq) + 1;
            }

            else if (startPieceType == Piece.King)
            {
                KingSquare[MoveColourIndex] = targetSq;
                newCastleRights &= IsWhiteToMove ? 0b1100 : 0b0011;
                if (isCastle)
                {
                    int rookPiece = Piece.Rook | MoveColour;
                    bool isKingSide = targetSq == BoardHelper.g1 || targetSq == BoardHelper.g8;
                    int rookStartSq = isKingSide ? targetSq + 1 : targetSq - 2;
                    int rookTargetSq = isKingSide ? targetSq - 1 : targetSq + 1;

                    MovePiece(rookPiece, rookStartSq, rookTargetSq);
                    newHash ^= Zorbrist.PieceKeys[rookPiece, rookStartSq];
                    newHash ^= Zorbrist.PieceKeys[rookPiece, rookTargetSq];
                }
            }

            if (newCastleRights != 0 && (targetSq == BoardHelper.a1 || startSq == BoardHelper.a1))
            {
                newCastleRights &= GameState.ClearWhiteQueensideMask;
            }
            else if (targetSq == BoardHelper.h1 || startSq == BoardHelper.h1)
            {
                newCastleRights &= GameState.ClearWhiteKingsideMask;
            }
            else if (targetSq == BoardHelper.a8 || startSq == BoardHelper.a8)
            {
                newCastleRights &= GameState.ClearBlackQueensideMask;
            }
            else if (targetSq == BoardHelper.h8 || startSq == BoardHelper.h8)
            {
                newCastleRights &= GameState.ClearBlackKingsideMask;
            }

            
            newHash ^= Zorbrist.PieceKeys[startPiece, startSq];
            newHash ^= Zorbrist.PieceKeys[Square[targetSq], targetSq];
            if(oldEnPassantFile != newEnPassantFile)
            {
                newHash ^= Zorbrist.EnPassantKeys[oldEnPassantFile];
                newHash ^= Zorbrist.EnPassantKeys[newEnPassantFile];
            }
            if (oldCastleRights != newCastleRights)
            {
                newHash ^= Zorbrist.CastlingKeys[oldCastleRights];
                newHash ^= Zorbrist.CastlingKeys[newCastleRights];
            }
            newHash ^= Zorbrist.blackMove;
            
            IsWhiteToMove = !IsWhiteToMove;
            AllPiecesBitboard = ColourBitboards[WhiteIndex] | ColourBitboards[BlackIndex];
            UpdateSliderBitBoards();
            HalfMoves++;
            int newFiftyMoveCounter = fiftyMoveCounter + 1;
            if (startPieceType == Piece.Pawn || targetPieceType != Piece.None)
            {
                RepetitionPositionHistory.Clear();
                newFiftyMoveCounter = 0;
            }
            GameState newGS = new GameState(targetPieceType, newEnPassantFile, newCastleRights, newFiftyMoveCounter, newHash);
            gameStateHistory.Push(newGS);
            CurrentGameState = newGS;
            hasCachedInCheckValue = false;
            RepetitionPositionHistory.Push(newGS.hash);
        }
        
        public void UnmakeMove(Move move)
        {
            IsWhiteToMove = !IsWhiteToMove;
            
            int startSq = move.startSquare;
            int targetSq = move.targetSquare;
            int moveFlag = move.MoveFlag;

            bool isEnPassant = moveFlag == Move.EnPassantFlag;
            bool isCastle = moveFlag == Move.CastleFlag;
            bool isPromotion = move.isPromotion;

            int startPiece = isPromotion ? Piece.MakePiece(Piece.Pawn, MoveColour) : Square[targetSq];
            int startPieceType = Piece.PieceType(startPiece);
            int targetPieceType = CurrentGameState.capturedPieceType;

            MovePiece(startPiece, targetSq, startSq);

            if (targetPieceType != Piece.None)
            {
                int targetPiece = Piece.MakePiece(targetPieceType, OpponentColour);
                int capturedPieceSq = targetSq;
                if (isEnPassant)
                {
                    capturedPieceSq += (IsWhiteToMove ? -8 : 8);
                }

                if (targetPieceType != Piece.Pawn)
                {
                    TotalPieceCountWithoutPawnsAndKings++;
                }
                
                Square[capturedPieceSq] = targetPiece;
                BitBoard.ToggleSquare(ref ColourBitboards[OpponentColourIndex], capturedPieceSq);
                BitBoard.ToggleSquare(ref PieceBitboards[targetPiece], capturedPieceSq);
            }

            if (isPromotion)
            {
                TotalPieceCountWithoutPawnsAndKings--;
                int promotedToPiece = move.PromotionPiece | MoveColour;
                BitBoard.ToggleSquare(ref PieceBitboards[startPiece], targetSq);
                BitBoard.ToggleSquare(ref PieceBitboards[promotedToPiece], targetSq);
            }

            else if (startPieceType == Piece.King)
            {
                KingSquare[MoveColourIndex] = startSq;
                if (isCastle)
                {
                    bool isKingSide = targetSq == BoardHelper.g1 || targetSq == BoardHelper.g8;
                    int rookStartSq = isKingSide ? targetSq + 1 : targetSq - 2;
                    int rookTargetSq = isKingSide ? targetSq - 1 : targetSq + 1;

                    MovePiece(Piece.Rook | MoveColour, rookTargetSq, rookStartSq);
                }
            }
            
            if (RepetitionPositionHistory.Count > 0)
            {
                RepetitionPositionHistory.Pop();
            }
            
            AllPiecesBitboard = ColourBitboards[WhiteIndex] | ColourBitboards[BlackIndex];
            UpdateSliderBitBoards();
            HalfMoves--;
            gameStateHistory.Pop();
            CurrentGameState = gameStateHistory.Peek();
            hasCachedInCheckValue = false;
        }

        private void UpdateSliderBitBoards()
        {
            int friendlyRook = Piece.MakePiece(Piece.Rook, MoveColour);
            int friendlyQueen = Piece.MakePiece(Piece.Queen, MoveColour);
            int friendlyBishop = Piece.MakePiece(Piece.Bishop, MoveColour);
            FriendlyOrthogonalSliders = PieceBitboards[friendlyRook] | PieceBitboards[friendlyQueen];
            FriendlyDiagonalSliders = PieceBitboards[friendlyBishop] | PieceBitboards[friendlyQueen];

            int enemyRook = Piece.MakePiece(Piece.Rook, OpponentColour);
            int enemyQueen = Piece.MakePiece(Piece.Queen, OpponentColour);
            int enemyBishop = Piece.MakePiece(Piece.Bishop, OpponentColour);
            EnemyOrthogonalSliders = PieceBitboards[enemyRook] | PieceBitboards[enemyQueen];
            EnemyDiagonalSliders = PieceBitboards[enemyBishop] | PieceBitboards[enemyQueen];
        }

        public bool inCheck()
        {
            if (hasCachedInCheckValue)
            {
                return cachedInCheckValue;
            }

            // TODO: Revamp this to get directly and not generate moves everytime. Current is just for testing purposes.
            hasCachedInCheckValue = true;
            MoveGenerator movegen = new MoveGenerator();
            movegen.GenerateMoves(this);
            cachedInCheckValue = movegen.inCheck;
            return cachedInCheckValue;
        }

        private void MovePiece(int piece, int startSq, int targetSq)
        {
            Square[startSq] = Piece.None;
            Square[targetSq] = piece;

            BitBoard.ToggleSquare(ref ColourBitboards[MoveColourIndex], startSq, targetSq);
            BitBoard.ToggleSquare(ref PieceBitboards[piece], startSq, targetSq);
        }

        public void LoadStartPosition()
        {
            LoadPosition(FENHelper.StartingPos);
        }

        public void LoadPosition(string fen)
        {
            initialFEN = fen;
            HistoryMoveUCI = new List<string>();
            FENHelper.PositionData posInfo = FENHelper.PositionFromFEN(fen);
            LoadPosition(posInfo);
        }

        public void LoadPosition(FENHelper.PositionData posInfo)
        {
            StartPositionInfo = posInfo;
            Initialize();

            for (int squareIndex = 0; squareIndex < 64; squareIndex++)
            {
                int piece = posInfo.squares[squareIndex];
                int pieceType = Piece.PieceType(piece);
                int colourIndex = Piece.IsWhite(piece) ? WhiteIndex : BlackIndex;
                Square[squareIndex] = piece;

                if (piece != Piece.None)
                {
                    BitBoard.SetSquare(ref PieceBitboards[piece], squareIndex);
                    BitBoard.SetSquare(ref ColourBitboards[colourIndex], squareIndex);

                    if (pieceType == Piece.King)
                    {
                        KingSquare[colourIndex] = squareIndex;
                    }

                    TotalPieceCountWithoutPawnsAndKings += (pieceType is Piece.Pawn or Piece.King) ? 0 : 1;
                }
            }

            IsWhiteToMove = posInfo.whiteMove;

            AllPiecesBitboard = ColourBitboards[WhiteIndex] | ColourBitboards[BlackIndex];
            UpdateSliderBitBoards();

            int whiteCastle = ((posInfo.whiteKingSideCastleRights) ? 1 << 0 : 0) |
                              ((posInfo.whiteQueenSideCastleRights) ? 1 << 1 : 0);
            int blackCastle = ((posInfo.blackKingSideCastleRights) ? 1 << 2 : 0) |
                              ((posInfo.blackQueenSideCastleRights) ? 1 << 3 : 0);
            int castlingRights = whiteCastle | blackCastle;

            HalfMoves = (posInfo.fullMoves - 1) * 2 + (IsWhiteToMove ? 0 : 1);

            CurrentGameState = new GameState(Piece.None, posInfo.enPassantFile, castlingRights, posInfo.halfMoves, 0);
            ulong newHash = Zorbrist.GenerateKeyForBoard(this);
            CurrentGameState = new GameState(Piece.None, posInfo.enPassantFile, castlingRights, posInfo.halfMoves, newHash);
            RepetitionPositionHistory.Push(newHash);
            gameStateHistory.Push(CurrentGameState);
        }

        void Initialize()
        {
            KingSquare = new int[2];
            Array.Clear(Square);

            RepetitionPositionHistory = new Stack<ulong>(capacity: 64);
            gameStateHistory = new Stack<GameState>(capacity: 64);

            CurrentGameState = new GameState();
            HalfMoves = 0;

            TotalPieceCountWithoutPawnsAndKings = 0;

            PieceBitboards = new ulong[Piece.MaxPieceIndex + 1];
            ColourBitboards = new ulong[2];
            AllPiecesBitboard = 0;
        }
    }
}