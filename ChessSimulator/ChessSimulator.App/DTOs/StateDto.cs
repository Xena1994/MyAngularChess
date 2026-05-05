using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChessSimulator.Application.DTOs
{
    public class StateDto
    {
        public string CurrentTurn { get; set; } = "White";
        public int WhitePoints { get; set; }
        public int BlackPoints { get; set; }
        public bool GameOver { get; set; }
        public string? Winner { get; set; }
        public string? Message { get; set; }
        public List<object>? Pieces { get; set; }
    }
}
