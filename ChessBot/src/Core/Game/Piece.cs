namespace ChessBot.Core
{
	public static class Piece
	{
		public const int None = 0;
		public const int Pawn = 1;
		public const int Knight = 2;
		public const int Bishop = 3;
		public const int Rook = 4;
		public const int Queen = 5;
		public const int King = 6;
		
		public const int White = 0;
		public const int Black = 8;

		public const int WhitePawn = Pawn | White;
		public const int WhiteKnight = Knight | White;
		public const int WhiteBishop = Bishop | White;
		public const int WhiteRook = Rook | White;
		public const int WhiteQueen = Queen | White;
		public const int WhiteKing = King | White;

		public const int BlackPawn = Pawn | Black;
		public const int BlackKnight = Knight | Black; 
		public const int BlackBishop = Bishop | Black; 
		public const int BlackRook = Rook | Black; 
		public const int BlackQueen = Queen | Black; 
		public const int BlackKing = King | Black; 

		public const int MaxPieceIndex = BlackKing;

		public static readonly int[] PieceIndices =
		{
			WhitePawn, WhiteKnight, WhiteBishop, WhiteRook, WhiteQueen, WhiteKing,
			BlackPawn, BlackKnight, BlackBishop, BlackRook, BlackQueen, BlackKing
		};

		const int typeMask = 0b0111;
		const int colourMask = 0b1000;

		public static int MakePiece(int pieceType, int pieceColour) => pieceType | pieceColour;

		public static int MakePiece(int pieceType, bool pieceIsWhite) => MakePiece(pieceType, pieceIsWhite ? White : Black);

		public static bool IsColour(int piece, int colour) => (piece & colourMask) == colour && piece != 0;

		public static bool IsWhite(int piece) => IsColour(piece, White);

		public static int PieceColour(int piece) => piece & colourMask;

		public static int PieceType(int piece) => piece & typeMask;

		public static bool IsOrthogonalSlider(int piece) => PieceType(piece) is Queen or Rook;

		public static bool IsDiagonalSlider(int piece) => PieceType(piece) is Queen or Bishop;

		public static bool IsSlidingPiece(int piece) => PieceType(piece) is Queen or Bishop or Rook;

		public static char GetSymbol(int piece)
		{
			int pieceType = PieceType(piece);
			char symbol = pieceType switch
			{
				Rook => 'R',
				Knight => 'N',
				Bishop => 'B',
				Queen => 'Q',
				King => 'K',
				Pawn => 'P',
				_ => ' '
			};
			symbol = IsWhite(piece) ? symbol : char.ToLower(symbol);
			return symbol;
		}

		public static int GetPieceTypeFromSymbol(char symbol)
		{
			symbol = char.ToUpper(symbol);
			return symbol switch
			{
				'R' => Rook,
				'N' => Knight,
				'B' => Bishop,
				'Q' => Queen,
				'K' => King,
				'P' => Pawn,
				_ => None
			};
		}

		public static int GetPieceFromSymbol(char symbol)
		{
			int pieceType = char.ToUpper(symbol) switch
			{
				'R' => Rook,
				'N' => Knight,
				'B' => Bishop,
				'Q' => Queen,
				'K' => King,
				'P' => Pawn,
				_ => None
			};
			if (pieceType == None)
			{
				return pieceType;
			}
			if (char.IsLower(symbol))
			{
				return Black | pieceType;
			}
			return White | pieceType;
		}

	}
}