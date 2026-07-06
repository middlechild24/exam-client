using System.Windows.Controls;
using ExamClient.Services;
using ExamClient.ViewModels;

namespace ExamClient.Views
{
    public partial class ResultPage : Page
    {
        private ResultViewModel _viewModel;

        public ResultPage(MainWindow main)
        {
            InitializeComponent();

            // 开发模式下自动注入模拟数据
            if (App.IsDevMode && ExamSession.Instance.CurrentStudent == null)
            {
                new MockDataService(ExamSession.Instance).FillAll();
            }

            _viewModel = new ResultViewModel(page => main.NavigateTo(page));
            DataContext = _viewModel;
            Unloaded += (s, e) => _viewModel?.Dispose();
        }
    }
}
