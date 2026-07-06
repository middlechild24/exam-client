using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using ExamClient.Utils;

namespace ExamClient.Services.Exam
{
    /// <summary>
    /// 考试倒计时 + 心跳服务
    /// 从 ExamViewModel 拆分（P0-2）
    /// </summary>
    public class ExamCountdownService : IDisposable
    {
        private readonly IExamSession _session;
        private readonly ReconnectService _reconnect;
        private readonly DispatcherTimer _countdownTimer;
        private readonly DispatcherTimer _heartbeatTimer;
        private CancellationTokenSource _cts;
        private int _remainingSeconds;

        /// <summary>
        /// 重连状态变更事件 — 转发自 ReconnectService
        /// </summary>
        public event Action<bool, string> ReconnectStatusChanged;

        public ExamCountdownService(IExamSession session = null, ReconnectService reconnect = null)
        {
            _session = session ?? ExamSession.Instance;
            _reconnect = reconnect ?? new ReconnectService();

            _reconnect.ReconnectStatusChanged += (reconnecting, msg) =>
                ReconnectStatusChanged?.Invoke(reconnecting, msg);

            _countdownTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _countdownTimer.Tick += OnCountdownTick;

            _heartbeatTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(27) };
            _heartbeatTimer.Tick += async (s, e) => await SendHeartbeat();
        }

        /// <summary>
        /// 倒计时文本更新事件
        /// </summary>
        public event Action<string> CountdownTextChanged;

        /// <summary>
        /// 倒计时归零事件
        /// </summary>
        public event Action ExamTimeUp;

        /// <summary>
        /// 5分钟警告事件
        /// </summary>
        public event Action<string> WarningEvent;

        /// <summary>
        /// 心跳请求失败事件
        /// </summary>
        public event Action<string> HeartbeatFailed;

        public bool IsCountdownWarning => _remainingSeconds <= 300;

        public void SetCancellationToken(CancellationTokenSource cts)
        {
            _cts = cts;
        }

        /// <summary>
        /// 启动倒计时 + 心跳
        /// </summary>
        public void Start(int remainingSeconds)
        {
            _remainingSeconds = remainingSeconds;
            UpdateCountdownText();
            _countdownTimer.Start();
            _heartbeatTimer.Start();
        }

        /// <summary>
        /// 停止所有定时器
        /// </summary>
        public void Stop()
        {
            _countdownTimer.Stop();
            _heartbeatTimer.Stop();
        }

        #region 倒计时

        private void OnCountdownTick(object sender, EventArgs e)
        {
            if (_remainingSeconds <= 0)
            {
                _countdownTimer.Stop();
                CountdownTextChanged?.Invoke("00:00");
                ExamTimeUp?.Invoke();
                return;
            }

            _remainingSeconds--;
            _session.RemainingSeconds = _remainingSeconds;
            _session.ElapsedSeconds++;
            UpdateCountdownText();

            if (_remainingSeconds == 300)
            {
                WarningEvent?.Invoke("离考试结束还有5分钟，请抓紧时间答题");
            }
        }

        private void UpdateCountdownText()
        {
            var minutes = _remainingSeconds / 60;
            var seconds = _remainingSeconds % 60;
            CountdownTextChanged?.Invoke($"{minutes:D2}:{seconds:D2}");
        }

        #endregion

        #region 心跳

        private async Task SendHeartbeat()
        {
            try
            {
                var student = _session.CurrentStudent;
                HeartbeatResponse lastResult = null;

                var success = await _reconnect.ExecuteWithRetryAsync(async () =>
                {
                    lastResult = await ApiClient.Instance.PushOnlineTime(
                        student?.Zid ?? "",
                        student?.WorkCode ?? "",
                        "7",
                        _cts.Token);

                    if (lastResult == null || !lastResult.IsSuccess)
                        throw new Exception("心跳响应异常");
                }, "心跳");

                if (success && lastResult != null)
                {
                    var extendMs = lastResult.YcTime * 1000;
                    var remainingMs = lastResult.SyTime;
                    var totalRemaining = extendMs + remainingMs;

                    if (totalRemaining > 0)
                    {
                        _remainingSeconds = (int)(totalRemaining / 1000);
                        UpdateCountdownText();
                    }
                    else if (totalRemaining <= 0)
                    {
                        _remainingSeconds = 0;
                        _countdownTimer.Stop();
                        CountdownTextChanged?.Invoke("00:00");
                        ExamTimeUp?.Invoke();
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Warn("心跳请求失败: " + ex.Message);
                HeartbeatFailed?.Invoke(ex.Message);
            }
        }

        #endregion

        public void Dispose()
        {
            _countdownTimer?.Stop();
            _heartbeatTimer?.Stop();
        }
    }
}
