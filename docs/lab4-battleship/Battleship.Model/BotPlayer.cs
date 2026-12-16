using System;
using System.Collections.Generic;
using System.Linq;

namespace Battleship.Model;

public class BotPlayer : Player
{
    private readonly Random _rng;
    private readonly Action<Action>? _schedule;
    private readonly List<Coord> _hits = new(); 
    private Coord? _lastShot;
    private bool _thinking;
    private bool _stopped;

    public BotPlayer(string name, bool goesFirst, Action<Action>? schedule = null, Random? rng = null)
        : base(name)
    {
        Game = new Game(goesFirst);
        _schedule = schedule;
        _rng = rng ?? new Random();
    }

    public Game Game { get; }

    public override void Begin()
    {
        Game.PlaceFleetRandomly(_rng);
        Game.Ready();
        RaiseBecameReady();
        TryPlay();
    }

    public override void Stop() => _stopped = true;

    public override void ReceiveShot(Coord shot)
    {
        ShotResult result = Game.ReceiveShot(shot.X, shot.Y);
        RaiseShotAnswered(result); 
        TryPlay();
    }

    public override void ReceiveAnswer(ShotResult result)
    {
        if (_lastShot is Coord shot)
        {
            if (result == ShotResult.Hit) _hits.Add(shot);
            else if (result == ShotResult.Sunk) _hits.Clear(); 
        }

        Game.ApplyResult(result);
        TryPlay();
    }

    public override void OpponentReady()
    {
        Game.OpponentReady();
        TryPlay();
    }

    private void TryPlay()
    {
        if (!CanShoot() || _thinking) return;
        _thinking = true;

        if (_schedule == null) Shoot();
        else _schedule(Shoot);
    }

    private bool CanShoot() =>
        !_stopped && Game.State == GameState.MyTurn && !Game.AwaitingResult;

    private void Shoot()
    {
        _thinking = false;
        if (!CanShoot()) return;

        Coord shot = ChooseShot();
        _lastShot = shot;
        Game.Fire(shot.X, shot.Y);
        RaiseShotFired(shot);
    }

    private Coord ChooseShot()
    {
        Board known = Game.EnemyBoard;

        // Добиваем раненый корабль
        var candidates = new List<Coord>();
        if (_hits.Count == 1)
        {
            Coord h = _hits[0];
            candidates.Add(new Coord(h.X - 1, h.Y));
            candidates.Add(new Coord(h.X + 1, h.Y));
            candidates.Add(new Coord(h.X, h.Y - 1));
            candidates.Add(new Coord(h.X, h.Y + 1));
        }
        else if (_hits.Count >= 2)
        {
            List<Coord> sorted = _hits.OrderBy(c => c.X).ThenBy(c => c.Y).ToList();
            Coord first = sorted[0], last = sorted[sorted.Count - 1];
            if (first.Y == last.Y) // корабль лежит горизонтально
            {
                candidates.Add(new Coord(first.X - 1, first.Y));
                candidates.Add(new Coord(last.X + 1, last.Y));
            }
            else // вертикально
            {
                candidates.Add(new Coord(first.X, first.Y - 1));
                candidates.Add(new Coord(last.X, last.Y + 1));
            }
        }

        candidates = candidates.Where(c => Board.InBounds(c.X, c.Y) && known[c.X, c.Y] == Cell.Empty).ToList();
        if (candidates.Count > 0) return candidates[_rng.Next(candidates.Count)];

        var free = new List<Coord>();
        var preferred = new List<Coord>();
        for (int x = 0; x < Board.Size; x++)
        {
            for (int y = 0; y < Board.Size; y++)
            {
                if (known[x, y] != Cell.Empty) continue;
                var c = new Coord(x, y);
                free.Add(c);
                if ((x + y) % 2 == 0) preferred.Add(c);
            }
        }

        List<Coord> pool = preferred.Count > 0 ? preferred : free;
        return pool[_rng.Next(pool.Count)];
    }
}
