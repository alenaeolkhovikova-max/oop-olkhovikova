using System;

namespace Battleship.Model;

public class LocalPlayer : Player
{
    public LocalPlayer(string name, Game game) : base(name)
    {
        Game = game;
    }

    public Game Game { get; }

    public void Fire(int x, int y)
    {
        Game.Fire(x, y);                  
        RaiseShotFired(new Coord(x, y));  
    }

    public void Ready()
    {
        Game.Ready();
        RaiseBecameReady();
    }

    public override void ReceiveShot(Coord shot)
    {
        ShotResult result = Game.ReceiveShot(shot.X, shot.Y);
        RaiseShotAnswered(result);
    }

    public override void ReceiveAnswer(ShotResult result) => Game.ApplyResult(result);

    public override void OpponentReady() => Game.OpponentReady();
}
