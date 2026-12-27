using Game.Logic.Bot;
namespace Game.Logic
{
    public class Game
    {
        private static List<string> positionHistory = new List<string>();
        private static int halfMoveClock;
        private static HashSet<ulong> positionKeys = new HashSet<ulong>();

        public static bool HasOccurred(ulong key)
        {
            return positionKeys.Contains(key);
        }

        public static void RecordMove(Board board, Move.MoveInfo move, bool isPawnMove, bool isCapture)
        {
            if (isPawnMove || isCapture) 
                halfMoveClock = 0;
            else 
                halfMoveClock++;
            
            positionHistory.Add(BoardToString(board));

            // the piece that just moved tells us whose turn it is now
            char nextSide = PieceHelpers.IsWhite(board.gameBoard[move.to]) ? 'b' : 'w';
            positionKeys.Add(Zobrist.ComputeKey(board, nextSide));
        }

        private static string BoardToString(Board board)
        {
            string result = "";
            for (int i = 0; i < board.gameBoard.Length; i++)
            {
                if (i > 0) result += ",";
                result += board.gameBoard[i].ToString();
            }
            return result;
        }

        public static string CheckGameState(char sideToMove, Board board)
        {
            string winner = "null";
            bool kingInCheck = IsKingInCheck(sideToMove, board);
            var moves = GenerateAllLegalMoves(sideToMove, board);

            if (moves.Count == 0)
                winner = kingInCheck ? (sideToMove == 'w' ? "black wins by checkmate" : "white wins by checkmate") : "draw by stalemate";
            else if (CheckFiftyMoveRule())
                winner = "draw by fifty move rule";
            else if (CheckThreeFoldRepetition())
                winner = "draw by threefold repetition";
            else if (CheckInsufficientMaterial(board))
                winner = "draw by insufficient material";

            return winner;
        }

        public static List<Move.MoveInfo> GenerateAllLegalMoves(char sideToMove, Board board)
        {
            var allMoves = new List<Move.MoveInfo>();

            for (int i = 0; i < board.gameBoard.Length; i++)
            {
                int piece = board.gameBoard[i];
                
                // bool playablePiece = piece != Pieces.NO_PIECE && Math.Abs(piece) != Pieces.EN_PASSANT_MARKER;
                bool playablePiece = piece != Pieces.NO_PIECE;
                bool isWhitePiece = piece > 0;
                bool isOwnPiece = (sideToMove == 'w' && isWhitePiece) || (sideToMove == 'b' && !isWhitePiece);

                if (playablePiece && isOwnPiece)
                {
                    var pieceMoves = GetLegalMovesForPiece(sideToMove, board, i);
                    for (int j = 0; j < pieceMoves.Count; j++)
                        allMoves.Add(pieceMoves[j]);
                }
            }

            return allMoves;
        }

        public static bool IsKingInCheck(char sideToMove, Board board)
        {
            int kingPiece = sideToMove == 'w' ? Pieces.WHITE * Pieces.KING : Pieces.BLACK * Pieces.KING;
            int kingPosition = Array.IndexOf(board.gameBoard, kingPiece);

            char opponentSide = sideToMove == 'w' ? 'b' : 'w';

            for (int i = 0; i < board.gameBoard.Length; i++)
            {
                int piece = board.gameBoard[i];
                if (piece == Pieces.NO_PIECE) continue;

                bool isWhitePiece = piece > 0;
                bool isOpponentPiece = (opponentSide == 'w' && isWhitePiece) || (opponentSide == 'b' && !isWhitePiece);

                if (isOpponentPiece)
                {
                    var pseudoMoves = MovePieces.GetLegalMoves(board.gameBoard, i);
                    for (int j = 0; j < pseudoMoves.Count; j++)
                    {
                        if (pseudoMoves[j].to == kingPosition)
                            return true;
                    }
                }
            }

            return false;
        }

        public static bool WillKingBeInCheck(char sideToMove, Board board, Move.MoveInfo move)
        {
            // Board tempBoard = board.Clone();
            // tempBoard.gameBoard[move.to] = tempBoard.gameBoard[move.from];
            // tempBoard.gameBoard[move.from] = Pieces.NO_PIECE;
            
            // if (move.moveType == Move.MoveType.EnPassant)
            // {
                // int movingPiece = tempBoard.gameBoard[move.to];
                // int capturedPawnSquare = PieceHelpers.IsWhite(movingPiece) ? move.to - 8 : move.to + 8;
                // tempBoard.gameBoard[capturedPawnSquare] = Pieces.NO_PIECE;
            // }
            
            // return IsKingInCheck(sideToMove, tempBoard);
            var undo = ApplyMove.MakeMove(board, move);
            bool inCheck = IsKingInCheck(sideToMove, board);
            ApplyMove.UndoMove(board, move, undo);

            return inCheck;
        }

        public static List<Move.MoveInfo> GetLegalMovesForPiece(char sideToMove, Board board, int pieceIndex)
        {
            var moves = MovePieces.GetLegalMoves(board.gameBoard, pieceIndex, board.enPassantSquare);
            var legalMoves = new List<Move.MoveInfo>();

            for (int i = 0; i < moves.Count; i++)
            {
                var move = moves[i];
                if (move.moveType == Move.MoveType.Castle)
                {
                    int passThroughSquare = move.to > move.from ? move.from + 1 : move.from - 1;

                    // Board tempBoard1 = board.Clone();
                    // tempBoard1.gameBoard[passThroughSquare] = tempBoard1.gameBoard[move.from];
                    // tempBoard1.gameBoard[move.from] = Pieces.NO_PIECE;

                    // Board tempBoard2 = board.Clone();
                    // tempBoard2.gameBoard[move.to] = tempBoard2.gameBoard[move.from];
                    // tempBoard2.gameBoard[move.from] = Pieces.NO_PIECE;

                    // if (!IsKingInCheck(sideToMove, board) && !IsKingInCheck(sideToMove, tempBoard1) && !IsKingInCheck(sideToMove, tempBoard2))
                    int king = board.gameBoard[move.from];
                    bool inCheck = IsKingInCheck(sideToMove, board);

                    // try the king on the square it passes through, then where it lands
                    board.gameBoard[move.from] = Pieces.NO_PIECE;
                    board.gameBoard[passThroughSquare] = king;
                    bool throughCheck = IsKingInCheck(sideToMove, board);
                    board.gameBoard[passThroughSquare] = Pieces.NO_PIECE;

                    board.gameBoard[move.to] = king;
                    bool endInCheck = IsKingInCheck(sideToMove, board);
                    board.gameBoard[move.to] = Pieces.NO_PIECE;
                    board.gameBoard[move.from] = king;

                    if (!inCheck && !throughCheck && !endInCheck)
                        legalMoves.Add(move);
                }
                else
                {
                    if (!WillKingBeInCheck(sideToMove, board, move))
                        legalMoves.Add(move);
                }
            }

            return legalMoves;
        }

        public static bool CheckFiftyMoveRule()
        {
            return halfMoveClock >= 100;
        }

        public static bool CheckThreeFoldRepetition()
        {
            if (positionHistory.Count < 3) return false;
            string current = positionHistory[positionHistory.Count - 1];
            int count = 0;
            for (int i = 0; i < positionHistory.Count; i++)
            {
                if (positionHistory[i] == current)
                {
                    count++;
                    if (count >= 3) 
                        return true;
                }
            }
            return false;
        }

        public static bool CheckInsufficientMaterial(Board board)
        {
            int whiteKnights = 0, blackKnights = 0, whiteBishops = 0, blackBishops = 0;
            int whitePawns = 0, blackPawns = 0, whiteRooks = 0, blackRooks = 0, whiteQueens = 0, blackQueens = 0;

            for (int i = 0; i < 64; i++)
            {
                int piece = board.gameBoard[i];
                int type  = Math.Abs(piece);
                
                if (piece > 0)
                {
                    switch (type)
                    {
                        case Pieces.PAWN:   
                            whitePawns++;   
                            break;
                        case Pieces.KNIGHT: 
                            whiteKnights++; 
                            break;
                        case Pieces.BISHOP: 
                            whiteBishops++; 
                            break;
                        case Pieces.ROOK:   
                            whiteRooks++;   
                            break;
                        case Pieces.QUEEN:  
                            whiteQueens++;  
                            break;
                    }
                }
                else if (piece < 0)
                {
                    switch (type)
                    {
                        case Pieces.PAWN:   
                            blackPawns++;   
                            break;
                        case Pieces.KNIGHT: 
                            blackKnights++; 
                            break;
                        case Pieces.BISHOP: 
                            blackBishops++; 
                            break;
                        case Pieces.ROOK:   
                            blackRooks++;   
                            break;
                        case Pieces.QUEEN:  
                            blackQueens++;  
                            break;
                    }
                }
            }

            if (whitePawns > 0 || blackPawns > 0 || whiteRooks > 0 || blackRooks > 0 || whiteQueens > 0 || blackQueens > 0)
                return false;
            if (whiteKnights == 0 && whiteBishops == 0 && blackKnights == 0 && blackBishops == 0) 
                return true;
            if ((whiteKnights == 1 && whiteBishops == 0 && blackKnights == 0 && blackBishops == 0) || (blackKnights == 1 && blackBishops == 0 && whiteKnights == 0 && whiteBishops == 0)) 
                return true;
            if ((whiteBishops == 1 && whiteKnights == 0 && blackKnights == 0 && blackBishops == 0) || (blackBishops == 1 && blackKnights == 0 && whiteKnights == 0 && whiteBishops == 0)) 
                return true;
            return false;
        }
    }
}
