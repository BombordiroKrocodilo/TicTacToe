using System;

namespace TicTacToeWPF
{
    public class ServerInfo
    {
        public string IpAddress { get; set; }
        public int Port { get; set; }
        public string ServerName { get; set; }
        public string GameMode { get; set; }
        public string Players { get; set; }
        public string Status { get; set; }
        public int Ping { get; set; }
        public DateTime LastSeen { get; set; }
        public int RoomsCount { get; set; }
        public int ClientsCount { get; set; }
    }
}