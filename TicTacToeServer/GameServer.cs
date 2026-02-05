using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using TicTacToeWPF;

namespace TicTacToeServer
{
    public class GameServer
    {
        private TcpListener _listener;
        private UdpClient _udpBroadcaster;
        private readonly List<ClientHandler> _clients = new List<ClientHandler>();
        private readonly List<GameRoom> _gameRooms = new List<GameRoom>();
        private readonly object _lock = new object();
        private bool _isRunning;
        private Thread _listenerThread;
        private Thread _broadcastThread;
        private readonly int _port;
        private bool _enableBroadcast = true;

        public GameServer(int port = 8888)
        {
            _port = port;
        }

        public void Start()
        {
            try
            {
                _listener = new TcpListener(IPAddress.Any, _port);
                _listener.Start();
                _isRunning = true;

                _udpBroadcaster = new UdpClient();
                _udpBroadcaster.EnableBroadcast = true;

                _broadcastThread = new Thread(BroadcastServerInfo);
                _broadcastThread.IsBackground = true;
                _broadcastThread.Start();

                Console.WriteLine("Сервер запущен на порту " + _port);
                Console.WriteLine("IP адрес: " + GetLocalIPAddress());
                Console.WriteLine("Ожидание подключений...");

                _listenerThread = new Thread(ListenForClients);
                _listenerThread.Start();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка запуска сервера: " + ex.Message);
            }
        }

        private string GetLocalIPAddress()
        {
            var host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (var ip in host.AddressList)
            {
                if (ip.AddressFamily == AddressFamily.InterNetwork)
                {
                    return ip.ToString();
                }
            }
            return "127.0.0.1";
        }

        private void ListenForClients()
        {
            try
            {
                while (_isRunning)
                {
                    var client = _listener.AcceptTcpClient();
                    var clientHandler = new ClientHandler(client, this);

                    lock (_lock)
                    {
                        _clients.Add(clientHandler);
                    }

                    Thread clientThread = new Thread(clientHandler.HandleClient);
                    clientThread.Start();

                    Console.WriteLine("Новый клиент подключен. Всего клиентов: " + _clients.Count);
                }
            }
            catch (Exception ex)
            {
                if (_isRunning)
                    Console.WriteLine("Ошибка в потоке прослушивания: " + ex.Message);
            }
        }

        private void BroadcastServerInfo()
        {
            try
            {
                while (_isRunning && _enableBroadcast)
                {
                    lock (_lock)
                    {
                        string serverInfo = "TICTACTOE_SERVER|" + GetLocalIPAddress() + "|" + _port + "|" + _gameRooms.Count + "|" + _clients.Count;
                        byte[] data = Encoding.UTF8.GetBytes(serverInfo);

                        _udpBroadcaster.Send(data, data.Length, new IPEndPoint(IPAddress.Broadcast, 8889));
                    }

                    Thread.Sleep(2000);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка broadcast: " + ex.Message);
            }
        }

        public void Stop()
        {
            _isRunning = false;
            _enableBroadcast = false;

            try
            {
                _listener?.Stop();
                _udpBroadcaster?.Close();

                lock (_lock)
                {
                    foreach (var client in _clients.ToList())
                    {
                        client.Disconnect();
                    }
                    _clients.Clear();
                    _gameRooms.Clear();
                }

                Console.WriteLine("Сервер остановлен");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка при остановке сервера: " + ex.Message);
            }
        }

        public GameRoom CreateGameRoom(ClientHandler player1, GameMode gameMode = GameMode.Classic3x3)
        {
            lock (_lock)
            {
                var room = new GameRoom(player1, this, gameMode);
                _gameRooms.Add(room);
                Console.WriteLine("Создана игровая комната " + room.RoomId + " (Режим: " + gameMode + ")");
                return room;
            }
        }

        public void RemoveGameRoom(GameRoom room)
        {
            lock (_lock)
            {
                _gameRooms.Remove(room);
                Console.WriteLine("Комната " + room.RoomId + " удалена");
            }
        }

        public GameRoom FindAvailableRoom()
        {
            lock (_lock)
            {
                foreach (var room in _gameRooms)
                {
                    if (!room.IsFull && room.IsWaiting)
                        return room;
                }
                return null;
            }
        }

        public void RemoveClient(ClientHandler client)
        {
            lock (_lock)
            {
                _clients.Remove(client);
                Console.WriteLine("Клиент удален. Всего клиентов: " + _clients.Count);
            }
        }

        public List<string> GetActiveRoomsInfo()
        {
            lock (_lock)
            {
                var info = new List<string>();
                foreach (var room in _gameRooms)
                {
                    info.Add(room.GetRoomInfo());
                }
                return info;
            }
        }

        public int GetConnectedClientsCount()
        {
            lock (_lock)
            {
                return _clients.Count;
            }
        }

        public int GetActiveRoomsCount()
        {
            lock (_lock)
            {
                return _gameRooms.Count;
            }
        }
    }
}