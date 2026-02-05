using System;
using System.Net.Sockets;
using System.Threading;

namespace TicTacToeServer
{
    class Program
    {
        private static GameServer _server;
        private static BroadcastServer _broadcastServer;
        private static bool _isRunning = true;

        static void Main(string[] args)
        {
            Console.Title = "Сервер игры Крестики-Нолики";
            Console.WindowHeight = 30;
            Console.WindowWidth = 100;

            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("╔══════════════════════════════════════════════════════════════╗");
            Console.WriteLine("║               СЕРВЕР ИГРЫ КРЕСТИКИ-НОЛИKI                    ║");
            Console.WriteLine("╠══════════════════════════════════════════════════════════════╣");
            Console.ResetColor();

            int port = 8888;
            if (args.Length > 0)
            {
                if (int.TryParse(args[0], out int customPort) && customPort > 0 && customPort <= 65535)
                {
                    port = customPort;
                }
                else
                {
                    Console.WriteLine("Неверный порт. Используется порт по умолчанию: 8888");
                }
            }

            try
            {
                _server = new GameServer(port);
                _server.Start();

                _broadcastServer = new BroadcastServer(_server);
                _broadcastServer.Start();

                Console.WriteLine("\nСервер запущен на порту: " + port);
                Console.WriteLine("Для подключения клиентов используйте IP: " + GetLocalIP());
                Console.WriteLine("\nДоступные команды:");
                Console.WriteLine("  status    - показать статус сервера");
                Console.WriteLine("  rooms     - список активных комнат");
                Console.WriteLine("  clients   - количество подключенных клиентов");
                Console.WriteLine("  clear     - очистить экран");
                Console.WriteLine("  stop      - остановить сервер");
                Console.WriteLine("  help      - показать справку");
                Console.WriteLine("  exit      - выход");

                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("\nДля ввода команд нажмите любую клавишу...");
                Console.ResetColor();

                Thread commandThread = new Thread(ProcessCommands);
                commandThread.IsBackground = true;
                commandThread.Start();

                while (_isRunning)
                {
                    Thread.Sleep(1000);
                }
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Фатальная ошибка: " + ex.Message);
                Console.ResetColor();
                Console.WriteLine("Нажмите любую клавишу для выхода...");
                Console.ReadKey();
            }
        }

        private static string GetLocalIP()
        {
            try
            {
                var host = System.Net.Dns.GetHostEntry(System.Net.Dns.GetHostName());
                foreach (var ip in host.AddressList)
                {
                    if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                    {
                        return ip.ToString();
                    }
                }
            }
            catch { }
            return "127.0.0.1";
        }

        private static void ProcessCommands()
        {
            while (_isRunning)
            {
                if (Console.KeyAvailable)
                {
                    Console.Write("\n> ");
                    string command = Console.ReadLine()?.ToLower().Trim();

                    if (command == "status")
                    {
                        ShowStatus();
                    }
                    else if (command == "rooms")
                    {
                        ShowRooms();
                    }
                    else if (command == "clients")
                    {
                        Console.WriteLine("Подключено клиентов: " + _server.GetConnectedClientsCount());
                    }
                    else if (command == "clear")
                    {
                        Console.Clear();
                        ShowHeader();
                    }
                    else if (command == "stop")
                    {
                        StopServer();
                    }
                    else if (command == "help")
                    {
                        ShowHelp();
                    }
                    else if (command == "exit")
                    {
                        StopServer();
                    }
                    else if (!string.IsNullOrEmpty(command))
                    {
                        Console.WriteLine("Неизвестная команда. Введите 'help' для справки.");
                    }
                }

                Thread.Sleep(100);
            }
        }

        private static void ShowStatus()
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("\n=== СТАТУС СЕРВЕРА ===");
            Console.ResetColor();
            Console.WriteLine("Клиентов подключено: " + _server.GetConnectedClientsCount());
            Console.WriteLine("Активных комнат: " + _server.GetActiveRoomsCount());
            Console.WriteLine("Время работы: " + (DateTime.Now - System.Diagnostics.Process.GetCurrentProcess().StartTime).ToString(@"hh\:mm\:ss"));
            Console.WriteLine();
        }

        private static void ShowRooms()
        {
            var roomsInfo = _server.GetActiveRoomsInfo();

            if (roomsInfo.Count == 0)
            {
                Console.WriteLine("Нет активных комнат.");
                return;
            }

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("\n=== АКТИВНЫЕ КОМНАТЫ ===");
            Console.ResetColor();

            foreach (var info in roomsInfo)
            {
                Console.WriteLine("  • " + info);
            }
            Console.WriteLine();
        }

        private static void ShowHelp()
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("\n=== СПРАВКА ПО КОМАНДАМ ===");
            Console.ResetColor();
            Console.WriteLine("  status    - показать статус сервера");
            Console.WriteLine("  rooms     - список активных комнат");
            Console.WriteLine("  clients   - количество подключенных клиентов");
            Console.WriteLine("  clear     - очистить экран");
            Console.WriteLine("  stop      - остановить сервер");
            Console.WriteLine("  help      - показать эту справку");
            Console.WriteLine("  exit      - выход из программы");
            Console.WriteLine();
        }

        private static void ShowHeader()
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("╔══════════════════════════════════════════════════════════════╗");
            Console.WriteLine("║               СЕРВЕР ИГРЫ КРЕСТИКИ-НОЛИKI                    ║");
            Console.WriteLine("╠══════════════════════════════════════════════════════════════╣");
            Console.ResetColor();
        }

        private static void StopServer()
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("\nОстановка сервера...");
            Console.ResetColor();

            _isRunning = false;
            _broadcastServer?.Stop();
            _server.Stop();

            Console.WriteLine("Сервер остановлен. Нажмите любую клавишу для выхода...");
            Console.ReadKey();
        }
    }
}