namespace Game.Logic.Bot
{
    public class FindBestMove
    {
        //change here
        public static Move.MoveInfo FindBestMoveNow(char sideToMove, Board board, int timeMs = 4000)
        {
            var allMoves = Game.GenerateAllLegalMoves(sideToMove, board);

            if (allMoves.Count == 0) 
                return null;

            var orderedMoves = OrderMoves.OrderMovesList(allMoves, board);
            Move.MoveInfo bestMove = orderedMoves[0];

            char opponentSide = sideToMove == 'w' ? 'b' : 'w';
            DateTime endTime = DateTime.UtcNow.AddMilliseconds(timeMs);

            TranspositionTable.Clear();

            try
            {
                for (int depth = 1; depth <= Kenith.MAX_DEPTH; depth++)
                {
                    Minimax.Deadline = depth == 1 ? DateTime.MaxValue : endTime;
                    Minimax.deepestExtra = 0;

                    Move.MoveInfo depthBestMove = null;
                    int bestScore = -int.MaxValue;
                    int alpha = -int.MaxValue;
                    int beta = int.MaxValue;

                    for (int i = 0; i < orderedMoves.Count; i++)
                    {
                        // Board tempBoard = board.Clone();
                        // ApplyMove.ApplyMoveToBoard(tempBoard, orderedMoves[i]);

                        var undo = ApplyMove.MakeMove(board, orderedMoves[i]);
                        int score;
                        try
                        {
                            score = -Minimax.RunMinimax(board, depth - 1, -beta, -alpha, opponentSide);
                        }
                        finally
                        {
                            ApplyMove.UndoMove(board, orderedMoves[i], undo);
                        }

                        if (score > bestScore)
                        {
                            bestScore = score;
                            depthBestMove = orderedMoves[i];
                        }
                        if (score > alpha) 
                            alpha = score;
                    }

                    bestMove = depthBestMove;
                    
                    orderedMoves.Remove(bestMove);
                    orderedMoves.Insert(0, bestMove);

                    // debug
                    Console.WriteLine($" depth {depth} deepest {depth + Minimax.deepestExtra} score {bestScore}");
                }
            }
            catch (TimeoutException) { }

            Minimax.Deadline = DateTime.MaxValue;
            return bestMove;
        }
    }
}