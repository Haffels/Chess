namespace Game.Logic.Bot
{
    public class TranspositionTable
    {
        public enum ScoreType { Exact, AtLeast, AtMost }

        public struct Entry
        {
            public ulong key;
            public int depth;
            public int score;
            public ScoreType type;
            public Move.MoveInfo bestMove;
        }

        private const int SIZE = 1 << 20;
        private const int MATE_BOUND = Kenith.CHECKMATE_SCORE - 1000;
        private static readonly Entry[] entries = new Entry[SIZE];
        
        public static void Clear()
        {
            Array.Clear(entries);
            OrderMoves.Clear();
        }

        public static bool TryGet(ulong key, out Entry entry)
        {
            entry = entries[key % SIZE];
            return entry.bestMove != null && entry.key == key;
        }

        public static void Store(ulong key, int depth, int score, ScoreType type, Move.MoveInfo bestMove, int ply)
        {
            if (score > MATE_BOUND) score += ply;
            if (score < -MATE_BOUND) score -= ply;

            entries[key % SIZE] = new Entry { key = key, depth = depth, score = score, type = type, bestMove = bestMove };
        }

        public static int ReadScore(Entry entry, int ply)
        {
            if (entry.score > MATE_BOUND) return entry.score - ply;
            if (entry.score < -MATE_BOUND) return entry.score + ply;
            return entry.score;
        }
    }
}
