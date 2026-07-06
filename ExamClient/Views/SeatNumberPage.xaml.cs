using System.Windows.Controls;
using ExamClient.ViewModels;

namespace ExamClient.Views
{
    public partial class SeatNumberPage : Page
    {
        private SeatNumberViewModel _viewModel;

        public SeatNumberPage(MainWindow main)
        {
            InitializeComponent();
            _viewModel = new SeatNumberViewModel(page => main.NavigateTo(page));
            DataContext = _viewModel;
            Unloaded += (s, e) => _viewModel?.Dispose();
        }
    }
}
