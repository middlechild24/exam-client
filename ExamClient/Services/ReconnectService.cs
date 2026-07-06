using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using ExamClient.Utils;

namespace ExamClient.Services
{
    /// <summary>
    /// API 断线重连服务（P2-2）
    /// 当 HTTP 请求因网络断开失败时，自动重试并触发重连状态通知
    /// </summary>
    public class ReconnectService
    {
        private readonly int _maxRetries;
        private readonly TimeSpan _initialDelay;
        private readonly TimeSpan _maxDelay;
        private int _consecutiveFailures;
        private bool _isReconnecting;

        /// <summary>
        /// 重连状态变更事件
        /// </summary>
        public event Action<bool, string> ReconnectStatusChanged;

        /// <summary>
        /// 连接恢复事件
        /// </summary>
        public event Action ConnectionRestored;

        /// <summary>
        /// 连续失败超过阈值事件（应触发离线处理）
        /// </summary>
        public event Action ConnectionLost;

        public bool IsReconnecting => _isReconnecting;
        public int ConsecutiveFailures => _consecutiveFailures;

        public ReconnectService(int maxRetries = 5, int initialDelaySeconds = 2, int maxDelaySeconds = 60)
        {
            _maxRetries = maxRetries;
            _initialDelay = TimeSpan.FromSeconds(initialDelaySeconds);
            _maxDelay = TimeSpan.FromSeconds(maxDelaySeconds);
        }

        /// <summary>
        /// 包装异步操作，失败时自动重试（指数退避）
        /// </summary>
        /// <returns>true=成功，false=重试耗尽</returns>
        public async Task<bool> ExecuteWithRetryAsync(Func<Task> operation, string operationName = "")
        {
            var delay = _initialDelay;

            for (var i = 0; i <= _maxRetries; i++)
            {
                try
                {
                    await operation();
                    OnSuccess();
                    return true;
                }
                catch (HttpRequestException)
                {
                    // 网络层异常 — 可能是断线
                }
                catch (TaskCanceledException)
                {
                    // 超时或取消 — 也可能是断线
                }
                catch (Exception ex) when (ex.InnerException is HttpRequestException ||
                                           ex.InnerException is TaskCanceledException)
                {
                    // 包装的网络异常
                }
                catch (Exception)
                {
                    // 非网络异常不重试
                    throw;
                }

                if (i == _maxRetries)
                {
                    OnMaxRetriesExceeded(operationName);
                    return false;
                }

                var waitSeconds = (int)delay.TotalSeconds;
                OnRetry(operationName, i + 1, waitSeconds);

                await Task.Delay(delay);
                delay = TimeSpan.FromTicks(Math.Min(delay.Ticks * 2, _maxDelay.Ticks));
            }

            return false;
        }

        /// <summary>
        /// 包装带返回值的异步操作
        /// </summary>
        public async Task<T> ExecuteWithRetryAsync<T>(Func<Task<T>> operation, string operationName = "")
        {
            T result = default;
            var success = await ExecuteWithRetryAsync(async () =>
            {
                result = await operation();
            }, operationName);

            return success ? result : default;
        }

        private void OnSuccess()
        {
            var wasReconnecting = _isReconnecting;
            _consecutiveFailures = 0;
            _isReconnecting = false;

            if (wasReconnecting)
            {
                Logger.Info("网络连接已恢复");
                ConnectionRestored?.Invoke();
                ReconnectStatusChanged?.Invoke(false, "网络已恢复");
            }
        }

        private void OnRetry(string operation, int attempt, int waitSeconds)
        {
            _consecutiveFailures++;
            var msg = $"{operation}失败，第{attempt}次重试（{waitSeconds}s后）...";
            Logger.Warn(msg);
            ReconnectStatusChanged?.Invoke(true, msg);

            if (_consecutiveFailures >= 3)
            {
                _isReconnecting = true;
                ConnectionLost?.Invoke();
            }
        }

        private void OnMaxRetriesExceeded(string operation)
        {
            _consecutiveFailures++;
            _isReconnecting = true;
            var msg = $"{operation}重试耗尽，网络可能已断开";
            Logger.Error(msg);
            ReconnectStatusChanged?.Invoke(true, msg);
            ConnectionLost?.Invoke();
        }

        /// <summary>
        /// 重置重连状态（手动触发，如网络恢复后）
        /// </summary>
        public void Reset()
        {
            _consecutiveFailures = 0;
            _isReconnecting = false;
        }
    }
}
