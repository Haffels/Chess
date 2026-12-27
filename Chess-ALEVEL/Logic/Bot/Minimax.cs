namespace Game.Logic.Bot
{
    public class Minimax
    {
        public static int deepestExtra = 0;
        public static DateTime Deadline = DateTime.MaxValue;

        public static int RunMinimax(Board board, int depth, int alpha, int beta, char sideToMove)
        {
            var allMoves = Game.GenerateAllLegalMoves(sideToMove, board);
            
            if (DateTime.UtcNow > Deadline)
                throw new TimeoutException();

            if (allMoves.Count == 0)
            {
                if (Game.IsKingInCheck(sideToMove, board))
                    return -Kenith.CHECKMATE_SCORE + (Kenith.MAX_DEPTH - depth);
                return Kenith.STALEMATE_SCORE;
            }

            if (depth == 0)
                return Quiescence(board, alpha, beta, sideToMove, 0, allMoves);

            var orderedMoves = OrderMoves.OrderMovesList(allMoves, board);
            
            int maxScore = -int.MaxValue;
            
            bool prune = false;

            for (int i = 0; i < orderedMoves.Count; i++)
            {
                if (!prune)
                {
                    Board tempBoard  = board.Clone();
                    ApplyMove.ApplyMoveToBoard(tempBoard, orderedMoves[i]);
                    
                    //print every move
                    // Console.Clear();
                    // tempBoard.PrintBoard(sideToMove);
                    
                    char opponentSide = sideToMove == 'w' ? 'b' : 'w';
                    int score = -RunMinimax(tempBoard, depth - 1, -beta, -alpha, opponentSide);

                    if (score > maxScore) 
                        maxScore = score;
                    if (score > alpha)    
                        alpha = score;
                    
                    prune = (alpha >= beta) ? true : false;
                }
            }
            return maxScore;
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
                    Board tempBoard = board.Clone();
                    ApplyMove.ApplyMoveToBoard(tempBoard, orderedMoves[i]);

                    char opponentSide = sideToMove == 'w' ? 'b' : 'w';
                    int score = -Quiescence(tempBoard, -beta, -alpha, opponentSide, extra + 1);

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