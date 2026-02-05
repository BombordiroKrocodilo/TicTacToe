using System;
using System.Net;
using System.Net.Sockets;

namespace TicTacToeWPF
{
    public static class PortHelper
    {
        private static Random _random = new Random();

        public static int GetFreePort()
        {
            // Пробуем стандартные порты
            int[] commonPorts = { 8888, 8889, 8890, 8891, 8892, 9000, 9001 };

            foreach (int port in commonPorts)
            {
                if (IsPortAvailable(port))
                {
                    return port;
                }
            }

            // Если не нашли, ищем случайный свободный
            for (int i = 0; i < 100; i++) // Пробуем 100 раз
            {
                int port = _random.Next(10000, 60000);
                if (IsPortAvailable(port))
                {
                    return port;
                }
            }

            throw new Exception("Не удалось найти свободный порт");
        }

        public static bool IsPortAvailable(int port)
        {
            TcpListener listener = null;
            try
            {
                listener = new TcpListener(IPAddress.Loopback, port);
                listener.Start();
                return true;
            }
            catch (SocketException)
            {
                return false;
            }
            finally
            {
                if (listener != null)
                {
                    listener.Stop();
                }
            }
        }

        public static bool CheckPortInUse(int port)
        {
            try
            {
                TcpClient client = null;
                try
                {
                    client = new TcpClient();
                    client.Connect("127.0.0.1", port);
                    return true; // Порт занят
                }
                finally
                {
                    if (client != null)
                    {
                        client.Close();
                    }
                }
            }
            catch
            {
                return false; // Порт свободен
            }
        }
    }
}