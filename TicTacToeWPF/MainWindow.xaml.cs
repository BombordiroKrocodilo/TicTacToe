using System.Windows;

namespace TicTacToeWPF
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void btnStartServer_Click(object sender, RoutedEventArgs e)
        {
            var serverWindow = new ServerSetupWindow(true);
            serverWindow.Show();
            this.Hide();
            serverWindow.Closed += (s, args) => this.Show();
        }

        private void btnConnect_Click(object sender, RoutedEventArgs e)
        {
            var serverWindow = new ServerSetupWindow(false);
            serverWindow.Show();
            this.Hide();
            serverWindow.Closed += (s, args) => this.Show();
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
            Application.Current.Shutdown();
        }
    }
}