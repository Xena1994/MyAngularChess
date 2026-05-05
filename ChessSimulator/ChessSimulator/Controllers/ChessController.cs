using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using ChessSimulator.Application.DTOs;
using ChessSimulator.Application.Services;
using ChessSimulator.Domain.Models;

namespace ChessSimulator.Api.Controllers
{
    [ApiController]
    [Route("chess/[controller]")]
    public class ChessController : ControllerBase
    {
        private readonly IChessRepo _repo;
        private readonly MoveValidator _validator;

        public ChessController(IChessRepo repo, MoveValidator validator)
        {
            _repo = repo ?? throw new ArgumentNullException(nameof(repo));
            _validator = validator ?? throw new ArgumentNullException(nameof(validator));
        }

        [HttpGet("state")]
        public ActionResult<GameStateDto> GetState()
        {
            var state = BuildStateDto();
            return Ok(state);
        }

        [HttpPost("move")]
        public ActionResult<object> PostMove([FromBody] MoveRequest req)
        {
            if (req == null) return BadRequest(new { message = "Empty payload" });

            if (!IsValidFileRank(req.FromFile, req.FromRank) || !IsValidFileRank(req.ToFile, req.ToRank))
                return BadRequest(new { message = "Invalid coordinates", state = BuildStateDto() });

            var from = new Position(req.FromFile, req.FromRank);
            var to = new Position(req.ToFile, req.ToRank);

            var piece = _repo.GetPieceAt(from);
            if (piece == null) return BadRequest(new { message = "No piece at source", state = BuildStateDto() });


            if (piece.Color != _repo.CurrentTurn)
                return BadRequest(new { message = "Not this player's turn", state = BuildStateDto() });

            var tryMoveMethod = _validator?.GetType().GetMethod("TryMove", new Type[] { typeof(MoveRequest) });
            if (tryMoveMethod != null)
            {
                var result = tryMoveMethod.Invoke(_validator, new object[] { req });
                if (result != null)
                {
                    var okProp = result.GetType().GetProperty("Ok");
                    var errProp = result.GetType().GetProperty("ErrorMessage");
                    var stateProp = result.GetType().GetProperty("State");

                    bool ok = okProp != null && (bool)okProp.GetValue(result)!;
                    string? err = errProp != null ? (string?)errProp.GetValue(result) : null;
                    var state = stateProp != null ? stateProp.GetValue(result) as GameStateDto : null;

                    if (!ok) return BadRequest(new { message = err ?? "Invalid move", state = state ?? BuildStateDto() });
                    return Ok(new { message = (state?.Message ?? "Ruch wykonany."), state = state ?? BuildStateDto() });
                }
            }


            var destPiece = _repo.GetPieceAt(to);
            if (destPiece != null)
            {
                _repo.Remove(destPiece);
            }

            piece.Pos = to;
            piece.HasMoved = true;


            try
            {
                _repo.TurnNumber = _repo.TurnNumber + 1;
                _repo.CurrentTurn = _repo.CurrentTurn == Color.White ? Color.Black : Color.White;
            }
            catch
            {

            }

            var newState = BuildStateDto();
            newState.Message = "Ruch wykonany.";
            return Ok(new { message = newState.Message, state = newState });
        }

        [HttpPost("reset")]
        public ActionResult<GameStateDto> Reset()
        {
            if (_repo is Infrastructure.InMemoryChessRepository memRepo)
            {
                memRepo.ResetBoard();
            }
            else
            {
               /*TODO*/
            }

            var state = BuildStateDto();
            return Ok(state);
        }

        private GameStateDto BuildStateDto()
        {
            var pieces = _repo.GetAll() ?? Enumerable.Empty<Piece>();

            var dto = new GameStateDto
            {
                CurrentTurn = _repo.CurrentTurn.ToString(),
                Pieces = pieces.Select(p => new PieceDto
                {
                    Id = p.Id,
                    Type = p.Type.ToString(),
                    Color = p.Color.ToString(),
                    File = p.Pos?.File ?? 0,
                    Rank = p.Pos?.Rank ?? 0,
                    Svg = null
                }).ToList(),
                GameOver = false,
                Winner = null,
                Message = null
            };

            (int whitePts, int blackPts) = ComputePoints(pieces);
            dto.WhitePoints = whitePts;
            dto.BlackPoints = blackPts;

            return dto;
        }

        private (int whitePoints, int blackPoints) ComputePoints(IEnumerable<Piece> pieces)
        {
            int Value(TypePiece t) => t switch
            {
                TypePiece.Pawn => 1,
                TypePiece.Knight => 3,
                TypePiece.Bishop => 3,
                TypePiece.Rook => 5,
                TypePiece.Queen => 9,
                TypePiece.King => 0,
                _ => 0
            };

            int wp = 0, bp = 0;
            foreach (var p in pieces)
            {
                if (p.Color == Color.White) wp += Value(p.Type);
                else bp += Value(p.Type);
            }
            return (wp, bp);
        }

        private bool IsValidFileRank(int file, int rank) => file >= 1 && file <= 8 && rank >= 1 && rank <= 8;
    }
}
