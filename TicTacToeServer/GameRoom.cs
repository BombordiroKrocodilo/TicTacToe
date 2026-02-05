using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TicTacToeWPF;

namespace TicTacToeServer
{
    public class GameRoom
    {
        private readonly List<ClientHandler> _players = new List<ClientHandler>();
        private readonly char[,] _board = new char[3, 3];
        private char _currentTurn = 'X';
        private bool _gameStarted = false;
        private int _playerXWins = 0;
        private int _playerOWins = 0;
        private DateTime _createdTime;
        private readonly GameServer _server;
        private GameMode _gameMode;

        public string RoomId { get; }
        public bool IsFull => _players.Count >= 2;
        public bool IsWaiting => !IsFull && !_gameStarted;
        public int PlayerCount => _players.Count;
        public DateTime CreatedTime => _createdTime;
        public GameMode GameMode => _gameMode;

        public GameRoom(ClientHandler creator, GameServer server, GameMode gameMode = GameMode.Classic3x3)
        {
            _server = server;
            _gameMode = gameMode;
            RoomId = Guid.NewGuid().ToString().Substring(0, 6).ToUpper();
            _players.Add(creator);
            _createdTime = DateTime.Now;
            InitializeBoard();
        }

        private void InitializeBoard()
        {
            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 3; j++)
                {
                    _board[i, j] = ' ';
                }
            }
        }

        public bool JoinRoom(ClientHandler player)
        {
            if (_players.Count < 2 && !_gameStarted)
            {
                _players.Add(player);

                if (_players.Count == 2)
                {
                    var player1 = _players[0];
                    var player2 = _players[1];

                    // Отправляем информацию о режиме и старте игры
                    player1.SendMessage("GAME_MODE:" + (int)_gameMode);
                    player2.SendMessage("GAME_MODE:" + (int)_gameMode);
                    player1.SendMessage("GAME_START");
                    player2.SendMessage("GAME_START");

                    StartGame();
                }

                return true;
            }
            return false;
        }

        private void StartGame()
        {
            _gameStarted = true;
            _currentTurn = 'X';

            UpdateScores();
            BroadcastToRoom("TURN:X");
        }

        public void ProcessMessage(ClientHandler sender, string message)
        {
            if (!_gameStarted) return;

            string[] parts = message.Split(':');
            string command = parts[0];

            if (command == "MOVE")
            {
                if (parts.Length >= 3)
                {
                    ProcessMove(sender, parts);
                }
            }
            else if (command == "RESTART")
            {
                if (_players.Count == 2)
                {
                    RestartGame();
                }
            }
        }

        private void ProcessMove(ClientHandler sender, string[] parts)
        {
            char senderSymbol = sender.GetPlayerSymbol();
            if (senderSymbol != _currentTurn)
            {
                sender.SendMessage("ERROR:Не ваш ход");
                return;
            }

            if (int.TryParse(parts[1], out int row) && int.TryParse(parts[2], out int col))
            {
                if (row >= 0 && row < 3 && col >= 0 && col < 3 && _board[row, col] == ' ')
                {
                    _board[row, col] = senderSymbol;

                    BroadcastToRoom("MOVE:" + row + ":" + col + ":" + senderSymbol);

                    CheckGameState();
                }
                else
                {
                    sender.SendMessage("ERROR:Некорректный ход");
                }
            }
        }

        private void CheckGameState()
        {
            char winner = CheckWinner();

            if (winner != ' ')
            {
                _gameStarted = false;

                if (winner == 'X') _playerXWins++;
                else _playerOWins++;

                BroadcastToRoom("WINNER:" + winner);

                UpdateScores();
            }
            else if (IsBoardFull())
            {
                _gameStarted = false;
                BroadcastToRoom("DRAW");
            }
            else
            {
                _currentTurn = (_currentTurn == 'X') ? 'O' : 'X';
                BroadcastToRoom("TURN:" + _currentTurn);
            }
        }

        private char CheckWinner()
        {
            // Проверка строк
            for (int i = 0; i < 3; i++)
            {
                if (_board[i, 0] != ' ' && _board[i, 0] == _board[i, 1] && _board[i, 1] == _board[i, 2])
                    return _board[i, 0];
            }

            // Проверка столбцов
            for (int i = 0; i < 3; i++)
            {
                if (_board[0, i] != ' ' && _board[0, i] == _board[1, i] && _board[1, i] == _board[2, i])
                    return _board[0, i];
            }

            // Проверка диагоналей
            if (_board[0, 0] != ' ' && _board[0, 0] == _board[1, 1] && _board[1, 1] == _board[2, 2])
                return _board[0, 0];

            if (_board[0, 2] != ' ' && _board[0, 2] == _board[1, 1] && _board[1, 1] == _board[2, 0])
                return _board[0, 2];

            return ' ';
        }

        private bool IsBoardFull()
        {
            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 3; j++)
                {
                    if (_board[i, j] == ' ')
                        return false;
                }
            }
            return true;
        }

        private void RestartGame()
        {
            InitializeBoard();
            _gameStarted = true;
            _currentTurn = 'X';

            BroadcastToRoom("RESTART");
            BroadcastToRoom("TURN:X");
        }

        private void UpdateScores()
        {
            BroadcastToRoom("SCORE:" + _playerXWins + ":" + _playerOWins);
        }

        public void BroadcastToRoom(string message, ClientHandler excludePlayer = null)
        {
            foreach (var player in _players)
            {
                if (player != excludePlayer && player.IsConnected)
                {
                    player.SendMessage(message);
                }
            }
        }

        public void PlayerDisconnected(ClientHandler player)
        {
            _players.Remove(player);

            if (_players.Count > 0)
            {
                var remainingPlayer = _players[0];
                remainingPlayer.SendMessage("OPPONENT_DISCONNECTED");

                _gameStarted = false;
            }

            if (_players.Count == 0)
            {
                _server.RemoveGameRoom(this);
            }
        }

        private string GetPlayerNameBySymbol(char symbol)
        {
            foreach (var player in _players)
            {
                if (player.GetPlayerSymbol() == symbol)
                    return player.PlayerName;
            }
            return "Неизвестный";
        }

        public string GetRoomInfo()
        {
            string player1 = _players.Count > 0 ? _players[0].PlayerName : "Ожидание...";
            string player2 = _players.Count > 1 ? _players[1].PlayerName : "Ожидание...";

            return "Комната " + RoomId + ": " + player1 + " vs " + player2 + ", Режим: " + _gameMode;
        }
    }
}