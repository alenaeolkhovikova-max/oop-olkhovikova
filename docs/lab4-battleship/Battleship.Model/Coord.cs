namespace Battleship.Model;

public readonly record struct Coord(int X, int Y)
{
    public override string ToString() => $"{"ABCDEFGHIJ"[X]}{Y + 1}";
}
