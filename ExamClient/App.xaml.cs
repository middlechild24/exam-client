using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using ExamClient.Services;
using ExamClient.Views;

namespace ExamClient
{
    public partial class App : Application
    {
        /// <summary>
        /// 是否为开发模式（跳过前置流程，直接打开指定页面）
        /// </summary>
        public static bool IsDevMode { get; private set; }

        /// <summary>
        /// 开发模式目标页面名称
        /// </summary>
        public static string DevPageName { get; private set; }

        private void Application_Startup(object sender, StartupEventArgs e)
        {
            // 初始化 API 客户端
            string baseUrl = System.Configuration.ConfigurationManager.AppSettings["ApiBaseUrl"] ?? "http://172.16.65.1:8082/";
            ApiClient.Instance.Initialize(baseUrl);

            // 解析命令行参数
            ParseCommandLine(e.Args);

            var mainWindow = new MainWindow();

            if (IsDevMode && !string.IsNullOrEmpty(DevPageName))
            {
                // 开发模式：直接导航到目标页面
                mainWindow.Loaded += (s, args) =>
                {
                    mainWindow.NavigateTo(DevPageName);
                };
            }

            mainWindow.Show();
        }

        private void ParseCommandLine(string[] args)
        {
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i].StartsWith("--page=", StringComparison.OrdinalIgnoreCase))
                {
                    IsDevMode = true;
                    DevPageName = args[i].Substring("--page=".Length);
                }
                else if (args[i] == "--dev")
                {
                    IsDevMode = true;
                }
            }
        }
    }
}
