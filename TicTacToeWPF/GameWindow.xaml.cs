using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace TicTacToeWPF
{
    public partial class GameWindow : Window
    {
        private readonly bool _isServer;
        private readonly string _ipAddress;
        private readonly int _port;
        private GameMode _gameMode;
        private int _boardSize;

        private TcpListener _server;
        private TcpClient _client;
        private NetworkStream _stream;
        private StreamReader _reader;
        private StreamWriter _writer;

        private char _mySymbol = 'X';
        private char _opponentSymbol = 'O';
        private char _currentTurn = 'X';

        private int _player1Wins = 0;
        private int _player2Wins = 0;

        private char[,] _board;
        private Button[,] _buttons;

        private CancellationTokenSource _cancellationTokenSource;
        private bool _isGameActive = false;
        private bool _isConnected = false;

        // Для broadcast
        private UdpClient _udpClient;
        private Thread _broadcastThread;
        private bool _broadcastRunning = false;

        public GameWindow(bool isServer, string ipAddress, int port, GameMode gameMode)
        {
            InitializeComponent();

            _isServer = isServer;
            _ipAddress = ipAddress;
            _port = port;
            _gameMode = gameMode;

            UpdateGameMode(_gameMode);

            if (_isServer)
            {
                tbPlayer1.Text = "Вы (Создатель): X";
                tbPlayer2.Text = "Ожидание игрока...";

                Task.Run(() => StartServerAsync());
                StartBroadcast();
            }
            else
            {
                tbPlayer1.Text = "Вы: O";
                tbPlayer2.Text = "Создатель: X";
                _mySymbol = 'O';
                _opponentSymbol = 'X';

                Task.Run(() => ConnectToServerAsync());
            }
        }

        private void UpdateGameMode(GameMode gameMode)
        {
            _gameMode = gameMode;

            if (gameMode == GameMode.Classic3x3)
            {
                _boardSize = 3;
                tbGameMode.Text = "Режим: Классический (3x3)";
                this.Height = 650;
                this.Width = 700;
            }
            else if (gameMode == GameMode.Advanced5x5)
            {
                _boardSize = 5;
                tbGameMode.Text = "Режим: Продвинутый (5x5)";
                this.Height = 750;
                this.Width = 800;
            }
            else if (gameMode == GameMode.Extreme7x7)
            {
                _boardSize = 7;
                tbGameMode.Text = "Режим: Экстрим (7x7)";
                this.Height = 850;
                this.Width = 900;
            }

            InitializeGameBoard();
            InitializeBoard();
        }

        private void InitializeGameBoard()
        {
            gameGrid.Children.Clear();
            gameGrid.RowDefinitions.Clear();
            gameGrid.ColumnDefinitions.Clear();

            _board = new char[_boardSize, _boardSize];
            _buttons = new Button[_boardSize, _boardSize];

            for (int i = 0; i < _boardSize; i++)
            {
                gameGrid.RowDefinitions.Add(new RowDefinition());
                gameGrid.ColumnDefinitions.Add(new ColumnDefinition());
            }

            for (int i = 0; i < _boardSize; i++)
            {
                for (int j = 0; j < _boardSize; j++)
                {
                    _board[i, j] = ' ';

                    var button = new Button
                    {
                        Tag = i + "," + j,
                        FontSize = GetFontSizeForBoard(),
                        Margin = new Thickness(2),
                        Content = "",
                        VerticalContentAlignment = VerticalAlignment.Center,
                        HorizontalContentAlignment = HorizontalAlignment.Center,
                        Background = System.Windows.Media.Brushes.White,
                        IsEnabled = false
                    };

                    button.Click += Cell_Click;

                    Grid.SetRow(button, i);
                    Grid.SetColumn(button, j);
                    gameGrid.Children.Add(button);

                    _buttons[i, j] = button;
                }
            }
        }

        private double GetFontSizeForBoard()
        {
            if (_boardSize == 3) return 48;
            if (_boardSize == 5) return 32;
            if (_boardSize == 7) return 24;
            return 32;
        }

        private int GetWinCondition()
        {
            if (_boardSize == 3) return 3;
            if (_boardSize == 5) return 4;
            if (_boardSize == 7) return 5;
            return 3;
        }

        private void StartBroadcast()
        {
            _broadcastRunning = true;
            _broadcastThread = new Thread(() =>
            {
                try
                {
                    _udpClient = new UdpClient();
                    _udpClient.EnableBroadcast = true;

                    string localIP = GetLocalIP();
                    string serverInfo = $"TICTACTOE_ROOM|{localIP}|{_port}|{(int)_gameMode}|Ожидание игрока";

                    while (_broadcastRunning && _isServer && !_isConnected)
                    {
                        byte[] data = Encoding.UTF8.GetBytes(serverInfo);
                        _udpClient.Send(data, data.Length, new IPEndPoint(IPAddress.Broadcast, 8889));
                        Thread.Sleep(2000);
                    }
                }
                catch { }
            });
            _broadcastThread.IsBackground = true;
            _broadcastThread.Start();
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

        private async Task StartServerAsync()
        {
            try
            {
                _server = new TcpListener(IPAddress.Any, _port);
                _server.Start();

                Dispatcher.Invoke(() => UpdateStatus("Ожидание подключения игрока..."));

                _client = await _server.AcceptTcpClientAsync();
                _stream = _client.GetStream();
                _reader = new StreamReader(_stream);
                _writer = new StreamWriter(_stream) { AutoFlush = true };

                _isConnected = true;
                _broadcastRunning = false;

                await SendMessageAsync($"MODE:{(int)_gameMode}");

                Dispatcher.Invoke(() =>
                {
                    tbPlayer2.Text = "Игрок: O";
                    UpdateStatus("Игрок подключен! Игра начинается...");
                    _isGameActive = true;
                    UpdateTurnInfo();
                    btnRestart.IsEnabled = true;
                    EnableGameButtons();
                });

                _cancellationTokenSource = new CancellationTokenSource();
                await ListenForMessagesAsync(_cancellationTokenSource.Token);
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() => MessageBox.Show($"Ошибка сервера: {ex.Message}"));
            }
        }

        private async Task ConnectToServerAsync()
        {
            try
            {
                Dispatcher.Invoke(() => UpdateStatus("Подключение к игре..."));

                _client = new TcpClient();
                await _client.ConnectAsync(_ipAddress, _port);

                _stream = _client.GetStream();
                _reader = new StreamReader(_stream);
                _writer = new StreamWriter(_stream) { AutoFlush = true };

                _isConnected = true;

                Dispatcher.Invoke(() =>
                {
                    UpdateStatus("Подключено! Ожидание настроек игры...");
                });

                _cancellationTokenSource = new CancellationTokenSource();
                await ListenForMessagesAsync(_cancellationTokenSource.Token);
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() => MessageBox.Show($"Ошибка подключения: {ex.Message}"));
            }
        }

        private void EnableGameButtons()
        {
            if (_buttons == null) return;

            for (int i = 0; i < _boardSize; i++)
            {
                for (int j = 0; j < _boardSize; j++)
                {
                    if (_buttons[i, j] != null)
                    {
                        _buttons[i, j].IsEnabled = true;
                    }
                }
            }
        }

        private async Task ListenForMessagesAsync(CancellationToken cancellationToken)
        {
            try
            {
                while (!cancellationToken.IsCancellationRequested && _isConnected)
                {
                    var message = await _reader.ReadLineAsync();
                    if (string.IsNullOrEmpty(message))
                        continue;

                    Dispatcher.Invoke(() => ProcessMessage(message));
                }
            }
            catch (Exception)
            {
                Dispatcher.Invoke(() =>
                {
                    UpdateStatus("Соединение разорвано");
                    _isGameActive = false;
                    _isConnected = false;
                });
            }
        }

        private void ProcessMessage(string message)
        {
            if (message.StartsWith("MODE:"))
            {
                var parts = message.Split(':');
                if (parts.Length >= 2)
                {
                    int modeInt = int.Parse(parts[1]);
                    GameMode receivedMode = (GameMode)modeInt;

                    Dispatcher.Invoke(() =>
                    {
                        UpdateGameMode(receivedMode);
                        UpdateStatus("Подключено! Игра начинается...");
                        _isGameActive = true;
                        UpdateTurnInfo();
                        btnRestart.IsEnabled = true;
                        EnableGameButtons();
                    });
                }
            }
            else if (message.StartsWith("MOVE:"))
            {
                var parts = message.Split(':');
                if (parts.Length >= 3)
                {
                    int row = int.Parse(parts[1]);
                    int col = int.Parse(parts[2]);

                    if (row >= 0 && row < _boardSize && col >= 0 && col < _boardSize)
                    {
                        _board[row, col] = _opponentSymbol;
                        _buttons[row, col].Content = _opponentSymbol.ToString();
                        _buttons[row, col].IsEnabled = false;

                        _currentTurn = _mySymbol;
                        UpdateTurnInfo();

                        CheckGameState(false);
                    }
                }
            }
            else if (message == "RESTART")
            {
                Dispatcher.Invoke(() => RestartGame());
            }
            else if (message.StartsWith("SCORE:"))
            {
                var parts = message.Split(':');
                if (parts.Length >= 3)
                {
                    _player1Wins = int.Parse(parts[1]);
                    _player2Wins = int.Parse(parts[2]);
                    UpdateScores();
                }
            }
            else if (message.StartsWith("WINNER:"))
            {
                var parts = message.Split(':');
                if (parts.Length >= 2)
                {
                    char winner = parts[1][0];
                    DisableAllButtons();

                    if (winner == _mySymbol)
                    {
                        UpdateStatus("Вы победили!");
                    }
                    else
                    {
                        UpdateStatus("Победил соперник!");
                    }

                    _isGameActive = false;
                }
            }
            else if (message.StartsWith("BOARD_RESET"))
            {
                Dispatcher.Invoke(() =>
                {
                    InitializeBoard();
                    EnableAllButtons();
                    UpdateStatus("Новая игра!");
                    UpdateTurnInfo();
                    _isGameActive = true;
                });
            }
        }

        private async void Cell_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is Button button) || _currentTurn != _mySymbol || !_isGameActive)
                return;

            var tag = button.Tag.ToString().Split(',');
            int row = int.Parse(tag[0]);
            int col = int.Parse(tag[1]);

            if (_board[row, col] != ' ')
                return;

            _board[row, col] = _mySymbol;
            button.Content = _mySymbol.ToString();
            button.IsEnabled = false;

            await SendMessageAsync($"MOVE:{row}:{col}");

            _currentTurn = _opponentSymbol;
            UpdateTurnInfo();

            CheckGameState(true);
        }

        private char CheckWinner()
        {
            int winCondition = GetWinCondition();

            for (int i = 0; i < _boardSize; i++)
            {
                for (int j = 0; j <= _boardSize - winCondition; j++)
                {
                    char first = _board[i, j];
                    if (first == ' ') continue;

                    bool win = true;
                    for (int k = 1; k < winCondition; k++)
                    {
                        if (_board[i, j + k] != first)
                        {
                            win = false;
                            break;
                        }
                    }
                    if (win) return first;
                }
            }

            for (int i = 0; i < _boardSize; i++)
            {
                for (int j = 0; j <= _boardSize - winCondition; j++)
                {
                    char first = _board[j, i];
                    if (first == ' ') continue;

                    bool win = true;
                    for (int k = 1; k < winCondition; k++)
                    {
                        if (_board[j + k, i] != first)
                        {
                            win = false;
                            break;
                        }
                    }
                    if (win) return first;
                }
            }

            for (int i = 0; i <= _boardSize - winCondition; i++)
            {
                for (int j = 0; j <= _boardSize - winCondition; j++)
                {
                    char first = _board[i, j];
                    if (first == ' ') continue;

                    bool win = true;
                    for (int k = 1; k < winCondition; k++)
                    {
                        if (_board[i + k, j + k] != first)
                        {
                            win = false;
                            break;
                        }
                    }
                    if (win) return first;
                }
            }

            for (int i = 0; i <= _boardSize - winCondition; i++)
            {
                for (int j = winCondition - 1; j < _boardSize; j++)
                {
                    char first = _board[i, j];
                    if (first == ' ') continue;

                    bool win = true;
                    for (int k = 1; k < winCondition; k++)
                    {
                        if (_board[i + k, j - k] != first)
                        {
                            win = false;
                            break;
                        }
                    }
                    if (win) return first;
                }
            }

            return ' ';
        }

        private void InitializeBoard()
        {
            for (int i = 0; i < _boardSize; i++)
            {
                for (int j = 0; j < _boardSize; j++)
                {
                    _board[i, j] = ' ';
                }
            }
        }

        private bool IsBoardFull()
        {
            for (int i = 0; i < _boardSize; i++)
            {
                for (int j = 0; j < _boardSize; j++)
                {
                    if (_board[i, j] == ' ')
                        return false;
                }
            }
            return true;
        }

        private void DisableAllButtons()
        {
            if (_buttons == null) return;

            for (int i = 0; i < _boardSize; i++)
            {
                for (int j = 0; j < _boardSize; j++)
                {
                    if (_buttons[i, j] != null)
                        _buttons[i, j].IsEnabled = false;
                }
            }
        }

        private void EnableAllButtons()
        {
            if (_buttons == null) return;

            for (int i = 0; i < _boardSize; i++)
            {
                for (int j = 0; j < _boardSize; j++)
                {
                    if (_buttons[i, j] != null)
                    {
                        _buttons[i, j].IsEnabled = true;
                        _buttons[i, j].Content = "";
                    }
                }
            }
        }

        private void CheckGameState(bool updateScore)
        {
            char winner = CheckWinner();

            if (winner != ' ')
            {
                DisableAllButtons();
                UpdateStatus($"Победил {winner}!");

                if (updateScore)
                {
                    if (winner == _mySymbol)
                    {
                        if (_isServer) _player1Wins++;
                        else _player2Wins++;
                    }
                    else
                    {
                        if (_isServer) _player2Wins++;
                        else _player1Wins++;
                    }

                    UpdateScores();

                    Task.Run(async () => await SendWinnerAndScoreUpdate(winner));
                }

                _isGameActive = false;
            }
            else if (IsBoardFull())
            {
                DisableAllButtons();
                UpdateStatus("Ничья!");
                _isGameActive = false;
            }
        }

        private async Task SendWinnerAndScoreUpdate(char winner)
        {
            try
            {
                await SendMessageAsync($"WINNER:{winner}");
                await SendMessageAsync($"SCORE:{_player1Wins}:{_player2Wins}");
            }
            catch { }
        }

        private async Task SendMessageAsync(string message)
        {
            try
            {
                if (_writer != null)
                    await _writer.WriteLineAsync(message);
            }
            catch (Exception)
            {
            }
        }

        private void UpdateStatus(string status)
        {
            tbStatus.Text = status;
        }

        private void UpdateTurnInfo()
        {
            if (_currentTurn == _mySymbol)
            {
                tbTurn.Text = "Ваш ход!";
                tbTurn.Foreground = System.Windows.Media.Brushes.Green;
            }
            else
            {
                tbTurn.Text = "Ход соперника...";
                tbTurn.Foreground = System.Windows.Media.Brushes.Red;
            }
        }

        private void UpdateScores()
        {
            if (_isServer)
            {
                tbScore1.Text = $"Побед: {_player1Wins}";
                tbScore2.Text = $"Побед: {_player2Wins}";
            }
            else
            {
                if (_mySymbol == 'X')
                {
                    tbScore1.Text = $"Побед: {_player1Wins}";
                    tbScore2.Text = $"Побед: {_player2Wins}";
                }
                else
                {
                    tbScore1.Text = $"Побед: {_player2Wins}";
                    tbScore2.Text = $"Побед: {_player1Wins}";
                }
            }
        }

        private async void btnRestart_Click(object sender, RoutedEventArgs e)
        {
            if (_client != null && _client.Connected && !_isGameActive)
            {
                await SendMessageAsync("RESTART");
                RestartGame();
            }
        }

        private void RestartGame()
        {
            InitializeBoard();
            EnableAllButtons();

            _currentTurn = 'X';

            if (_mySymbol == 'X')
            {
                _currentTurn = _mySymbol;
            }
            else
            {
                _currentTurn = _opponentSymbol;
            }

            UpdateStatus("Новая игра!");
            UpdateTurnInfo();
            _isGameActive = true;

            if (_isServer)
            {
                Task.Run(async () => await SendMessageAsync("BOARD_RESET"));
            }
        }

        private void btnFindServers_Click(object sender, RoutedEventArgs e)
        {
            var findWindow = new FindServersWindow();
            findWindow.Show();
            this.Hide();
            findWindow.Closed += (s, args) => this.Show();
        }

        private void btnExit_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            _cancellationTokenSource?.Cancel();
            _isConnected = false;
            _broadcastRunning = false;

            try
            {
                _writer?.Close();
                _reader?.Close();
                _stream?.Close();
                _client?.Close();
                _server?.Stop();
                _udpClient?.Close();
            }
            catch { }
        }
    }
}