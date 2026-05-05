using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChessSimulator.Domain.Models
{
    public class Position : IEquatable<Position>
    {
        public int File { get; set; } 
        public int Rank { get; set; } 

        public Position() { }
        public Position(int file, int rank) { File = file; Rank = rank; }

        public bool IsValid() => File >= 1 && File <= 8 && Rank >= 1 && Rank <= 8;

        public override bool Equals(object? obj) => Equals(obj as Position);
        public bool Equals(Position? other)
        {
            if (ReferenceEquals(this, other)) return true;
            if (other is null) return false;
            return File == other.File && Rank == other.Rank;
        }
        public override int GetHashCode() => HashCode.Combine(File, Rank);

        public static bool operator ==(Position? a, Position? b) => Equals(a, b);
        public static bool operator !=(Position? a, Position? b) => !Equals(a, b);

        public override string ToString() => $"{(char)('a' + File - 1)}{Rank}";
    }
}
