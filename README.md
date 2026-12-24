# Chess Engine

An A-Level Computer Science coursework project implementing a console-based chess engine and bot (**Kenith**) in C# on .NET.

## Running the App

```bash
git clone https://github.com/Haffels/Chess
cd Chess/Chess-ALEVEL
dotnet run
```

## Features

- **Game Modes:** Player vs. Bot, Player vs. Player, and Bot vs. Bot.
- **Orientation and Display:** Side selection (`w` or `b`) with the board rendered from the chosen side's perspective using Unicode piece symbols.
- **Move Input:** Algebraic square notation (e.g., `e2`, `e4`), legal move listing for the selected piece, and a promotion choice prompt (Queen, Rook, Bishop, or Knight) for human players.
- **Clock / Timer:** Optional background-threaded per-side countdown timer (defaults to 10 minutes per side, configurable in minutes).
- **FEN Support:** Loads board layouts from FEN strings via `FenLoader` (first/board field).

## Rules and Game State Detection

- **Movement and Special Moves:** Standard movement, captures, double pawn advances, en passant, kingside/queenside castling, and pawn promotion.
- **Legality Validation:** Pseudo-legal move generation filtered against king safety and castling pass-through checks.
- **Endgame and Draw Conditions:** Check, checkmate, stalemate, fifty-move rule, threefold repetition, and insufficient material.

## Architecture Overview

### Core Game Logic (`Game.Logic`)

- **Board Representation:** 1D `int[64]` array using signed integer piece encoding with `Board.Clone()` for move simulation.
- **Move Generation:** `Move` base class with `SlideMoves` ray-casting, piece classes (`Pawn`, `Knight`, `Bishop`, `Rook`, `Queen`, `King`), `MoveType` enum, and `MovePieces` dispatch.
- **Game State and Execution:** `Game` handles legality checks, history tracking, and draw rules; `MakingMoves` manages turn flow, castling rights, en passant markers, timers, and move execution; `Square` handles coordinate parsing and formatting.

### Search and Evaluation (`Game.Logic.Bot` - Kenith)

- **Search Algorithm:** Negamax formulation of Minimax with alpha-beta pruning.
- **Adaptive Depth:** Adjusts search depth between 4 and 8 ply using move count and remaining material (`GetAdaptiveDepth`).
- **Move Ordering:** Scores captures with MVV-LVA alongside bonuses for castling, promotions, and central squares, ordered with bubble sort (`OrderMoves`).
- **Position Evaluation:** Combines centipawn material values, piece-square tables, opening development checks, king safety (adjacent friendly pieces), doubled-pawn penalties, and castling bonuses (`Eval`, `Kenith`).

## Project Scope Notes

- Currently implemented as a console application without audio effects or theme switching.
- Search does not include quiescence search, transposition tables, or principal variation move ordering.