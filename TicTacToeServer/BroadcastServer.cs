using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace TicTacToeServer
{
    public class BroadcastServer
    {
        private UdpClient _udpClient;
        private Thread _broadcastThread;
        private bool _isRunning;
        private int _port;
        private GameServer _gameServer;

        public BroadcastServer(GameServer gameServer, int port = 8889)
        {
            _gameServer = gameServer;
            _port = port;
        }

        public void Start()
        {
            try
            {
                _isRunning = true;
                _udpClient = new UdpClient();
                _udpClient.EnableBroadcast = true;

                _broadcastThread = new Thread(BroadcastLoop);
                _broadcastThread.IsBackground = true;
                _broadcastThread.Start();

                Console.WriteLine("Broadcast сервер запущен на порту " + _port);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка запуска broadcast: " + ex.Message);
            }
        }

        private void BroadcastLoop()
        {
            try
            {
                while (_isRunning)
                {
                    int clientsCount = _gameServer.GetConnectedClientsCount();
                    int roomsCount = _gameServer.GetActiveRoomsCount();

                    string serverInfo = "TICTACTOE_SERVER|" + GetLocalIP() + "|8888|" + roomsCount + "|" + clientsCount;
                    byte[] data = Encoding.UTF8.GetBytes(serverInfo);

                    _udpClient.Send(data, data.Length, new IPEndPoint(IPAddress.Broadcast, _port));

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
            if (_udpClient != null) _udpClient.Close();
        }

        private string GetLocalIP()
        {
            try
            {
                var host = Dns.GetHostEntry(Dns.GetHostName());
                foreach (var ip in host.AddressList)
                {
                    if (ip.AddressFamily == AddressFamily.InterNetwork)
                    {
                        return ip.ToString();
                    }
                }
            }
            catch { }
            return "127.0.0.1";
        }
    }
}