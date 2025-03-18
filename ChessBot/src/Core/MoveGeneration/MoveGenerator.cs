namespace ChessBot.Core
{
    using System;
    using static PreComputedMoveData;

    public class MoveGenerator
    {
        public const int MaxMoves = 218;

        private bool isWhiteMove;
        private int friendColour;
        private int enemyColour;
        private int friendColourIndex;
        private int enemyColourIndex;
        private int friendKing;

        private ulong enemyPieces;
        private ulong friendPieces;
        private ulong allPieces;
        private ulong emptySquares;
        private ulong enemyOrEmptySquares;

        private Board board;

        public bool inCheck;
        public bool inMultiCheck;

        public ulong CheckMask;
        public ulong enemyAttackMap;
        public ulong enemyNoPawnAttackMap;
        public ulong enemySlidingAttackMap;
        public ulong enemyPawnAttackMap;
        private ulong PinRays;
        private ulong notPinRays;

        private int currMoveIndex;
        private ulong[,] seenSlidingMoves;

        public Span<Move> GenerateMoves(Board boardy)
        {
            Span<Move> moves = new Move[MaxMoves];
            GenerateMoves(boardy, ref moves);
            return moves;
        }

        public int GenerateMoves(Board boardy, ref Span<Move> moves)
        {
            this.board = boardy;
            Init();
            GenerateKingMoves(moves);
            if (!inMultiCheck)
            {
                GenerateKnightMoves(moves);
                GeneratePawnMoves(moves);
                GenerateSlidingMoves(moves);
            }

            moves = moves.Slice(0, currMoveIndex);
            return moves.Length;
        }

        private void Init()
        {
            currMoveIndex = 0;
            seenSlidingMoves = new ulong[8, 64];
            for (int i = 0; i < 8; i++)
            {
                for (int j = 0; j < 64; j++)
                {
                    seenSlidingMoves[i, j] = ulong.MaxValue;
                }
            }

            inCheck = false;
            inMultiCheck = false;

            isWhiteMove = board.MoveColour == Piece.White;
            friendColour = board.MoveColour;
            enemyColour = board.OpponentColour;
            friendColourIndex = board.MoveColourIndex;
            enemyColourIndex = 1 - friendColourIndex;
            friendKing = board.KingSquare[friendColourIndex];

            enemyPieces = board.ColourBitboards[enemyColourIndex];
            friendPieces = board.ColourBitboards[friendColourIndex];
            allPieces = board.AllPiecesBitboard;
            emptySquares = ~allPieces;
            enemyOrEmptySquares = emptySquares | enemyPieces;
            GenerateAttackMaps();
        }

        private void GenerateKingMoves(Span<Move> moves)
        {
            ulong kingLegalMask = ~ (enemyAttackMap | friendPieces);
            ulong kingMovesForSquare = kingAttackBitboards[friendKing] & kingLegalMask;
            while (kingMovesForSquare != 0)
            {
                int targetSq = BitBoard.PopLSB(ref kingMovesForSquare);
                moves[currMoveIndex++] = new Move(friendKing, targetSq);
            }

            if (!inCheck)
            {
                ulong blockers = enemyAttackMap | allPieces;
                if (board.CurrentGameState.HasKingsideCastleRight(isWhiteMove))
                {
                    ulong kingSideMoveMask = isWhiteMove ? Bits.WhiteKingsideMask : Bits.BlackKingsideMask;
                    if ((kingSideMoveMask & blockers) == 0)
                    {
                        int targetSq = isWhiteMove ? BoardHelper.g1 : BoardHelper.g8;
                        moves[currMoveIndex++] = new Move(friendKing, targetSq, Move.CastleFlag);
                    }
                }

                if (board.CurrentGameState.HasQueensideCastleRight(isWhiteMove))
                {
                    ulong queenSideMoveMask = isWhiteMove ? Bits.WhiteQueensideMask : Bits.BlackQueensideMask;
                    ulong queenSideMoveMask2 = isWhiteMove ? Bits.WhiteQueensideMask2 : Bits.BlackQueensideMask2;
                    if ((queenSideMoveMask & enemyAttackMap) == 0 && (queenSideMoveMask2 & allPieces) == 0)
                    {
                        int targetSq = isWhiteMove ? BoardHelper.c1 : BoardHelper.c8;
                        moves[currMoveIndex++] = new Move(friendKing, targetSq, Move.CastleFlag);
                    }
                }
            }
        }

        private void GenerateKnightMoves(Span<Move> moves)
        {
            ulong knights = board.PieceBitboards[Piece.MakePiece(Piece.Knight, friendColour)] & notPinRays;
            ulong moveMask = CheckMask & enemyOrEmptySquares;
            while (knights != 0)
            {
                int knightIndex = BitBoard.PopLSB(ref knights);
                ulong knightMovesForSq = knightAttackBitboards[knightIndex] & moveMask;
                while (knightMovesForSq != 0)
                {
                    int targetSq = BitBoard.PopLSB(ref knightMovesForSq);
                    moves[currMoveIndex++] = new Move(knightIndex, targetSq);
                }
            }
        }

        private void GeneratePawnMoves(Span<Move> moves)
        {
            int pawnMoveDir = isWhiteMove ? 1 : -1;
            int singlePushDelta = pawnMoveDir * 8;
            ulong promotionRankMask = isWhiteMove ? Bits.RankMask[7] : Bits.RankMask[0];
            ulong pawnBB = board.PieceBitboards[Piece.MakePiece(Piece.Pawn, friendColour)];
            ulong singlePushMove = BitBoard.Shift(pawnBB, singlePushDelta) & emptySquares;
            ulong doublePushMove = BitBoard.Shift(singlePushMove & Bits.RankMask[isWhiteMove ? 2 : 5], singlePushDelta) & emptySquares;
            ulong singlePushMovePromotion = singlePushMove & promotionRankMask & CheckMask;
            ulong singlePushMoveNoPromotion = singlePushMove & (~promotionRankMask) & CheckMask;
            doublePushMove &= CheckMask;
            
            while (singlePushMoveNoPromotion != 0)
            {
                int targetSq = BitBoard.PopLSB(ref singlePushMoveNoPromotion);
                int startSq = targetSq - singlePushDelta;
                if (!IsPinned(startSq) || alignMask[startSq, friendKing] == alignMask[targetSq, friendKing])
                {
                    moves[currMoveIndex++] = new Move(startSq, targetSq);
                }
            }

            while (doublePushMove != 0)
            {
                int targetSq = BitBoard.PopLSB(ref doublePushMove);
                int startSq = targetSq - 2 * singlePushDelta;
                if (!IsPinned(startSq) || alignMask[startSq, friendKing] == alignMask[targetSq, friendKing])
                {
                    moves[currMoveIndex++] = new Move(startSq, targetSq, Move.PawnTwoMoveFlag);
                }
            }

            ulong WarpMask1 = isWhiteMove ? BitBoard.notAFile : BitBoard.notHFile;
            ulong WarpMask2 = isWhiteMove ? BitBoard.notHFile : BitBoard.notAFile;
            ulong captures1 = BitBoard.Shift(pawnBB & WarpMask1, pawnMoveDir * 7) & enemyPieces & CheckMask;
            ulong captures2 = BitBoard.Shift(pawnBB & WarpMask2, pawnMoveDir * 9) & enemyPieces & CheckMask;
            
            ulong captures1Promotion = captures1 & promotionRankMask;
            ulong captures1NoPromotion = captures1 & (~promotionRankMask);
            ulong captures2Promotion = captures2 & promotionRankMask;
            ulong captures2NoPromotion = captures2 & (~promotionRankMask);
            
            while (captures1NoPromotion != 0)
            {
                int targetSq = BitBoard.PopLSB(ref captures1NoPromotion);
                int startSq = targetSq - 7 * pawnMoveDir;
                if (!IsPinned(startSq) || alignMask[startSq, friendKing] == alignMask[targetSq, friendKing])
                {
                    moves[currMoveIndex++] = new Move(startSq, targetSq);
                }
            }
            while (captures2NoPromotion != 0)
            {
                int targetSq = BitBoard.PopLSB(ref captures2NoPromotion);
                int startSq = targetSq - 9 * pawnMoveDir;
                if (!IsPinned(startSq) || alignMask[startSq, friendKing] == alignMask[targetSq, friendKing])
                {
                    moves[currMoveIndex++] = new Move(startSq, targetSq);
                }
            }
            
            
            while (singlePushMovePromotion != 0)
            {
                int targetSq = BitBoard.PopLSB(ref singlePushMovePromotion);
                int startSq = targetSq - singlePushDelta;
                if (!IsPinned(startSq) || alignMask[startSq, friendKing] == alignMask[targetSq, friendKing])
                {
                    GeneratePromotionMoves(startSq, targetSq, moves);
                }
            }
            while (captures1Promotion != 0)
            {
                int targetSq = BitBoard.PopLSB(ref captures1Promotion);
                int startSq = targetSq - 7 * pawnMoveDir;
                if (!IsPinned(startSq) || alignMask[startSq, friendKing] == alignMask[targetSq, friendKing])
                {
                    GeneratePromotionMoves(startSq, targetSq, moves);
                }
            }
            while (captures2Promotion != 0)
            {
                int targetSq = BitBoard.PopLSB(ref captures2Promotion);
                int startSq = targetSq - 9 * pawnMoveDir;
                if (!IsPinned(startSq) || alignMask[startSq, friendKing] == alignMask[targetSq, friendKing])
                {
                    GeneratePromotionMoves(startSq, targetSq, moves);
                }
            }
            
            int enPassantFile = board.CurrentGameState.enPassantFile;
            if(enPassantFile != 0)
            {
                enPassantFile--;
                int targetSq = enPassantFile + 8 * (pawnMoveDir == 1 ? 5 : 2);
                int pawnCapturedSq = targetSq - singlePushDelta;
                if (BitBoard.HasSquare(CheckMask, pawnCapturedSq))
                {
                    ulong possiblePawnSquares = pawnAttackBitboards[targetSq][enemyColourIndex] & pawnBB;
                    while (possiblePawnSquares != 0)
                    {
                        int startSq = BitBoard.PopLSB(ref possiblePawnSquares);
                        if (!IsPinned(startSq) || alignMask[startSq, friendKing] == alignMask[targetSq, friendKing])
                        {
                            if (!CheckAfterEnPasant(startSq, targetSq, pawnCapturedSq))
                            {
                                moves[currMoveIndex++] = new Move(startSq, targetSq, Move.EnPassantFlag);
                            }
                        }
                    }
                }
            }
        }

        private void GenerateSlidingMoves(Span<Move> moves)
        {
            ulong moveMask = CheckMask & enemyOrEmptySquares;
            ulong orthoSliders = board.FriendlyOrthogonalSliders;
            ulong diagSliders = board.FriendlyDiagonalSliders;
            if (inCheck)
            {
                orthoSliders &= notPinRays;
                diagSliders &= notPinRays;
            }

            while (orthoSliders != 0)
            {
                int sliderIndex = BitBoard.PopLSB(ref orthoSliders);
                ulong sliderMoves = GenerateOrthoSliderMoves(sliderIndex);
                sliderMoves &= moveMask;

                if (IsPinned(sliderIndex))
                {
                    sliderMoves &= alignMask[sliderIndex, friendKing];
                }

                while (sliderMoves != 0)
                {
                    int targetSq = BitBoard.PopLSB(ref sliderMoves);
                    moves[currMoveIndex++] = new Move(sliderIndex, targetSq);
                }
            }

            while (diagSliders != 0)
            {
                int sliderIndex = BitBoard.PopLSB(ref diagSliders);
                ulong sliderMoves = GenerateDiagSliderMoves(sliderIndex);
                sliderMoves &= moveMask;

                if (IsPinned(sliderIndex))
                {
                    sliderMoves &= alignMask[sliderIndex, friendKing];
                }

                while (sliderMoves != 0)
                {
                    int targetSq = BitBoard.PopLSB(ref sliderMoves);
                    moves[currMoveIndex++] = new Move(sliderIndex, targetSq);
                }
            }
        }

        private ulong GenerateOrthoSliderMoves(int startSq)
        {
            ulong sliderMoves = 0;
            for (int dirIndex = 0; dirIndex < 4; dirIndex++)
            {
                sliderMoves |= GenerateSlidingMoveForDir(startSq, dirIndex, allPieces);
            }

            return sliderMoves;
        }

        private ulong GenerateDiagSliderMoves(int startSq)
        {
            ulong sliderMoves = 0;
            for (int dirIndex = 4; dirIndex < 8; dirIndex++)
            {
                sliderMoves |= GenerateSlidingMoveForDir(startSq, dirIndex, allPieces);
            }

            return sliderMoves;
        }

        private ulong GenerateSlidingMoveForDir(int startSq, int dirIndex, ulong includedPieces, bool cacheMove = true)
        {
            if (cacheMove && seenSlidingMoves[dirIndex, startSq] != ulong.MaxValue)
            {
                return seenSlidingMoves[dirIndex, startSq];
            }

            ulong dirRay = dirRayMask[dirIndex, startSq];
            ulong blockers = includedPieces & dirRay;
            if (blockers == 0)
            {
                if (cacheMove)
                {
                    seenSlidingMoves[dirIndex, startSq] = dirRay;
                }
                return dirRay;
            }

            int blockerIndex = BitBoard.BitScan(blockers, dirOffsets[dirIndex] < 0);
            ulong blockerRay = dirRayMask[dirIndex, blockerIndex];
            ulong finalRay = dirRay ^ blockerRay;
            if (cacheMove)
            {
                int oppDir = -dirOffsets[dirIndex];
                int oppDirIndex = Array.IndexOf(dirOffsets, oppDir);
                seenSlidingMoves[oppDirIndex, blockerIndex] = BitBoard.Shift(finalRay, oppDir);
                seenSlidingMoves[dirIndex, startSq] = finalRay;
            }
            return finalRay;
        }

        private void GeneratePromotionMoves(int startSq, int targetSq, Span<Move> moves)
        {
            moves[currMoveIndex++] = new Move(startSq, targetSq, Move.PromoteToQueenFlag);
            moves[currMoveIndex++] = new Move(startSq, targetSq, Move.PromoteToRookFlag);
            moves[currMoveIndex++] = new Move(startSq, targetSq, Move.PromoteToBishopFlag);
            moves[currMoveIndex++] = new Move(startSq, targetSq, Move.PromoteToKnightFlag);
        }
        
        private bool CheckAfterEnPasant(int startSq, int targetSq, int pawnCapturedSq)
        {
            ulong orthoEnemySliders = board.EnemyOrthogonalSliders;
            int dirKingPawn = dirVectorOffset[startSq, friendKing];
            while (orthoEnemySliders != 0)
            {
                int sliderIndex = BitBoard.PopLSB(ref orthoEnemySliders);
                int dirKingSlider = dirVectorOffset[sliderIndex, friendKing];
                if (dirKingSlider != dirKingPawn || dirKingPawn == 0)
                {
                    continue;
                }
                ulong includedPieces = allPieces ^ ((1ul << startSq) | (1ul << targetSq) | (1ul << pawnCapturedSq));
                ulong kingRay = GenerateSlidingMoveForDir(sliderIndex, Array.IndexOf(dirOffsets, dirKingSlider), includedPieces, false);
                return BitBoard.HasSquare(kingRay, friendKing);
            }

            // if (orthoEnemySliders != 0)
            // {
            //     ulong includedPieces = allPieces ^ ((1ul << startSq) | (1ul << targetSq) | (1ul << pawnCapturedSq));
            //     ulong kingRays = 0;
            //     for(int dirIndex = 0; dirIndex < 4; dirIndex++)
            //     {
            //         kingRays |= GenerateSlidingMoveForDir(friendKing, dirIndex, includedPieces, false);
            //     }
            //     return (kingRays & orthoEnemySliders) != 0;
            // }
            return false;
        }

        private bool IsPinned(int sqIndex)
        {
            return BitBoard.HasSquare(PinRays, sqIndex);
        }

        private void GenerateSlidingAttackMap()
        {
            enemySlidingAttackMap = 0;
            ulong includedPieces = allPieces & ~(1ul << friendKing);
            ulong orthoEnemySliders = board.EnemyOrthogonalSliders;
            ulong diagEnemySliders = board.EnemyDiagonalSliders;
            while (orthoEnemySliders != 0)
            {
                int sliderIndex = BitBoard.PopLSB(ref orthoEnemySliders);
                for (int dirIndex = 0; dirIndex < 4; dirIndex++)
                {
                    bool cacheMove = (dirVectorOffset[sliderIndex, friendKing] != dirOffsets[dirIndex]);
                    enemySlidingAttackMap |=
                        GenerateSlidingMoveForDir(sliderIndex, dirIndex, includedPieces, cacheMove);
                }
            }

            while (diagEnemySliders != 0)
            {
                int sliderIndex = BitBoard.PopLSB(ref diagEnemySliders);
                for (int dirIndex = 4; dirIndex < 8; dirIndex++)
                {
                    bool cacheMove = (dirVectorOffset[sliderIndex, friendKing] != dirOffsets[dirIndex]);
                    enemySlidingAttackMap |=
                        GenerateSlidingMoveForDir(sliderIndex, dirIndex, includedPieces, cacheMove);
                }
            }
        }

        private void GenerateAttackMaps()
        {
            GenerateSlidingAttackMap();
            CheckMask = 0;
            PinRays = 0;
            enemyAttackMap = 0;
            enemyNoPawnAttackMap = 0;
            enemyPawnAttackMap = 0;

            ulong kingBoard = 1ul << friendKing;
            ulong enemyKnightAttacks = 0;
            ulong enemyKnights = board.PieceBitboards[Piece.MakePiece(Piece.Knight, enemyColour)];
            while (enemyKnights != 0)
            {
                int startSq = BitBoard.PopLSB(ref enemyKnights);
                ulong knightAttacks = knightAttackBitboards[startSq];
                enemyKnightAttacks |= knightAttacks;
                if ((knightAttacks & kingBoard) != 0)
                {
                    inMultiCheck = inCheck;
                    inCheck = true;
                    CheckMask |= 1ul << startSq;
                }
            }

            ulong enemyPawns = board.PieceBitboards[Piece.MakePiece(Piece.Pawn, enemyColour)];
            enemyPawnAttackMap = BitBoard.PawnAttacks(enemyPawns, !isWhiteMove);
            if (BitBoard.HasSquare(enemyPawnAttackMap, friendKing))
            {
                inMultiCheck = inCheck;
                inCheck = true;
                CheckMask |= enemyPawns & pawnAttackBitboards[friendKing][friendColourIndex];
            }

            int startDirIndex = 0;
            int endDirIndex = 8;
            if (board.PieceBitboards[Piece.MakePiece(Piece.Queen, enemyColour)] == 0)
            {
                startDirIndex = board.PieceBitboards[Piece.MakePiece(Piece.Rook, enemyColour)] == 0 ? 4 : 0;
                endDirIndex = board.PieceBitboards[Piece.MakePiece(Piece.Bishop, enemyColour)] == 0 ? 4 : 8;
            }

            for (int dirIndex = startDirIndex; dirIndex < endDirIndex; dirIndex++)
            {
                if (inMultiCheck)
                {
                    break;
                }

                bool isOrtho = dirIndex < 4;
                ulong sliders = isOrtho ? board.EnemyOrthogonalSliders : board.EnemyDiagonalSliders;
                ulong dirRay = dirRayMask[dirIndex, friendKing];
                if ((dirRay & sliders) == 0)
                {
                    continue;
                }

                ulong blockers = allPieces & dirRay;
                if (blockers == 0)
                {
                    continue;
                }
                int dir = dirOffsets[dirIndex];
                int firstBlockerIndex = BitBoard.BitScan(blockers, dir < 0);
                int piece = board.Square[firstBlockerIndex];
                int pieceType = Piece.PieceType(piece);
                if(Piece.IsColour(piece, enemyColour))
                {
                    if ((isOrtho && Piece.IsOrthogonalSlider(pieceType)) ||
                        (!isOrtho && Piece.IsDiagonalSlider(pieceType)))
                    {
                        CheckMask |= dirRay ^ dirRayMask[dirIndex, firstBlockerIndex];
                        inMultiCheck = inCheck;
                        inCheck = true;
                    }
                    continue;
                }
                BitBoard.ClearSquare(ref blockers, firstBlockerIndex);
                if (blockers == 0)
                {
                    continue;
                }
                int secondBlockerIndex = BitBoard.BitScan(blockers, dir < 0);
                piece = board.Square[secondBlockerIndex];
                pieceType = Piece.PieceType(piece);
                if(Piece.IsColour(piece, enemyColour))
                {
                    if ((isOrtho && Piece.IsOrthogonalSlider(pieceType)) ||
                        (!isOrtho && Piece.IsDiagonalSlider(pieceType)))
                    {
                        PinRays |= dirRay ^ dirRayMask[dirIndex, secondBlockerIndex];
                    }
                }
            }
            notPinRays = ~PinRays;

            ulong enemyKingAttackMap = kingAttackBitboards[board.KingSquare[enemyColourIndex]];

            enemyNoPawnAttackMap = enemyKnightAttacks | enemyKingAttackMap | enemySlidingAttackMap;
            enemyAttackMap = enemyNoPawnAttackMap | enemyPawnAttackMap;

            if (!inCheck)
            {
                CheckMask = ulong.MaxValue;
            }
        }
    }
}