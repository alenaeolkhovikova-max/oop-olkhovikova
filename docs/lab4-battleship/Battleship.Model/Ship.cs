using System;
using System.Collections.Generic;
using System.Linq;

namespace Battleship.Model;

public class Ship
{
    private readonly HashSet<Coord> _hits = new();

    public Ship(IEnumerable<Coord> cells)
    {
        Cells = cells.ToList();
        if (Cells.Count == 0) throw new ArgumentException("У корабля должна быть хотя бы одна клетка");
    }

    public IReadOnlyList<Coord> Cells { get; }

    public int Length => Cells.Count;

    public int HitCount => _hits.Count;

    public bool IsSunk => _hits.Count == Cells.Count;

    public bool Contains(Coord c) => Cells.Contains(c);

    internal void RegisterHit(Coord c)
    {
        if (!Contains(c)) throw new ArgumentException("Эта клетка не принадлежит кораблю");
        _hits.Add(c);
    }
}
