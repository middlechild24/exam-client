using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace ExamClient.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            NavigateTo("SeatNumber");
        }

        /// <summary>
        /// 页面导航 — 导航后清除历史防止堆栈累积
        /// </summary>
        public void NavigateTo(string pageName)
        {
            Page page = null;
            switch (pageName)
            {
                case "SeatNumber":
                    page = new SeatNumberPage(this);
                    break;
                case "Login":
                    page = new LoginPage(this);
                    break;
                case "Waiting":
                    page = new WaitingPage(this);
                    break;
                case "Exam":
                    page = new ExamPage(this);
                    break;
                case "Result":
                    page = new ResultPage(this);
                    break;
            }

            if (page != null)
            {
                MainFrame.Navigate(page);
                // 清除导航历史，避免 Frame 堆栈累积导致内存泄漏
                if (MainFrame.CanGoBack)
                {
                    var entry = MainFrame.RemoveBackEntry();
                    while (entry != null)
                    {
                        entry = MainFrame.RemoveBackEntry();
                    }
                }
            }
        }
    }
}
