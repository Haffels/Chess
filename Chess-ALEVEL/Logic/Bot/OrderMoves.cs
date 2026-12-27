namespace Game.Logic.Bot
{
    public class OrderMoves
    {
        private static readonly Move.MoveInfo[,] killers = new Move.MoveInfo[128, 2];
        private static readonly int[,] history = new int[64, 64];

        public static void Clear()
        {
            Array.Clear(killers);
            Array.Clear(history);
        }

        public static bool IsQuiet(Move.MoveInfo m)
        {
            return m.moveType != Move.MoveType.Capture && m.moveType != Move.MoveType.PromotionCapture &&
                   m.moveType != Move.MoveType.Promotion && m.moveType != Move.MoveType.EnPassant;
        }

        public static void RecordCutoff(Move.MoveInfo m, int depth, int ply)
        {
            if (!IsQuiet(m) || ply >= 128)
                return;

            if (!Same(killers[ply, 0], m))
            {
                killers[ply, 1] = killers[ply, 0];
                killers[ply, 0] = m;
            }
            history[m.from, m.to] = Math.Min(history[m.from, m.to] + depth * depth, 6000);
        }

        private static bool Same(Move.MoveInfo a, Move.MoveInfo b)
        {
            return a != null && a.from == b.from && a.to == b.to;
        }

        public static List<Move.MoveInfo> OrderMovesList(List<Move.MoveInfo> moves, Board board, int ply = -1)
        {
            int[] scores = new int[moves.Count];

            for (int i = 0; i < moves.Count; i++)
            {
                int score = 0;
                Move.MoveInfo m = moves[i];

                if (m.moveType == Move.MoveType.Castle)
                    score += 700;
                
                if (m.moveType == Move.MoveType.Promotion || m.moveType == Move.MoveType.PromotionCapture)
                    score += 800;

                if (m.to == 27 || m.to == 28 || m.to == 35 || m.to == 36)
                    score += 20;

                if (m.moveType == Move.MoveType.Capture || m.moveType == Move.MoveType.PromotionCapture)  
                {
                    int capturedPiece = Math.Abs(board.gameBoard[m.to]);
                    int attackingPiece = Math.Abs(board.gameBoard[m.from]);
                    int victimValue = Kenith.pieceValues.ContainsKey(capturedPiece) ? Kenith.pieceValues[capturedPiece]  : 0;
                    int attackerValue = Kenith.pieceValues.ContainsKey(attackingPiece) ? Kenith.pieceValues[attackingPiece] : 0;
                    
                    score += victimValue * 10 - attackerValue;
                }
                // order: captures and promotions, then killers, then history
                if (!IsQuiet(m))
                    score += 10000;
                else if (ply >= 0 && ply < 128)
                {
                    if (Same(killers[ply, 0], m)) score += 8000;
                    else if (Same(killers[ply, 1], m)) score += 7000;
                    else score += history[m.from, m.to];
                }

                scores[i] = score;
            }
            
            //BUUBLE sort
            for (int i = 0; i < moves.Count - 1; i++)
            {
                for (int j = 0; j < moves.Count - 1 - i; j++)
                {
                    if (scores[j] < scores[j + 1])
                    {
                        int tempScore;
                        Move.MoveInfo tempMove;
                        
                        tempScore = scores[j];
                        scores[j] = scores[j + 1];
                        scores[j + 1] = tempScore;

                        tempMove = moves[j];
                        moves[j] = moves[j + 1];
                        moves[j + 1] = tempMove;
                    }
                }
            }
            return moves;
        }
    }
}
