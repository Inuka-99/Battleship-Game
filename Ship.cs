using System;
using System.Collections.Generic;
using System.Drawing;

namespace BattleshipPhase1
{
    public class Ship
    {
        public int Length { get; private set; }
        public string Name { get; private set; }

        // Cells occupied by this ship and the set of cells that have been hit
        public List<Point> Cells { get; } = new List<Point>();
        private HashSet<Point> _hits = new HashSet<Point>();

        public bool IsHorizontal { get; private set; }

        public Ship(string name, int length)
        {
            Name = name;
            Length = length;
        }

        public void Place(int row, int col, bool isHorizontal)
        {
            IsHorizontal = isHorizontal;
            Cells.Clear();
            for (int i = 0; i < Length; i++)
            {
                int r = isHorizontal ? row : row + i;
                int c = isHorizontal ? col + i : col;
                Cells.Add(new Point(c, r)); // store as (x=col, y=row)
            }
        }

        public bool RegisterHit(int row, int col)
        {
            var p = new Point(col, row);
            if (Cells.Contains(p))
            {
                _hits.Add(p);
                return true;
            }
            return false;
        }

        public bool IsSunk() => _hits.Count >= Length;
        public int Hits => _hits.Count;
    }
}