using System;
using System.IO;

namespace ExamClient.Utils
{
    /// <summary>
    /// 文件日志工具 — 使用StreamWriter缓存写入
    /// </summary>
    public static class Logger
    {
        private static readonly string _logDir;
        private static readonly object _lock = new object();
        private static StreamWriter _currentWriter;
        private static string _currentDate;
        private static DateTime _lastFlush = DateTime.MinValue;

        static Logger()
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            _logDir = Path.Combine(appData, "ExamClient", "Logs");
            Directory.CreateDirectory(_logDir);
        }

        public static void Info(string message)
        {
            WriteLog("INFO", message);
        }

        public static void Error(string message)
        {
            WriteLog("ERROR", message);
        }

        public static void Error(string message, Exception ex)
        {
            WriteLog("ERROR", message + Environment.NewLine + ex.ToString());
        }

        public static void Warn(string message)
        {
            WriteLog("WARN", message);
        }

        private static void WriteLog(string level, string message)
        {
            try
            {
                lock (_lock)
                {
                    var date = DateTime.Now.ToString("yyyy-MM-dd");
                    var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {message}";

                    // 输出到 Visual Studio 输出窗口（仅 Debug 模式）
                    System.Diagnostics.Debug.WriteLine(line);

                    // 日期变更时切换文件
                    if (_currentDate != date || _currentWriter == null)
                    {
                        _currentWriter?.Flush();
                        _currentWriter?.Dispose();

                        var file = Path.Combine(_logDir, $"exam_{date}.log");
                        _currentWriter = new StreamWriter(file, true, System.Text.Encoding.UTF8) { AutoFlush = false };
                        _currentDate = date;
                    }

                    _currentWriter.WriteLine(line);

                    // 每3秒自动刷新缓冲区
                    if ((DateTime.Now - _lastFlush).TotalSeconds >= 3)
                    {
                        _currentWriter.Flush();
                        _lastFlush = DateTime.Now;
                    }
                }
            }
            catch
            {
                // 日志写入失败不影响主流程
            }
        }
    }
}
