using ChessSimulator.Domain.Models;

namespace ChessSimulator.Infrastructure
{

    public class InMemoryChessRepository : IChessRepo
    {
        private readonly List<Piece> _pieces = new();
        private int _idCounter = 1;

        public InMemoryChessRepository()
        {
            ResetBoard();
        }

        public IEnumerable<Piece> GetAll() => _pieces;

        public Piece? GetPieceAt(Position p) => _pieces.FirstOrDefault(x => x.Pos == p);

        public void Remove(Piece p)
        {
            if (p == null) return;
            var target = _pieces.FirstOrDefault(x => x.Id == p.Id)
                         ?? _pieces.FirstOrDefault(x => x.Pos == p.Pos && x.Type == p.Type && x.Color == p.Color);
            if (target != null) _pieces.Remove(target);
        }

        public void Add(Piece p)
        {
            if (p == null) return;

            if (p.Id == 0)
            {
                p.Id = _idCounter++;
            }

            if (!p.HasMoved) p.HasMoved = false;
            if (p.LastDoubleStepTurn == 0) p.LastDoubleStepTurn = int.MinValue;

            _pieces.Add(p);
        }

        public Color CurrentTurn { get; set; } = Color.White;
        public int TurnNumber { get; set; } = 1;

        public void ResetBoard()
        {
            _pieces.Clear();
            _idCounter = 1;


            Add(new Piece(TypePiece.Rook, Color.White, new Position(1, 1)));
            Add(new Piece(TypePiece.Knight, Color.White, new Position(2, 1)));
            Add(new Piece(TypePiece.Bishop, Color.White, new Position(3, 1)));
            Add(new Piece(TypePiece.Queen, Color.White, new Position(4, 1)));
            Add(new Piece(TypePiece.King, Color.White, new Position(5, 1)));
            Add(new Piece(TypePiece.Bishop, Color.White, new Position(6, 1)));
            Add(new Piece(TypePiece.Knight, Color.White, new Position(7, 1)));
            Add(new Piece(TypePiece.Rook, Color.White, new Position(8, 1)));
            for (int f = 1; f <= 8; f++) Add(new Piece(TypePiece.Pawn, Color.White, new Position(f, 2)));


            Add(new Piece(TypePiece.Rook, Color.Black, new Position(1, 8)));
            Add(new Piece(TypePiece.Knight, Color.Black, new Position(2, 8)));
            Add(new Piece(TypePiece.Bishop, Color.Black, new Position(3, 8)));
            Add(new Piece(TypePiece.Queen, Color.Black, new Position(4, 8)));
            Add(new Piece(TypePiece.King, Color.Black, new Position(5, 8)));
            Add(new Piece(TypePiece.Bishop, Color.Black, new Position(6, 8)));
            Add(new Piece(TypePiece.Knight, Color.Black, new Position(7, 8)));
            Add(new Piece(TypePiece.Rook, Color.Black, new Position(8, 8)));
            for (int f = 1; f <= 8; f++) Add(new Piece(TypePiece.Pawn, Color.Black, new Position(f, 7)));

            CurrentTurn = Color.White;
            TurnNumber = 1;
        }


        public Piece? GetPieceById(int id) => _pieces.FirstOrDefault(x => x.Id == id);


        public Piece AddPromotedPiece(TypePiece type, Color color, Position pos)
        {
            var p = new Piece(type, color, pos);
            p.Id = _idCounter++;
            p.HasMoved = true;
            _pieces.Add(p);
            return p;
        }
    }
}
