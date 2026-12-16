using System;

namespace Battleship.Model;

public abstract class Player
{
    protected Player(string name)
    {
        Name = name;
    }

    public string Name { get; protected set; }

    public event Action<Coord>? ShotFired;
    public event Action<ShotResult>? ShotAnswered;
    public event Action? BecameReady;

    public abstract void ReceiveShot(Coord shot);

    public abstract void ReceiveAnswer(ShotResult result);

    public abstract void OpponentReady();

    public virtual void Begin() { }

    public virtual void Stop() { }

    protected void RaiseShotFired(Coord shot) => ShotFired?.Invoke(shot);

    protected void RaiseShotAnswered(ShotResult result) => ShotAnswered?.Invoke(result);

    protected void RaiseBecameReady() => BecameReady?.Invoke();
}
