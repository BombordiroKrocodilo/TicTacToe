using System;
using System.Net;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Controls;

namespace TicTacToeWPF
{
    public partial class ServerSetupWindow : Window
    {
        private readonly bool _isCreatingServer;

        public ServerSetupWindow(bool isCreatingServer)
        {
            InitializeComponent();
            _isCreatingServer = isCreatingServer;

            if (_isCreatingServer)
            {
                tbTitle.Text = "Создание игры";
                btnAction.Content = "Создать игру";
                txtIP.Text = "127.0.0.1";
                txtIP.IsEnabled = false;
                cbGameMode.SelectedIndex = 0;
                txtPort.Text = GetAvailablePort().ToString();
            }
            else
            {
                tbTitle.Text = "Подключение к игре";
                btnAction.Content = "Подключиться";
                cbGameMode.Visibility = Visibility.Collapsed;
                txtIP.Text = "127.0.0.1";
                txtPort.Text = "8888";
            }
        }

        private int GetAvailablePort()
        {
            Random random = new Random();
            return random.Next(10000, 20000);
        }

        private void btnAction_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(txtPort.Text, out int port) || port < 1 || port > 65535)
            {
                MessageBox.Show("Введите корректный порт (1-65535)");
                return;
            }

            btnAction.IsEnabled = false;

            try
            {
                if (_isCreatingServer)
                {
                    var selectedItem = cbGameMode.SelectedItem as ComboBoxItem;
                    var gameMode = (GameMode)int.Parse((string)selectedItem.Tag);

                    string ip = txtIP.Text.Trim();

                    var gameWindow = new GameWindow(true, ip, port, gameMode);
                    gameWindow.Show();
                    this.Close();
                }
                else
                {
                    string ip = txtIP.Text.Trim();

                    var gameWindow = new GameWindow(false, ip, port, GameMode.Classic3x3);
                    gameWindow.Show();
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
                btnAction.IsEnabled = true;
            }
        }
    }
}