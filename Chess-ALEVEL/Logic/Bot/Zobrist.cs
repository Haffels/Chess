namespace Game.Logic.Bot
{
    public class Zobrist
    {
        private static readonly ulong[,] pieceKeys = new ulong[13, 64];
        private static readonly ulong[] enPassantKeys = new ulong[8];
        private static readonly ulong blackToMoveKey;

        static Zobrist()
        {
            var random = new Random(2026);

            for (int piece = 0; piece < 13; piece++)
                for (int square = 0; square < 64; square++)
                    pieceKeys[piece, square] = (ulong)random.NextInt64();

            for (int file = 0; file < 8; file++)
                enPassantKeys[file] = (ulong)random.NextInt64();

            blackToMoveKey = (ulong)random.NextInt64();
        }

        public static ulong ComputeKey(Board board, char sideToMove)
        {
            ulong key = 0;

            for (int i = 0; i < 64; i++)
            {
                int piece = board.gameBoard[i];
                if (piece != Pieces.NO_PIECE)
                    key ^= pieceKeys[piece + 6, i];
            }

            if (board.enPassantSquare != -1)
                key ^= enPassantKeys[board.enPassantSquare % 8];

            if (sideToMove == 'b')
                key ^= blackToMoveKey;

            return key;
        }
    }
}
