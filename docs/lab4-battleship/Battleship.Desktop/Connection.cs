using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Battleship.Desktop;

public class Connection
{
    private readonly TcpClient _tcp;
    private readonly NetworkStream _stream;
    private readonly StreamReader _reader;
    private readonly Action<Action> _post;
    private readonly BlockingCollection<string> _outgoing = new();
    private int _lostRaised;
    private volatile bool _closedByUser;

    public event Action<NetMessage>? MessageReceived;
    public event Action<string>? Disconnected;

    private Connection(TcpClient tcp, Action<Action> post)
    {
        _tcp = tcp;
        _post = post;
        _tcp.NoDelay = true;
        _tcp.SendTimeout = 5000;
        _stream = tcp.GetStream();
        _reader = new StreamReader(_stream, new UTF8Encoding(false));
    }

    public static async Task<Connection> HostAsync(int port, Action<Action> post, CancellationToken cancel)
    {
        var listener = new TcpListener(IPAddress.Any, port);
        listener.Start(); 
        try
        {
            TcpClient tcp = await listener.AcceptTcpClientAsync(cancel);
            return new Connection(tcp, post);
        }
        finally
        {
            listener.Stop(); 
        }
    }

    
    public static async Task<Connection> ConnectAsync(string host, int port, Action<Action> post)
    {
        var tcp = new TcpClient();
        try
        {
            await tcp.ConnectAsync(host, port).WaitAsync(TimeSpan.FromSeconds(5));
            return new Connection(tcp, post);
        }
        catch
        {
            tcp.Dispose();
            throw;
        }
    }

    public void Start()
    {
        new Thread(ReadLoop) { IsBackground = true }.Start();
        new Thread(WriteLoop) { IsBackground = true }.Start();
    }

    public void Send(NetMessage message)
    {
        try
        {
            _outgoing.Add(message.ToJson() + "\n");
        }
        catch (InvalidOperationException)
        {
            // Уже закрыто.
        }
    }

    private void ReadLoop()
    {
        try
        {
            string? line;
            while ((line = _reader.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                NetMessage message;
                try
                {
                    message = NetMessage.FromJson(line);
                }
                catch (JsonException)
                {
                    continue; 
                }

                _post(() => MessageReceived?.Invoke(message));
            }
        }
        catch (IOException) { }
        catch (SocketException) { }
        catch (ObjectDisposedException) { }

        OnConnectionLost();
    }

    private void WriteLoop()
    {
        try
        {
            foreach (string line in _outgoing.GetConsumingEnumerable())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(line);
                _stream.Write(bytes, 0, bytes.Length);
            }
        }
        catch (IOException) { OnConnectionLost(); }
        catch (SocketException) { OnConnectionLost(); }
        catch (ObjectDisposedException) { OnConnectionLost(); }
    }

    private void OnConnectionLost()
    {
        if (_closedByUser) return;
        if (Interlocked.Exchange(ref _lostRaised, 1) == 1) return;

        CloseSocket();
        _post(() => Disconnected?.Invoke("Соединение с соперником потеряно."));
    }

    public void Close()
    {
        _closedByUser = true;
        _outgoing.CompleteAdding();
        CloseSocket();
    }

    private void CloseSocket()
    {
        try { _tcp.Client.Shutdown(SocketShutdown.Both); } catch (SocketException) { } catch (ObjectDisposedException) { }
        try { _tcp.Close(); } catch (SocketException) { }
    }
}
