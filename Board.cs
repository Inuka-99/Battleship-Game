using System;
using System.Collections.Generic;
using System.Text;

namespace BattleshipPhase1
{
    public class Board
    {
        // Visible board state for rendering: '.' unknown, 'O' miss, 'X' hit
        private readonly char[,] _view;
        // Hidden occupancy: -1 none; otherwise index into _ships list
        private readonly int[,] _shipIndex;

        public const int Size = 10;

        private readonly Random _rng = new Random();
        private readonly List<Ship> _ships = new List<Ship>();

        public IReadOnlyList<Ship> Ships => _ships;

        public Board()
        {
            _view = new char[Size, Size];
            _shipIndex = new int[Size, Size];
            Clear();
        }

        public void Clear()
        {
            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    _view[r, c] = '.';
                    _shipIndex[r, c] = -1;
                }
            }
            _ships.Clear();
        }

        public void SetupStandardFleet()
        {
            // Classic lengths: 5, 4, 3, 3, 2
            var fleet = new (string name, int len)[]
            {
                ("Carrier",5), ("Battleship",4), ("Cruiser",3), ("Submarine",3), ("Destroyer",2)
            };

            foreach (var (name, len) in fleet)
                _ships.Add(new Ship(name, len));

            // Randomly place, validating (no overlap, in bounds)
            for (int i = 0; i < _ships.Count; i++)
                RandomPlaceShip(_ships[i]);
        }

        private void RandomPlaceShip(Ship ship)
        {
            bool placed = false;
            // Use do-while to satisfy rubric requirement
            do
            {
                bool horizontal = _rng.Next(2) == 0;
                int row = _rng.Next(Size);
                int col = _rng.Next(Size);

                if (CanPlace(ship.Length, row, col, horizontal))
                {
                    ship.Place(row, col, horizontal);
                    int index = _ships.IndexOf(ship);
                    for (int k = 0; k < ship.Length; k++)
                    {
                        int r = horizontal ? row : row + k;
                        int c = horizontal ? col + k : col;
                        _shipIndex[r, c] = index;
                    }
                    placed = true;
                }
            } while (!placed);
        }

        private bool CanPlace(int length, int row, int col, bool horizontal)
        {
            if (horizontal)
            {
                if (col + length > Size) return false;
                for (int i = 0; i < length; i++)
                    if (_shipIndex[row, col + i] != -1) return false;
            }
            else
            {
                if (row + length > Size) return false;
                for (int i = 0; i < length; i++)
                    if (_shipIndex[row + i, col] != -1) return false;
            }
            return true;
        }

        public (bool valid, bool alreadyTried, bool hit, Ship ship) FireAt(int row, int col)
        {
            if (row < 0 || row >= Size || col < 0 || col >= Size)
                return (false, false, false, null);

            if (_view[row, col] == 'X' || _view[row, col] == 'O')
                return (true, true, false, null);

            int idx = _shipIndex[row, col];
            if (idx >= 0)
            {
                _view[row, col] = 'X';
                var ship = _ships[idx];
                ship.RegisterHit(row, col);
                return (true, false, true, ship);
            }
            else
            {
                _view[row, col] = 'O';
                return (true, false, false, null);
            }
        }

        // Sonar: count number of ship-occupied cells in a 3x3 around (row,col)
        public int SonarPing(int row, int col)
        {
            int count = 0;
            for (int r = Math.Max(0, row - 1); r <= Math.Min(Size - 1, row + 1); r++)
            {
                for (int c = Math.Max(0, col - 1); c <= Math.Min(Size - 1, col + 1); c++)
                {
                    if (_shipIndex[r, c] >= 0) count++;
                }
            }
            return count;
        }

        public bool AllSunk()
        {
            foreach (var s in _ships)
                if (!s.IsSunk()) return false;
            return true;
        }

        public string Render(bool reveal = false)
        {
            var sb = new StringBuilder();

            // Header
            sb.Append("    ");
            for (int c = 1; c <= Size; c++)
                sb.Append(c.ToString().PadLeft(2)).Append(' ');
            sb.AppendLine();

            for (int r = 0; r < Size; r++)
            {
                char rowLetter = (char)('A' + r);
                sb.Append(" ").Append(rowLetter).Append("  ");

                for (int c = 0; c < Size; c++)
                {
                    char ch = _view[r, c];
                    if (reveal && _shipIndex[r, c] >= 0 && ch == '.')
                        ch = 'S'; // reveal ships for debug/new game screen if needed

                    sb.Append(ch).Append("  ");
                }
                sb.AppendLine();
            }
            return sb.ToString();
        }
    }
}