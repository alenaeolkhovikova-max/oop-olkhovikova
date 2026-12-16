namespace Battleship.Model;

public class Match
{
    public Match(Player a, Player b)
    {
        A = a;
        B = b;
        Connect(a, b);
        Connect(b, a);
    }

    public Player A { get; }
    public Player B { get; }

    private static void Connect(Player from, Player to)
    {
        from.ShotFired += to.ReceiveShot;
        from.ShotAnswered += to.ReceiveAnswer;
        from.BecameReady += to.OpponentReady;
    }

    public void Start()
    {
        A.Begin();
        B.Begin();
    }

    public void Stop()
    {
        A.Stop();
        B.Stop();
    }
}
