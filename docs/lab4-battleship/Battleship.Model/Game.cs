using System;

namespace Battleship.Model;

public class Game
{
    private readonly bool _goesFirst;
    private Coord? _pending; // мой выстрел, на который ещё нет ответа

    public Game(bool goesFirst)
    {
        _goesFirst = goesFirst;
    }

    public Board MyBoard { get; } = new();

    public Board EnemyBoard { get; } = new();

    public GameState State { get; private set; } = GameState.Placing;

    public bool MeReady { get; private set; }
    public bool EnemyReady { get; private set; }

    public bool IsWinner { get; private set; }

    public int EnemyShipsSunk { get; private set; }

    public bool AwaitingResult => _pending != null;

    
    public event Action? Changed;

    public event Action<bool, Coord, ShotResult>? ShotResolved;

    //расстановка 

    public void PlaceShip(int x, int y, int length, ShipDirection direction)
    {
        EnsurePlacing();
        MyBoard.Place(x, y, length, direction);
        Changed?.Invoke();
    }

    public void RemoveLastShip()
    {
        EnsurePlacing();
        MyBoard.RemoveLast();
        Changed?.Invoke();
    }

    public void PlaceFleetRandomly(Random rng)
    {
        EnsurePlacing();
        MyBoard.PlaceRandomly(rng);
        Changed?.Invoke();
    }

    private void EnsurePlacing()
    {
        if (State != GameState.Placing || MeReady)
            throw new RuleException("Расстановка уже закончена");
    }

        public void Ready()
    {
        if (State != GameState.Placing) throw new RuleException("Игра уже идёт");
        if (MeReady) return;
        if (!MyBoard.FleetComplete)
            throw new RuleException($"Сначала расставьте все корабли (осталось: {MyBoard.RemainingFleet.Count})");

        MeReady = true;
        TryStart();
        Changed?.Invoke();
    }

    public void OpponentReady()
    {
        EnemyReady = true;
        TryStart();
        Changed?.Invoke();
    }

    private void TryStart()
    {
        if (State == GameState.Placing && MeReady && EnemyReady)
            State = _goesFirst ? GameState.MyTurn : GameState.EnemyTurn;
    }

    //мой выстрел 

    public void Fire(int x, int y)
    {
        switch (State)
        {
            case GameState.Placing:
                throw new RuleException("Игра ещё не началась: расставьте корабли и дождитесь соперника");
            case GameState.Over:
                throw new RuleException("Игра окончена");
            case GameState.EnemyTurn:
                throw new RuleException("Сейчас ход соперника");
        }

        if (_pending != null) throw new RuleException("Дождитесь ответа на предыдущий выстрел");
        if (!Board.InBounds(x, y)) throw new RuleException("Выстрел за пределы поля");
        if (EnemyBoard[x, y] != Cell.Empty) throw new RuleException("Вы уже стреляли в эту клетку");

        _pending = new Coord(x, y);
        Changed?.Invoke();
    }

    public void ApplyResult(ShotResult result)
    {
        if (_pending == null) throw new RuleException("Пришёл ответ на выстрел, которого не было");

        Coord shot = _pending.Value;
        _pending = null;
        EnemyBoard.RecordShot(shot.X, shot.Y, result);

        if (result == ShotResult.Sunk) EnemyShipsSunk++;

        if (EnemyShipsSunk >= Board.Fleet.Count)
        {
            State = GameState.Over;
            IsWinner = true;
        }
        else if (result == ShotResult.Miss)
        {
            State = GameState.EnemyTurn; // промах: ход переходит к сопернику
        }
        // «ранил» и «убил»: ход остаётся у меня

        ShotResolved?.Invoke(true, shot, result);
        Changed?.Invoke();
    }

    //выстрел соперника 

    public ShotResult ReceiveShot(int x, int y)
    {
        switch (State)
        {
            case GameState.Placing:
                throw new RuleException("Соперник выстрелил до начала игры");
            case GameState.Over:
                throw new RuleException("Игра окончена");
            case GameState.MyTurn:
                throw new RuleException("Соперник стреляет не в свою очередь");
        }

        ShotResult result = MyBoard.Receive(x, y); // повторный выстрел и выход за поле отклонит поле

        if (result == ShotResult.Miss)
        {
            State = GameState.MyTurn; // соперник промахнулся: ход мой
        }
        else if (MyBoard.AllSunk)
        {
            State = GameState.Over;
            IsWinner = false;
        }

        ShotResolved?.Invoke(false, new Coord(x, y), result);
        Changed?.Invoke();
        return result;
    }
}
