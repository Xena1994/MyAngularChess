using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ChessSimulator.Application.DTOs;
using ChessSimulator.Domain.Models;
using ChessSimulator.Infrastructure;
using System.Xml.Linq;


namespace ChessSimulator.Application.Services
{

    public class MoveValidator
    {
        private readonly IChessRepo _repo;

        public MoveValidator(IChessRepo repo)
        {
            _repo = repo;
        }

        public MoveResult TryMove(MoveRequest req)
        {
            if (req == null) return Fail("Brak żądania ruchu.");
            var from = new Position(req.FromFile, req.FromRank);
            var to = new Position(req.ToFile, req.ToRank);
            if (!from.IsValid() || !to.IsValid()) return Fail("Niepoprawne współrzędne pola.");

            var allPieces = _repo.GetAll().ToList();


            Piece? piece = null;
            if (req.PieceId.HasValue)
                piece = allPieces.FirstOrDefault(p => p.Id == req.PieceId.Value);
            if (piece == null)
                piece = allPieces.FirstOrDefault(p => p.Pos.Equals(from));
            if (piece == null) return Fail("Brak figury na polu źródłowym.");

            if (!TryParseColor(req.PlayerColor, out Color playerColor))
                return Fail("Nieprawidłowy kolor gracza.");
            if (playerColor != piece.Color)
                return Fail("To nie jest figura tego gracza.");


            var destPiece = _repo.GetPieceAt(to);


            var pseudo = GeneratePseudoLegalMoves(piece, allPieces);


            if (!pseudo.Any(p => p.Equals(to)))
                return Fail("Ruch niedozwolony dla tej figury.");

            bool isEnPassant = false;
            Piece? enPassantCapturedRepo = null;
            if (piece.Type == TypePiece.Pawn && destPiece == null && from.File != to.File)
            {

                enPassantCapturedRepo = allPieces.FirstOrDefault(p =>
                    p.Type == TypePiece.Pawn &&
                    p.Color != piece.Color &&
                    p.Pos.File == to.File &&
                    p.Pos.Rank == from.Rank &&
                    p.LastDoubleStepTurn == _repo.TurnNumber - 1);
                if (enPassantCapturedRepo != null) isEnPassant = true;
            }


            var snapshot = ClonePieces(allPieces);
            var moving = snapshot.FirstOrDefault(p => p.Id == piece.Id)
                         ?? snapshot.First(p => p.Pos.Equals(piece.Pos) && p.Type == piece.Type && p.Color == piece.Color);


            Piece? capturedInSnapshot = null;
            if (isEnPassant && enPassantCapturedRepo != null)
            {
                capturedInSnapshot = snapshot.FirstOrDefault(p =>
                    p.Pos.File == enPassantCapturedRepo.Pos.File &&
                    p.Pos.Rank == enPassantCapturedRepo.Pos.Rank &&
                    p.Type == TypePiece.Pawn &&
                    p.Color == enPassantCapturedRepo.Color);
                if (capturedInSnapshot != null) snapshot.Remove(capturedInSnapshot);
                else return Fail("Nieprawidłowy stan: brak piona do bicia en-passant w kopii stanu.");
            }
            else
            {

                capturedInSnapshot = snapshot.FirstOrDefault(p => p.Pos.Equals(to));
                if (capturedInSnapshot != null) snapshot.Remove(capturedInSnapshot);
            }


            bool isCastle = false;
            if (moving.Type == TypePiece.King && Math.Abs(to.File - from.File) == 2 && from.Rank == to.Rank)
            {
                isCastle = true;

                if (to.File == 7) 
                {
                    var rook = snapshot.FirstOrDefault(p => p.Type == TypePiece.Rook && p.Color == moving.Color && p.Pos.Equals(new Position(8, from.Rank)));
                    if (rook != null)
                        rook.Pos = new Position(6, from.Rank);
                }
                else if (to.File == 3) 
                {
                    var rook = snapshot.FirstOrDefault(p => p.Type == TypePiece.Rook && p.Color == moving.Color && p.Pos.Equals(new Position(1, from.Rank)));
                    if (rook != null)
                        rook.Pos = new Position(4, from.Rank);
                }
            }


            moving.Pos = new Position(to.File, to.Rank);
            moving.HasMoved = true;
            if (moving.Type == TypePiece.Pawn && Math.Abs(to.Rank - from.Rank) == 2)
                moving.LastDoubleStepTurn = _repo.TurnNumber;


            if (moving.Type == TypePiece.Pawn && (to.Rank == 8 || to.Rank == 1))
            {
                moving.Type = ParsePromotionType(req.PromoteTo) ?? TypePiece.Queen;
            }


            var ownKing = snapshot.FirstOrDefault(p => p.Type == TypePiece.King && p.Color == piece.Color);
            if (ownKing == null) return Fail("Brak króla danego koloru (błąd stanu).");

            if (IsSquareAttacked(snapshot, ownKing.Pos, OppositeColor(piece.Color)))
            {
                return Fail("Ruch pozostawia króla w szachu (niedozwolony).");
            }


            if (isCastle)
            {

                if (!CanCastleInRealState(piece, from, to, allPieces))
                    return Fail("Roszada niedozwolona (warunki nie spełnione).");
            }


            if (isEnPassant && enPassantCapturedRepo != null)
            {
                var found = _repo.GetAll().FirstOrDefault(p => p.Id == enPassantCapturedRepo.Id)
                            ?? _repo.GetAll().FirstOrDefault(p => p.Pos.Equals(enPassantCapturedRepo.Pos) && p.Type == PieceAtPositionType(enPassantCapturedRepo, allPieces));
                if (found != null) _repo.Remove(found);
                else return Fail("Ruch niedozwolony: brak piona do bicia en-passant w repo.");
            }
            else
            {

                if (destPiece != null || req.CapturedPieceId.HasValue)
                {
                    if (req.CapturedPieceId.HasValue)
                    {
                        var foundById = _repo.GetAll().FirstOrDefault(p => p.Id == req.CapturedPieceId.Value);
                        if (foundById != null)
                            _repo.Remove(foundById);
                        else
                        {
                            var foundByPos = _repo.GetAll().FirstOrDefault(p => p.Pos.Equals(to));
                            if (foundByPos != null) _repo.Remove(foundByPos);
                            else return Fail("Ruch niedozwolony: brak zbitej figury w repo.");
                        }
                    }
                    else
                    {
                        var found = _repo.GetAll().FirstOrDefault(p => p.Pos.Equals(to));
                        if (found != null) _repo.Remove(found);
                        else return Fail("Ruch niedozwolony: brak zbitej figury w repo.");
                    }
                }
            }


            var repoPiece = _repo.GetAll().FirstOrDefault(p => p.Id == piece.Id)
                            ?? _repo.GetAll().FirstOrDefault(p => p.Pos.Equals(from) && p.Type == piece.Type && p.Color == piece.Color);

            if (repoPiece == null) return Fail("Nie odnaleziono poruszanej figury w repo.");


            if (repoPiece.Type == TypePiece.King && Math.Abs(to.File - from.File) == 2 && from.Rank == to.Rank)
            {

                if (to.File == 7)
                {
                    var rook = _repo.GetAll().FirstOrDefault(p => p.Type == TypePiece.Rook && p.Color == repoPiece.Color && p.Pos.Equals(new Position(8, from.Rank)));
                    if (rook != null) rook.Pos = new Position(6, from.Rank);
                    else return Fail("Brak wieży do roszady (repo).");
                }
                else if (to.File == 3)
                {
                    var rook = _repo.GetAll().FirstOrDefault(p => p.Type == TypePiece.Rook && p.Color == repoPiece.Color && p.Pos.Equals(new Position(1, from.Rank)));
                    if (rook != null) rook.Pos = new Position(4, from.Rank);
                    else return Fail("Brak wieży do roszady (repo).");
                }
            }


            repoPiece.Pos = new Position(to.File, to.Rank);
            repoPiece.HasMoved = true;
            if (repoPiece.Type == TypePiece.Pawn)
            {
                if (Math.Abs(to.Rank - from.Rank) == 2)
                    repoPiece.LastDoubleStepTurn = _repo.TurnNumber;

                if (to.Rank == 8 || to.Rank == 1)
                {
                    var promoType = ParsePromotionType(req.PromoteTo) ?? TypePiece.Queen;
                    repoPiece.Type = promoType;
                }
            }


            _repo.CurrentTurn = OppositeColor(_repo.CurrentTurn);
            _repo.TurnNumber++;


            var opponent = _repo.CurrentTurn;
            bool opponentHasLegal = AnyLegalMoveForColor(opponent);
            var opponentKing = _repo.GetAll().FirstOrDefault(p => p.Type == TypePiece.King && p.Color == opponent);
            bool opponentInCheck = opponentKing != null && IsSquareAttacked(_repo.GetAll().ToList(), opponentKing.Pos, OppositeColor(opponent));

            var stateDto = BuildStateDto();
            var (whitePts, blackPts) = ComputePoints(_repo.GetAll());
            stateDto.WhitePoints = whitePts;
            stateDto.BlackPoints = blackPts;

            if (!opponentHasLegal)
            {
                stateDto.GameOver = true;
                if (opponentInCheck)
                {
                    stateDto.Winner = piece.Color.ToString();
                    if (piece.Color == Color.White) stateDto.WhitePoints += 5; else stateDto.BlackPoints += 5;
                    stateDto.Message = $"Mat. Wygrywa {piece.Color}.";
                }
                else
                {
                    stateDto.Winner = null;
                    stateDto.Message = "Remis (pat).";
                }
            }
            else
            {
                stateDto.GameOver = false;
                stateDto.Winner = null;
                stateDto.Message = null;
            }

            return new MoveResult { Ok = true, State = stateDto };
        }

        private MoveResult Fail(string message) => new MoveResult { Ok = false, ErrorMessage = message, State = null };

        private bool TryParseColor(string? s, out Color color)
        {
            color = Color.White;
            if (string.IsNullOrWhiteSpace(s)) return false;
            if (Enum.TryParse<Color>(s, true, out var c)) { color = c; return true; }
            return false;
        }

        private Color OppositeColor(Color c) => c == Color.White ? Color.Black : Color.White;

        private List<Piece> ClonePieces(IEnumerable<Piece> pieces)
        {
            return pieces.Select(p => new Piece
            {
                Id = p.Id,
                Type = p.Type,
                Color = p.Color,
                Pos = new Position(p.Pos.File, p.Pos.Rank),
                HasMoved = p.HasMoved,
                LastDoubleStepTurn = p.LastDoubleStepTurn
            }).ToList();
        }

        private TypePiece? ParsePromotionType(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            if (Enum.TryParse<TypePiece>(s, true, out var t))
            {
                if (t == TypePiece.King || t == TypePiece.Pawn) return null;
                return t;
            }

            return s.ToLower() switch
            {
                "q" or "queen" => TypePiece.Queen,
                "r" or "rook" => TypePiece.Rook,
                "b" or "bishop" => TypePiece.Bishop,
                "n" or "knight" => TypePiece.Knight,
                _ => null
            };
        }

        private TypePiece PieceAtPositionType(Piece p, IEnumerable<Piece> all) => p.Type;


        private IEnumerable<Position> GeneratePseudoLegalMoves(Piece piece, IEnumerable<Piece> allPieces)
        {
            var occ = allPieces.ToDictionary(p => p.Pos, p => p);
            var res = new List<Position>();
            var f = piece.Pos.File;
            var r = piece.Pos.Rank;

            switch (piece.Type)
            {
                case TypePiece.Pawn:
                    int dir = piece.Color == Color.White ? 1 : -1;

                    var one = new Position(f, r + dir);
                    if (one.IsValid() && !occ.ContainsKey(one)) res.Add(one);
 
                    var two = new Position(f, r + 2 * dir);
                    var startRank = piece.Color == Color.White ? 2 : 7;
                    if (!piece.HasMoved && two.IsValid() && !occ.ContainsKey(two) && !occ.ContainsKey(one) && r == startRank) res.Add(two);

                    var capLeft = new Position(f - 1, r + dir);
                    var capRight = new Position(f + 1, r + dir);
                    if (capLeft.IsValid())
                    {
                        if (occ.TryGetValue(capLeft, out var pleft) && pleft.Color != piece.Color) res.Add(capLeft);

                        var epPawnLeft = allPieces.FirstOrDefault(p => p.Type == TypePiece.Pawn && p.Color != piece.Color && p.Pos.Equals(new Position(f - 1, r)) && p.LastDoubleStepTurn == _repo.TurnNumber - 1);
                        if (epPawnLeft != null && capLeft.IsValid() && !occ.ContainsKey(capLeft)) res.Add(capLeft);
                    }
                    if (capRight.IsValid())
                    {
                        if (occ.TryGetValue(capRight, out var pright) && pright.Color != piece.Color) res.Add(capRight);
                        var epPawnRight = allPieces.FirstOrDefault(p => p.Type == TypePiece.Pawn && p.Color != piece.Color && p.Pos.Equals(new Position(f + 1, r)) && p.LastDoubleStepTurn == _repo.TurnNumber - 1);
                        if (epPawnRight != null && capRight.IsValid() && !occ.ContainsKey(capRight)) res.Add(capRight);
                    }
                    break;

                case TypePiece.Knight:
                    var knightOffsets = new (int df, int dr)[] { (1, 2), (2, 1), (2, -1), (1, -2), (-1, -2), (-2, -1), (-2, 1), (-1, 2) };
                    foreach (var (df, dr) in knightOffsets)
                    {
                        var np = new Position(f + df, r + dr);
                        if (!np.IsValid()) continue;
                        if (occ.TryGetValue(np, out var pAt) && pAt.Color == piece.Color) continue;
                        res.Add(np);
                    }
                    break;

                case TypePiece.Bishop:
                    res.AddRange(GenerateSliding(piece, allPieces, new (int df, int dr)[] { (1, 1), (1, -1), (-1, 1), (-1, -1) }));
                    break;

                case TypePiece.Rook:
                    res.AddRange(GenerateSliding(piece, allPieces, new (int df, int dr)[] { (1, 0), (-1, 0), (0, 1), (0, -1) }));
                    break;

                case TypePiece.Queen:
                    res.AddRange(GenerateSliding(piece, allPieces, new (int df, int dr)[] { (1, 1), (1, -1), (-1, 1), (-1, -1), (1, 0), (-1, 0), (0, 1), (0, -1) }));
                    break;

                case TypePiece.King:
                    for (int df = -1; df <= 1; df++)
                        for (int dr = -1; dr <= 1; dr++)
                        {
                            if (df == 0 && dr == 0) continue;
                            var np = new Position(f + df, r + dr);
                            if (!np.IsValid()) continue;
                            var occp = allPieces.FirstOrDefault(p => p.Pos.Equals(np));
                            if (occp != null && occp.Color == piece.Color) continue;
                            res.Add(np);
                        }

                    if (!piece.HasMoved)
                    {

                        var rookH = allPieces.FirstOrDefault(p => p.Type == TypePiece.Rook && p.Color == piece.Color && p.Pos.Equals(new Position(8, r)));
                        if (rookH != null && !rookH.HasMoved)
                        {

                            var between = new Position[] { new Position(6, r), new Position(7, r) };
                            if (between.All(b => !allPieces.Any(p => p.Pos.Equals(b)))) res.Add(new Position(7, r));
                        }

                        var rookA = allPieces.FirstOrDefault(p => p.Type == TypePiece.Rook && p.Color == piece.Color && p.Pos.Equals(new Position(1, r)));
                        if (rookA != null && !rookA.HasMoved)
                        {
                            var between = new Position[] { new Position(2, r), new Position(3, r), new Position(4, r) };
                            if (between.All(b => !allPieces.Any(p => p.Pos.Equals(b)))) res.Add(new Position(3, r));
                        }
                    }
                    break;
            }
            return res.Distinct().ToList();
        }

        private IEnumerable<Position> GenerateSliding(Piece piece, IEnumerable<Piece> allPieces, (int df, int dr)[] dirs)
        {
            var res = new List<Position>();
            var occ = allPieces.ToDictionary(p => p.Pos, p => p);
            foreach (var (df, dr) in dirs)
            {
                int cf = piece.Pos.File + df;
                int cr = piece.Pos.Rank + dr;
                while (new Position(cf, cr).IsValid())
                {
                    var np = new Position(cf, cr);
                    if (occ.TryGetValue(np, out var pAt))
                    {
                        if (pAt.Color != piece.Color) res.Add(np);
                        break; 
                    }
                    res.Add(np);
                    cf += df; cr += dr;
                }
            }
            return res;
        }

        private bool IsSquareAttacked(IEnumerable<Piece> statePieces, Position square, Color byColor)
        {
            var pieces = statePieces.ToList();
            foreach (var p in pieces.Where(x => x.Color == byColor))
            {
                switch (p.Type)
                {
                    case TypePiece.Pawn:
                        int dir = p.Color == Color.White ? 1 : -1;
                        var left = new Position(p.Pos.File - 1, p.Pos.Rank + dir);
                        var right = new Position(p.Pos.File + 1, p.Pos.Rank + dir);
                        if (left.IsValid() && left.Equals(square)) return true;
                        if (right.IsValid() && right.Equals(square)) return true;
                        break;

                    case TypePiece.Knight:
                        var knightOffsets = new (int df, int dr)[] { (1, 2), (2, 1), (2, -1), (1, -2), (-1, -2), (-2, -1), (-2, 1), (-1, 2) };
                        foreach (var (df, dr) in knightOffsets)
                        {
                            var np = new Position(p.Pos.File + df, p.Pos.Rank + dr);
                            if (np.IsValid() && np.Equals(square)) return true;
                        }
                        break;

                    case TypePiece.Bishop:
                        if (IsAttackedSliding(p, square, pieces, new (int df, int dr)[] { (1, 1), (1, -1), (-1, 1), (-1, -1) })) return true;
                        break;

                    case TypePiece.Rook:
                        if (IsAttackedSliding(p, square, pieces, new (int df, int dr)[] { (1, 0), (-1, 0), (0, 1), (0, -1) })) return true;
                        break;

                    case TypePiece.Queen:
                        if (IsAttackedSliding(p, square, pieces, new (int df, int dr)[] { (1, 1), (1, -1), (-1, 1), (-1, -1), (1, 0), (-1, 0), (0, 1), (0, -1) })) return true;
                        break;

                    case TypePiece.King:
                        if (Math.Max(Math.Abs(p.Pos.File - square.File), Math.Abs(p.Pos.Rank - square.Rank)) == 1) return true;
                        break;
                }
            }
            return false;
        }

        private bool IsAttackedSliding(Piece attacker, Position target, List<Piece> pieces, (int df, int dr)[] dirs)
        {
            foreach (var (df, dr) in dirs)
            {
                int cf = attacker.Pos.File + df;
                int cr = attacker.Pos.Rank + dr;
                while (new Position(cf, cr).IsValid())
                {
                    var pos = new Position(cf, cr);
                    if (pos.Equals(target)) return true;
                    var blocker = pieces.FirstOrDefault(p => p.Pos.Equals(pos));
                    if (blocker != null) break;
                    cf += df; cr += dr;
                }
            }
            return false;
        }

        private bool AnyLegalMoveForColor(Color color)
        {
            var allPieces = _repo.GetAll().ToList();
            var piecesOfColor = allPieces.Where(p => p.Color == color).ToList();

            foreach (var piece in piecesOfColor)
            {
                var pseudo = GeneratePseudoLegalMoves(piece, allPieces);
                foreach (var to in pseudo)
                {

                    var snapshot = ClonePieces(allPieces);
                    var moving = snapshot.First(p => p.Id == piece.Id);
                    var from = new Position(moving.Pos.File, moving.Pos.Rank);


                    bool isEnPassant = false;
                    Piece? epCaptured = null;
                    if (moving.Type == TypePiece.Pawn && snapshot.All(p => !p.Pos.Equals(to)) && from.File != to.File)
                    {

                        epCaptured = snapshot.FirstOrDefault(p => p.Type == TypePiece.Pawn && p.Color != moving.Color && p.Pos.File == to.File && p.Pos.Rank == from.Rank && p.LastDoubleStepTurn == _repo.TurnNumber - 1);
                        if (epCaptured != null) { isEnPassant = true; snapshot.Remove(epCaptured); }
                    }
                    else
                    {
                        var captured = snapshot.FirstOrDefault(p => p.Pos.Equals(to));
                        if (captured != null) snapshot.Remove(captured);
                    }

                    if (moving.Type == TypePiece.King && Math.Abs(to.File - from.File) == 2)
                    {
                        if (to.File == 7)
                        {
                            var rook = snapshot.FirstOrDefault(p => p.Type == TypePiece.Rook && p.Color == moving.Color && p.Pos.Equals(new Position(8, from.Rank)));
                            if (rook != null) rook.Pos = new Position(6, from.Rank);
                        }
                        else if (to.File == 3)
                        {
                            var rook = snapshot.FirstOrDefault(p => p.Type == TypePiece.Rook && p.Color == moving.Color && p.Pos.Equals(new Position(1, from.Rank)));
                            if (rook != null) rook.Pos = new Position(4, from.Rank);
                        }
                    }

                    moving.Pos = new Position(to.File, to.Rank);
                    moving.HasMoved = true;
                    if (moving.Type == TypePiece.Pawn && (to.Rank == 1 || to.Rank == 8))
                        moving.Type = TypePiece.Queen; 

                    var ownKing = snapshot.FirstOrDefault(p => p.Type == TypePiece.King && p.Color == color);
                    if (ownKing == null) continue;

                    if (!IsSquareAttacked(snapshot, ownKing.Pos, OppositeColor(color)))
                        return true; 
                }
            }
            return false;
        }

        private bool CanCastleInRealState(Piece king, Position from, Position to, List<Piece> allPieces)
        {
            if (king.HasMoved) return false;
            int rank = from.Rank;
            if (from.Rank != to.Rank) return false;
            if (Math.Abs(to.File - from.File) != 2) return false;

            if (to.File == 7)
            {
                var requiredEmpty = new Position[] { new Position(6, rank), new Position(7, rank) };
                if (requiredEmpty.Any(p => allPieces.Any(q => q.Pos.Equals(p)))) return false;

                var rook = allPieces.FirstOrDefault(p => p.Type == TypePiece.Rook && p.Color == king.Color && p.Pos.Equals(new Position(8, rank)));
                if (rook == null || rook.HasMoved) return false;

                var checks = new Position[] { new Position(5, rank), new Position(6, rank), new Position(7, rank) };
                foreach (var pos in checks)
                    if (IsSquareAttacked(allPieces, pos, OppositeColor(king.Color))) return false;

                return true;
            }
            else if (to.File == 3)
            {
                var requiredEmpty = new Position[] { new Position(2, rank), new Position(3, rank), new Position(4, rank) };
                if (requiredEmpty.Any(p => allPieces.Any(q => q.Pos.Equals(p)))) return false;

                var rook = allPieces.FirstOrDefault(p => p.Type == TypePiece.Rook && p.Color == king.Color && p.Pos.Equals(new Position(1, rank)));
                if (rook == null || rook.HasMoved) return false;

                var checks = new Position[] { new Position(5, rank), new Position(4, rank), new Position(3, rank) };
                foreach (var pos in checks)
                    if (IsSquareAttacked(allPieces, pos, OppositeColor(king.Color))) return false;

                return true;
            }
            return false;
        }

        private StateDto BuildStateDto()
        {
            var dto = new StateDto
            {
                CurrentTurn = _repo.CurrentTurn.ToString(),
                Pieces = _repo.GetAll().Select(p => new
                {
                    id = p.Id,
                    type = p.Type.ToString(),
                    color = p.Color.ToString(),
                    file = p.Pos.File,
                    rank = p.Pos.Rank,
                    hasMoved = p.HasMoved
                }).Cast<object>().ToList()
            };
            return dto;
        }

        private (int whitePts, int blackPts) ComputePoints(IEnumerable<Piece> pieces)
        {
            int wp = 0, bp = 0;
            foreach (var p in pieces)
            {
                int val = p.Type switch
                {
                    TypePiece.Pawn => 1,
                    TypePiece.Knight => 3,
                    TypePiece.Bishop => 3,
                    TypePiece.Rook => 5,
                    TypePiece.Queen => 9,
                    TypePiece.King => 0,
                    _ => 0
                };
                if (p.Color == Color.White) wp += val; else bp += val;
            }
            return (wp, bp);
        }
    }
}