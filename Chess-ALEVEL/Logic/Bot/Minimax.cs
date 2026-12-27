namespace Game.Logic.Bot
{
    public class Minimax
    {
        public static int deepestExtra = 0;
        private static HashSet<ulong> searchPath = new HashSet<ulong>();
        public static DateTime Deadline = DateTime.MaxValue;

        public static int RunMinimax(Board board, int depth, int alpha, int beta, char sideToMove, int ply = 1, bool allowNull = true)
        {
            if (DateTime.UtcNow > Deadline)
                throw new TimeoutException();

            // going back to an earlier position is scored as a draw
            ulong key = Zobrist.ComputeKey(board, sideToMove);
            if (Game.HasOccurred(key) || searchPath.Contains(key))
                return Kenith.STALEMATE_SCORE;

            Move.MoveInfo tableMove = null;
            int originalAlpha = alpha;

            if (depth > 0)
            {

                if (TranspositionTable.TryGet(key, out var entry))
                {
                    tableMove = entry.bestMove;
                    int tableScore = TranspositionTable.ReadScore(entry, ply);

                    // only trust the score if it was searched at least this deep
                    if (entry.depth >= depth &&
                        (entry.type == TranspositionTable.ScoreType.Exact ||
                         (entry.type == TranspositionTable.ScoreType.AtLeast && tableScore >= beta) ||
                         (entry.type == TranspositionTable.ScoreType.AtMost && tableScore <= alpha)))
                        return tableScore;
                }
            }

            char opponent = sideToMove == 'w' ? 'b' : 'w';
            bool inCheck = depth >= 3 && Game.IsKingInCheck(sideToMove, board);

            // null move: if passing is still good enough to beat beta, a real move will be too.
            // not used in check, or with only pawns, where having to move can be the problem
            if (allowNull && depth >= 3 && !inCheck && beta < Kenith.CHECKMATE_SCORE - 1000 && HasPieces(board, sideToMove))
            {
                int enPassant = board.enPassantSquare;
                board.enPassantSquare = -1;
                int nullScore;
                try
                {
                    nullScore = -RunMinimax(board, depth - 3, -beta, -beta + 1, opponent, ply + 1, false);
                }
                finally
                {
                    board.enPassantSquare = enPassant;
                }

                if (nullScore >= beta)
                    return beta;
            }

            var allMoves = Game.GenerateAllLegalMoves(sideToMove, board);
            
            if (DateTime.UtcNow > Deadline)
                throw new TimeoutException();

            if (allMoves.Count == 0)
            {
                if (Game.IsKingInCheck(sideToMove, board))
                    return -Kenith.CHECKMATE_SCORE + ply;
                return Kenith.STALEMATE_SCORE;
            }

            if (depth == 0)
                return Quiescence(board, alpha, beta, sideToMove, 0, allMoves);

            var orderedMoves = OrderMoves.OrderMovesList(allMoves, board, ply);
            
            // try the best move from last time first
            if (tableMove != null)
            {
                int index = orderedMoves.FindIndex(m => m.from == tableMove.from && m.to == tableMove.to);
                if (index > 0)
                {
                    var move = orderedMoves[index];
                    orderedMoves.RemoveAt(index);
                    orderedMoves.Insert(0, move);
                }
            }

            int maxScore = -int.MaxValue;
            Move.MoveInfo bestMove = orderedMoves[0];
            
            bool prune = false;

            searchPath.Add(key);

            for (int i = 0; i < orderedMoves.Count; i++)
            {
                if (!prune)
                {
                    // Board tempBoard  = board.Clone();
                    // ApplyMove.ApplyMoveToBoard(tempBoard, orderedMoves[i]);
                    
                    //print every move
                    // Console.Clear();
                    // tempBoard.PrintBoard(sideToMove);
                    
                    char opponentSide = sideToMove == 'w' ? 'b' : 'w';
                    var undo = ApplyMove.MakeMove(board, orderedMoves[i]);
                    int score;
                    try
                    {
                        bool reduce = depth >= 3 && i >= 3 && !inCheck && OrderMoves.IsQuiet(orderedMoves[i])
                                      && !Game.IsKingInCheck(opponentSide, board);
                        score = alpha + 1;

                        if (reduce)
                            score = -RunMinimax(board, depth - 2, -alpha - 1, -alpha, opponentSide, ply + 1);

                        // search properly if it was not reduced, or turned out to be good
                        if (score > alpha)
                            score = -RunMinimax(board, depth - 1, -beta, -alpha, opponentSide, ply + 1);
                    }
                    finally
                    {
                        ApplyMove.UndoMove(board, orderedMoves[i], undo);
                        // the search is being abandoned, so forget this line
                        if (DateTime.UtcNow > Deadline)
                            searchPath.Clear();
                    }

                    if (score > maxScore)
                    {
                        maxScore = score;
                        bestMove = orderedMoves[i];
                    }
                    if (score > alpha)    
                        alpha = score;
                    
                    prune = (alpha >= beta) ? true : false;
                    if (prune)
                        OrderMoves.RecordCutoff(orderedMoves[i], depth, ply);
                }
            }
            searchPath.Remove(key);

            var type = TranspositionTable.ScoreType.Exact;
            if (maxScore <= originalAlpha) type = TranspositionTable.ScoreType.AtMost;
            else if (maxScore >= beta) type = TranspositionTable.ScoreType.AtLeast;

            TranspositionTable.Store(key, depth, maxScore, type, bestMove, ply);

            return maxScore;
        }

        private static bool HasPieces(Board board, char side)
        {
            int colour = side == 'w' ? Pieces.WHITE : Pieces.BLACK;

            for (int i = 0; i < 64; i++)
            {
                int piece = board.gameBoard[i] * colour;
                if (piece >= Pieces.KNIGHT && piece <= Pieces.ROOK)
                    return true;
            }
            return false;
        }

        public static int Quiescence(Board board, int alpha, int beta, char sideToMove, int extra = 0, List<Move.MoveInfo> allMoves = null)
        {
            if (extra > deepestExtra)
                deepestExtra = extra;
            
            if (DateTime.UtcNow > Deadline)
                throw new TimeoutException();
            
            int maxScore = Eval.EvaluatePosition(board, sideToMove);

            if (maxScore >= beta)
                return maxScore;
            if (maxScore > alpha)
                alpha = maxScore;

            if (allMoves == null)
                allMoves = Game.GenerateAllLegalMoves(sideToMove, board);

            var captures = allMoves.FindAll(move =>
                move.moveType == Move.MoveType.Capture ||
                move.moveType == Move.MoveType.PromotionCapture ||
                move.moveType == Move.MoveType.EnPassant);

            var orderedMoves = OrderMoves.OrderMovesList(captures, board);

            bool prune = false;

            for (int i = 0; i < orderedMoves.Count; i++)
            {
                if (!prune)
                {
                    // Board tempBoard = board.Clone();
                    // ApplyMove.ApplyMoveToBoard(tempBoard, orderedMoves[i]);

                    char opponentSide = sideToMove == 'w' ? 'b' : 'w';
                    var undo = ApplyMove.MakeMove(board, orderedMoves[i]);
                    int score;
                    try
                    {
                        score = -Quiescence(board, -beta, -alpha, opponentSide, extra + 1);
                    }
                    finally
                    {
                        ApplyMove.UndoMove(board, orderedMoves[i], undo);
                    }

                    if (score > maxScore)
                        maxScore = score;
                    if (score > alpha)
                        alpha = score;

                    prune = (alpha >= beta) ? true : false;
                }
            }
            return maxScore;
        }
    }
}