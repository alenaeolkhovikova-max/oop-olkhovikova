using System;
using Battleship.Model;

namespace Battleship.Desktop;
public class NetworkPlayer : Player
{
    private readonly Connection _connection;
    private readonly string _myName;

    public NetworkPlayer(Connection connection, string myName, string opponentName = "Соперник")
        : base(opponentName)
    {
        _connection = connection;
        _myName = myName;
        _connection.MessageReceived += OnMessage;
    }

    public event Action? Updated;

    public event Action? RestartRequested;

    public event Action<string>? Problem;

    public override void Begin() => _connection.Send(NetMessage.Hello(_myName));

    public override void Stop() => _connection.MessageReceived -= OnMessage;

    public override void ReceiveShot(Coord shot) => _connection.Send(NetMessage.Shot(shot));

    public override void ReceiveAnswer(ShotResult result) => _connection.Send(NetMessage.Answer(result));

    public override void OpponentReady() => _connection.Send(NetMessage.Ready());

    private void OnMessage(NetMessage message)
    {
        try
        {
            switch (message.Type)
            {
                case NetTypes.Hello:
                    string name = (message.Name ?? "").Trim();
                    if (name.Length > 20) name = name.Substring(0, 20);
                    Name = name.Length == 0 ? "Соперник" : name;
                    Updated?.Invoke();
                    break;

                case NetTypes.Ready:
                    RaiseBecameReady();
                    break;

                case NetTypes.Shot:
                    RaiseShotFired(new Coord(message.X, message.Y));
                    break;

                case NetTypes.Result:
                    if (Enum.TryParse(message.Result, out ShotResult result) && Enum.IsDefined(result))
                        RaiseShotAnswered(result);
                    else
                        throw new RuleException("Непонятный ответ на выстрел");
                    break;

                case NetTypes.Restart:
                    RestartRequested?.Invoke();
                    break;

                case NetTypes.Error:
                    Problem?.Invoke("Соперник сообщает: " + message.Text);
                    break;
            }
        }
        catch (RuleException ex)
        {

            _connection.Send(NetMessage.Error(ex.Message));
            Problem?.Invoke(ex.Message);
        }
    }
}
