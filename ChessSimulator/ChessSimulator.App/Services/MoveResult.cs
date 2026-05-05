using ChessSimulator.Application.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChessSimulator.Application.Services
{
    public class MoveResult
    {
        public bool Ok { get; set; }
        public StateDto? State { get; set; }
        public string? ErrorMessage { get; set; }
    }

}
