namespace Game.Logic.Bot
{
    public class ApplyMove
    {
        public static void ApplyMoveToBoard(Board board, Move.MoveInfo move)
        {
            int movingPiece = board.gameBoard[move.from];

            board.enPassantSquare = -1;

            if (move.moveType == Move.MoveType.Castle)
            {
                bool kingSide = move.to > move.from;
                
                board.gameBoard[move.to] = movingPiece;
                board.gameBoard[move.from] = Pieces.NO_PIECE;
                
                int rookFrom = kingSide ? move.from + 3 : move.from - 4;
                int rookTo = kingSide ? move.from + 1 : move.from - 1;
                
                board.gameBoard[rookTo] = board.gameBoard[rookFrom];
                board.gameBoard[rookFrom] = Pieces.NO_PIECE;
                
                return;
            }

            if (move.moveType == Move.MoveType.EnPassant)
            {
                int capturedPawnSquare = PieceHelpers.IsWhite(movingPiece) ? move.to - 8 : move.to + 8;
                
                board.gameBoard[capturedPawnSquare] = Pieces.NO_PIECE;
            }

            if (move.moveType == Move.MoveType.Promotion || move.moveType == Move.MoveType.PromotionCapture)
            {
                int colour = PieceHelpers.IsWhite(movingPiece) ? Pieces.WHITE : Pieces.BLACK;
                
                board.gameBoard[move.to] = Pieces.QUEEN * colour;
                board.gameBoard[move.from] = Pieces.NO_PIECE;
                return;
            }

            board.gameBoard[move.to] = movingPiece;
            board.gameBoard[move.from] = Pieces.NO_PIECE;

            if (move.moveType == Move.MoveType.DoubleMove)
            {
                board.enPassantSquare = PieceHelpers.IsWhite(movingPiece) ? move.to - 8 : move.to + 8;
                // int enPassantSquare = PieceHelpers.IsWhite(movingPiece) ? move.to - 8 : move.to + 8;
                //
                // board.gameBoard[enPassantSquare] = PieceHelpers.IsWhite(movingPiece) ? Pieces.EN_PASSANT_MARKER : Pieces.BLACK * Pieces.EN_PASSANT_MARKER;
            }
        }
        
        public struct UndoInfo
        {
            public int movedPiece;
            public int capturedPiece;
            public int enPassantSquare;
        }

        public static UndoInfo MakeMove(Board board, Move.MoveInfo move)
        {
            var undo = new UndoInfo();
            undo.movedPiece = board.gameBoard[move.from];
            undo.capturedPiece = board.gameBoard[move.to];
            undo.enPassantSquare = board.enPassantSquare;

            ApplyMoveToBoard(board, move);
            return undo;
        }

        public static void UndoMove(Board board, Move.MoveInfo move, UndoInfo undo)
        {
            board.gameBoard[move.from] = undo.movedPiece;
            board.gameBoard[move.to] = undo.capturedPiece;
            board.enPassantSquare = undo.enPassantSquare;

            bool isWhite = PieceHelpers.IsWhite(undo.movedPiece);

            if (move.moveType == Move.MoveType.EnPassant)
            {
                int capturedPawnSquare = isWhite ? move.to - 8 : move.to + 8;
                int colour = isWhite ? Pieces.BLACK : Pieces.WHITE;

                board.gameBoard[capturedPawnSquare] = Pieces.PAWN * colour;
            }

            if (move.moveType == Move.MoveType.Castle)
            {
                bool kingSide = move.to > move.from;
                int rookFrom = kingSide ? move.from + 3 : move.from - 4;
                int rookTo = kingSide ? move.from + 1 : move.from - 1;

                board.gameBoard[rookFrom] = board.gameBoard[rookTo];
                board.gameBoard[rookTo] = Pieces.NO_PIECE;
            }
        }
    }
}
