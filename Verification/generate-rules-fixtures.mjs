import { readFile, writeFile } from 'node:fs/promises';
import { runInNewContext } from 'node:vm';

const [source, output] = process.argv.slice(2);
const window = {};
runInNewContext(await readFile(source, 'utf8'), { window });
const game = window.Xiangqi;
let seed = 1009;
function pick(count) {
  seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0;
  return seed % count;
}

function fixture(id, board, history = []) {
  const sides = {};
  for (const side of ['r', 'b']) {
    const moves = game.getLegalMoves(board, side);
    sides[side] = {
      inCheck: game.isInCheck(board, side),
      fen: game.toFEN(board, side),
      moves: moves.map(move => ({
        ...move,
        notation: game.toNotation(board, move),
        nextFen: game.toFEN(game.applyMove(board, move), side === 'r' ? 'b' : 'r'),
      })),
    };
  }
  return { id, board, history, opening: game.detectOpening(history), sides };
}

const positions = [fixture('initial', game.createInitialBoard())];
for (let match = 0; match < 3; match++) {
  let board = game.createInitialBoard();
  let side = 'r';
  const history = [];
  for (let ply = 0; ply < 80; ply++) {
    const moves = game.getLegalMoves(board, side);
    if (ply % 5 === 0 || moves.length === 0 || game.isInCheck(board, side)) {
      positions.push(fixture(`game-${match}-ply-${ply}`, board, history.slice()));
    }
    if (!moves.length) break;
    const move = moves[pick(moves.length)];
    history.push({ notation: game.toNotation(board, move) });
    board = game.applyMove(board, move);
    side = side === 'r' ? 'b' : 'r';
  }
}
const cases = {
  'facing-kings': [[0, 4, 'bK'], [9, 4, 'rK']],
  'pinned-rook': [[0, 4, 'bK'], [9, 4, 'rK'], [6, 4, 'rR']],
  'cannon-screen': [[0, 4, 'bK'], [9, 4, 'rK'], [6, 4, 'rC'], [4, 4, 'bP'], [6, 0, 'bH']],
  'horse-leg': [[0, 3, 'bK'], [9, 4, 'rK'], [6, 4, 'rH'], [5, 4, 'bP']],
  'elephant-eye': [[0, 3, 'bK'], [9, 4, 'rK'], [5, 2, 'rE'], [6, 3, 'bP']],
  'river-pawns': [[0, 3, 'bK'], [9, 4, 'rK'], [4, 7, 'rP'], [5, 8, 'bP']],
  'mate': [[0, 4, 'bK'], [9, 4, 'rK'], [2, 3, 'rR'], [2, 4, 'rR'], [2, 5, 'rR']],
};
for (const [id, pieces] of Object.entries(cases)) {
  const board = Array.from({ length: 10 }, () => Array(9).fill(null));
  for (const [row, column, piece] of pieces) board[row][column] = piece;
  positions.push(fixture(id, board));
}
await writeFile(output, JSON.stringify({ seed: 1009, positions }) + '\n');
