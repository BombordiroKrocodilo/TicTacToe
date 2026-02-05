using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace TicTacToeWPF
{
    public partial class FindServersWindow : Window
    {
        public class RoomInfo
        {
            public string IpAddress { get; set; }
            public int Port { get; set; }
            public string GameMode { get; set; }
            public string Status { get; set; }
            public string Creator { get; set; }
            public string Players { get; set; }
            public DateTime LastSeen { get; set; }
        }

        private ObservableCollection<RoomInfo> _rooms = new ObservableCollection<RoomInfo>();
        private Dictionary<string, RoomInfo> _roomMap = new Dictionary<string, RoomInfo>();
        private UdpClient _udpListener;
        private Thread _listenerThread;
        private bool _isListening = false;
        private Timer _cleanupTimer;

        public FindServersWindow()
        {
            InitializeComponent();
            lvServers.ItemsSource = _rooms;
            StartListening();
        }

        private void StartListening()
        {
            try
            {
                _isListening = true;
                _udpListener = new UdpClient(8889);
                _udpListener.EnableBroadcast = true;

                _listenerThread = new Thread(ListenForRooms);
                _listenerThread.IsBackground = true;
                _listenerThread.Start();

                tbStatus.Text = "Поиск доступных игр...";

                _cleanupTimer = new Timer(CleanupOldRooms, null, 5000, 5000);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка запуска поиска: {ex.Message}");
            }
        }

        private void ListenForRooms()
        {
            try
            {
                while (_isListening)
                {
                    IPEndPoint remoteEndPoint = new IPEndPoint(IPAddress.Any, 0);
                    byte[] data = _udpListener.Receive(ref remoteEndPoint);
                    string message = Encoding.UTF8.GetString(data);

                    ProcessRoomMessage(message, remoteEndPoint.Address.ToString());
                }
            }
            catch (Exception ex)
            {
                if (_isListening)
                {
                    Dispatcher.Invoke(() =>
                    {
                        tbStatus.Text = $"Ошибка приема: {ex.Message}";
                    });
                }
            }
        }

        private void ProcessRoomMessage(string message, string ipAddress)
        {
            Dispatcher.Invoke(() =>
            {
                try
                {
                    var parts = message.Split('|');
                    if (parts.Length >= 5 && parts[0] == "TICTACTOE_ROOM")
                    {
                        string ip = ipAddress;
                        int port = int.Parse(parts[2]);
                        int modeInt = int.Parse(parts[3]);
                        string creatorInfo = parts[4];

                        string roomKey = $"{ip}:{port}";

                        string gameMode;
                        switch (modeInt)
                        {
                            case 0: gameMode = "Классический (3x3)"; break;
                            case 1: gameMode = "Продвинутый (5x5)"; break;
                            case 2: gameMode = "Экстрим (7x7)"; break;
                            default: gameMode = "Неизвестно"; break;
                        }

                        RoomInfo roomInfo;
                        if (_roomMap.ContainsKey(roomKey))
                        {
                            roomInfo = _roomMap[roomKey];
                            roomInfo.LastSeen = DateTime.Now;
                            roomInfo.Status = "Ожидание игрока";
                        }
                        else
                        {
                            roomInfo = new RoomInfo
                            {
                                IpAddress = ip,
                                Port = port,
                                GameMode = gameMode,
                                Status = "Ожидание игрока",
                                Creator = creatorInfo,
                                Players = "1/2",
                                LastSeen = DateTime.Now
                            };

                            _roomMap[roomKey] = roomInfo;
                            _rooms.Add(roomInfo);
                        }

                        tbStatus.Text = $"Найдено игр: {_rooms.Count}";
                    }
                }
                catch { }
            });
        }

        private void CleanupOldRooms(object state)
        {
            Dispatcher.Invoke(() =>
            {
                var roomsToRemove = new List<RoomInfo>();
                foreach (var room in _rooms)
                {
                    if ((DateTime.Now - room.LastSeen).TotalSeconds > 10)
                    {
                        room.Status = "Не отвечает";
                        if ((DateTime.Now - room.LastSeen).TotalSeconds > 30)
                        {
                            roomsToRemove.Add(room);
                        }
                    }
                }

                foreach (var room in roomsToRemove)
                {
                    _rooms.Remove(room);
                    _roomMap.Remove($"{room.IpAddress}:{room.Port}");
                }

                if (_rooms.Count == 0)
                {
                    tbStatus.Text = "Поиск доступных игр...";
                }
            });
        }

        private void btnRefresh_Click(object sender, RoutedEventArgs e)
        {
            _rooms.Clear();
            _roomMap.Clear();
            tbStatus.Text = "Обновление списка игр...";
        }

        private void btnConnect_Click(object sender, RoutedEventArgs e)
        {
            if (lvServers.SelectedItem is RoomInfo room)
            {
                ConnectToRoom(room.IpAddress, room.Port);
            }
        }

        private void btnManualConnect_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(txtManualIP.Text))
            {
                MessageBox.Show("Введите IP адрес");
                return;
            }

            if (!int.TryParse(txtManualPort.Text, out int port) || port < 1 || port > 65535)
            {
                MessageBox.Show("Введите корректный порт (1-65535)");
                return;
            }

            ConnectToRoom(txtManualIP.Text, port);
        }

        private void ConnectToRoom(string ip, int port)
        {
            try
            {
                var gameWindow = new GameWindow(false, ip, port, GameMode.Classic3x3);
                gameWindow.Show();
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подключения: {ex.Message}\nУбедитесь, что игра ожидает подключения.");
            }
        }

        private void btnBack_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void lvServers_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            btnConnect.IsEnabled = lvServers.SelectedItem != null;
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            _isListening = false;

            try
            {
                _udpListener?.Close();
                _cleanupTimer?.Dispose();
            }
            catch { }
        }
    }
}