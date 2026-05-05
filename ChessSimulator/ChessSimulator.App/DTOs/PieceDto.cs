using ChessSimulator.Application.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChessSimulator.Application.DTOs
{
    public class PieceDto
    {
        public int? Id { get; set; }
        public string? Type { get; set; }
        public string? Color { get; set; }
        public int? File { get; set; }
        public int? Rank { get; set; }
        public string? Svg { get; set; }
    }
}

