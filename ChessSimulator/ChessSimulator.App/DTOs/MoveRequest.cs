using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChessSimulator.Application.DTOs
{
    public class MoveRequest
    {
        public int FromFile { get; set; }
        public int FromRank { get; set; }
        public int ToFile { get; set; }
        public int ToRank { get; set; }
        public string? PlayerColor { get; set; }
        public int? PieceId { get; set; }
        public int? CapturedPieceId { get; set; } 
        public string? PromoteTo { get; set; }
    }
}