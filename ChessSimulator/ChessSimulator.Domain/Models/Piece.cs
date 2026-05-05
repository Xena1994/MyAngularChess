using ChessSimulator.Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChessSimulator.Domain.Models
{

    public class Piece
    {
        private static readonly object idLock = new object();
        private static int nextId = 1;
        private const int MaxId = 32;

        public int Id { get; set; }
        public TypePiece Type { get; set; }
        public Color Color { get; set; }
        public Position Pos { get; set; } = new Position(0, 0);
        public bool HasMoved { get; set; } = false;
        public int? LastDoubleStepTurn { get; set; } = null; 

        public Piece(TypePiece type, Color color, Position pos)
        {
            lock (idLock)
            {
                Id = nextId;
                nextId = (nextId % MaxId) + 1; 
            }

            Type = type;
            Color = color;
            Pos = pos;
        }

        public Piece() {

            lock (idLock)
            {
                Id = nextId;
                nextId = (nextId % MaxId) + 1;
            }

        }

        public Piece Clone()
        {
            return new Piece
            {
                Id = Id,
                Type = Type,
                Color = Color,
                Pos = new Position(Pos.File, Pos.Rank),
                HasMoved = HasMoved,
                LastDoubleStepTurn = LastDoubleStepTurn
            };
        }
    }

}
