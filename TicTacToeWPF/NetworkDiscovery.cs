using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace TicTacToeWPF
{
    public class NetworkDiscovery
    {
        public event Action<string, string> ServerDiscovered;

        private UdpClient _udpClient;
        private Thread _listenerThread;
        private bool _isRunning;
        private int _discoveryPort = 8889;

        public void StartDiscovery()
        {
            _isRunning = true;

            _udpClient = new UdpClient(_discoveryPort);
            _udpClient.EnableBroadcast = true;

            _listenerThread = new Thread(ListenForServers);
            _listenerThread.IsBackground = true;
            _listenerThread.Start();

            SendDiscoveryRequest();
        }

        public void StopDiscovery()
        {
            _isRunning = false;
            _udpClient?.Close();
        }

        private void ListenForServers()
        {
            try
            {
                IPEndPoint remoteEndPoint = new IPEndPoint(IPAddress.Any, 0);

                while (_isRunning)
                {
                    if (_udpClient.Available > 0)
                    {
                        byte[] data = _udpClient.Receive(ref remoteEndPoint);
                        string message = Encoding.UTF8.GetString(data);

                        if (message.StartsWith("TICTACTOE_SERVER"))
                        {
                            ServerDiscovered?.Invoke(message, remoteEndPoint.Address.ToString());
                        }
                    }
                    Thread.Sleep(100);
                }
            }
            catch { }
        }

        private void SendDiscoveryRequest()
        {
            try
            {
                byte[] request = Encoding.UTF8.GetBytes("TICTACTOE_DISCOVERY");
                IPEndPoint broadcastEndPoint = new IPEndPoint(IPAddress.Broadcast, _discoveryPort);

                using (UdpClient sender = new UdpClient())
                {
                    sender.EnableBroadcast = true;
                    sender.Send(request, request.Length, broadcastEndPoint);
                }
            }
            catch { }
        }
    }
}