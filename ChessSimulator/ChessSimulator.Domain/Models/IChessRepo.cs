using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChessSimulator.Domain.Models
{
    public interface IChessRepo
    {
        IEnumerable<Piece> GetAll();
        Piece? GetPieceAt(Position p);
        void Remove(Piece p);
        void Add(Piece p);
        Color CurrentTurn { get; set; }
        int TurnNumber { get; set; }
    }
}
