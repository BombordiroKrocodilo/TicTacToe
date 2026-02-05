using System;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using TicTacToeWPF;

namespace TicTacToeServer
{
    public class ClientHandler
    {
        private readonly TcpClient _client;
        private NetworkStream _stream;
        private readonly GameServer _server;
        private GameRoom _currentRoom;
        private char _playerSymbol = ' ';
        private bool _isConnected;

        public string ClientId { get; }
        public bool IsConnected => _isConnected && _client != null && _client.Connected;
        public string PlayerName { get; private set; }

        public ClientHandler(TcpClient client, GameServer server)
        {
            _client = client;
            _server = server;
            ClientId = Guid.NewGuid().ToString().Substring(0, 8);
            PlayerName = "Игрок_" + ClientId;
            _isConnected = true;
        }

        public void HandleClient()
        {
            try
            {
                _stream = _client.GetStream();
                byte[] buffer = new byte[4096];

                Console.WriteLine("Клиент подключен: " + ClientId);
                SendMessage("CONNECTED");

                while (IsConnected)
                {
                    int bytesRead = _stream.Read(buffer, 0, buffer.Length);
                    if (bytesRead == 0) break;

                    string message = Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim();

                    string[] messages = message.Split('\n');
                    foreach (string msg in messages)
                    {
                        if (!string.IsNullOrWhiteSpace(msg))
                        {
                            ProcessMessage(msg.Trim());
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка с клиентом " + ClientId + ": " + ex.Message);
            }
            finally
            {
                Disconnect();
            }
        }

        private void ProcessMessage(string message)
        {
            if (string.IsNullOrEmpty(message))
                return;

            if (message.StartsWith("CREATE_ROOM"))
            {
                var parts = message.Split(':');
                if (parts.Length >= 2)
                {
                    int mode = int.Parse(parts[1]);
                    var gameMode = (GameMode)mode;

                    _currentRoom = _server.CreateGameRoom(this, gameMode);
                    _playerSymbol = 'X';
                    SendMessage("ROOM_CREATED:" + (int)gameMode);
                    Console.WriteLine(PlayerName + " создал комнату " + _currentRoom.RoomId + " (Режим: " + gameMode + ")");
                }
            }
            else if (message == "JOIN_ROOM")
            {
                if (_currentRoom == null)
                {
                    GameRoom room = _server.FindAvailableRoom();
                    if (room != null && room.JoinRoom(this))
                    {
                        _currentRoom = room;
                        _playerSymbol = 'O';
                        SendMessage("ROOM_JOINED:" + (int)room.GameMode);
                        Console.WriteLine(PlayerName + " присоединился к комнате " + room.RoomId);
                    }
                    else
                    {
                        SendMessage("NO_ROOMS");
                    }
                }
            }
            else if (message.StartsWith("SET_NAME:"))
            {
                var parts = message.Split(':');
                if (parts.Length >= 2)
                {
                    PlayerName = parts[1];
                }
            }
            else if (_currentRoom != null)
            {
                _currentRoom.ProcessMessage(this, message);
            }
        }

        public void SendMessage(string message)
        {
            try
            {
                if (IsConnected && _stream != null && _stream.CanWrite)
                {
                    byte[] data = Encoding.UTF8.GetBytes(message + "\n");
                    _stream.Write(data, 0, data.Length);
                    _stream.Flush();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка отправки клиенту " + ClientId + ": " + ex.Message);
                _isConnected = false;
            }
        }

        public void Disconnect()
        {
            try
            {
                if (_currentRoom != null)
                {
                    _currentRoom.PlayerDisconnected(this);
                    _currentRoom = null;
                }

                _server.RemoveClient(this);

                if (_stream != null) _stream.Close();
                if (_client != null) _client.Close();

                _isConnected = false;

                Console.WriteLine("Клиент отключен: " + ClientId + " (" + PlayerName + ")");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка при отключении клиента " + ClientId + ": " + ex.Message);
            }
        }

        public char GetPlayerSymbol()
        {
            return _playerSymbol;
        }
    }
}