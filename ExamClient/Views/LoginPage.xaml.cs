using System.Windows.Controls;
using ExamClient.ViewModels;

namespace ExamClient.Views
{
    public partial class LoginPage : Page
    {
        private LoginViewModel _viewModel;

        public LoginPage(MainWindow main)
        {
            InitializeComponent();
            _viewModel = new LoginViewModel(page => main.NavigateTo(page));
            DataContext = _viewModel;
            Unloaded += (s, e) => _viewModel?.Dispose();
        }
    }
}
