using System.Windows.Controls;
using ExamClient.Services;
using ExamClient.ViewModels;

namespace ExamClient.Views
{
    public partial class WaitingPage : Page
    {
        private WaitingViewModel _viewModel;

        public WaitingPage(MainWindow main)
        {
            InitializeComponent();

            // 开发模式下自动注入模拟数据
            if (App.IsDevMode && ExamSession.Instance.CurrentStudent == null)
            {
                new MockDataService(ExamSession.Instance).FillAll();
            }

            _viewModel = new WaitingViewModel(page => main.NavigateTo(page));
            DataContext = _viewModel;
            Unloaded += (s, e) => _viewModel?.Dispose();
        }
    }
}
