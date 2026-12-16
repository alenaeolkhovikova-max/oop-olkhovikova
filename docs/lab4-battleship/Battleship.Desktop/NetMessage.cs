using System;
using System.Text.Json;
using Battleship.Model;

namespace Battleship.Desktop;

public static class NetTypes
{
    public const string Hello = "hello";     // имя игрока
    public const string Ready = "ready";     // расставил корабли
    public const string Shot = "shot";       // координаты X, Y
    public const string Result = "result";   // ответ на выстрел: Miss / Hit / Sunk
    public const string Restart = "restart"; // новая партия
    public const string Error = "error";     // нарушение правил
}

public record NetMessage(string Type, string? Name, int X, int Y, string? Result, string? Text)
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public string ToJson() => JsonSerializer.Serialize(this, Options);

    public static NetMessage FromJson(string line) =>
        JsonSerializer.Deserialize<NetMessage>(line, Options)
        ?? throw new JsonException("Пустое сообщение");

    public static NetMessage Hello(string name) => new(NetTypes.Hello, name, 0, 0, null, null);

    public static NetMessage Ready() => new(NetTypes.Ready, null, 0, 0, null, null);

    public static NetMessage Shot(Coord c) => new(NetTypes.Shot, null, c.X, c.Y, null, null);

    public static NetMessage Answer(ShotResult r) => new(NetTypes.Result, null, 0, 0, r.ToString(), null);

    public static NetMessage Restart() => new(NetTypes.Restart, null, 0, 0, null, null);

    public static NetMessage Error(string text) => new(NetTypes.Error, null, 0, 0, null, text);
}
