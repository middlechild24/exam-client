using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using ExamClient.Commands;
using ExamClient.Models;
using ExamClient.Services;
using ExamClient.Utils;

namespace ExamClient.ViewModels
{
    /// <summary>
    /// 考试成绩页面 ViewModel — 对应原 success.js
    /// 功能：成绩轮询、多科成绩展示、自动返回、继续下一场
    /// </summary>
    public class ResultViewModel : ViewModelBase, IDisposable
    {
        private readonly Action<string> _navigateAction;
        private readonly DispatcherTimer _pollTimer;
        private readonly DispatcherTimer _autoReturnTimer;
        private CancellationTokenSource _cts;

        #region 绑定属性

        private string _stuName = "";
        public string StuName
        {
            get => _stuName;
            set => SetProperty(ref _stuName, value);
        }

        private string _zkzNum = "";
        public string ZkzNum
        {
            get => _zkzNum;
            set => SetProperty(ref _zkzNum, value);
        }

        private string _seatNum = "";
        public string SeatNum
        {
            get => _seatNum;
            set => SetProperty(ref _seatNum, value);
        }

        // 成绩数据
        private ObservableCollection<ScoreItem> _scoreItems = new ObservableCollection<ScoreItem>();
        public ObservableCollection<ScoreItem> ScoreItems
        {
            get => _scoreItems;
            set => SetProperty(ref _scoreItems, value);
        }

        private bool _hasScore = false;
        public bool HasScore
        {
            get => _hasScore;
            set => SetProperty(ref _hasScore, value);
        }

        private bool _isWaiting = true;
        public bool IsWaiting
        {
            get => _isWaiting;
            set => SetProperty(ref _isWaiting, value);
        }

        private string _waitingMessage = "正在查询考试成绩，请稍候...";
        public string WaitingMessage
        {
            get => _waitingMessage;
            set => SetProperty(ref _waitingMessage, value);
        }

        // 下一科信息
        private bool _hasNextSubject = false;
        public bool HasNextSubject
        {
            get => _hasNextSubject;
            set => SetProperty(ref _hasNextSubject, value);
        }

        private string _nextSubjectName = "";
        public string NextSubjectName
        {
            get => _nextSubjectName;
            set => SetProperty(ref _nextSubjectName, value);
        }

        private string _nextSubjectTime = "";
        public string NextSubjectTime
        {
            get => _nextSubjectTime;
            set => SetProperty(ref _nextSubjectTime, value);
        }

        private string _currentMode = "";
        public string CurrentMode
        {
            get => _currentMode;
            set => SetProperty(ref _currentMode, value);
        }

        private bool _canContinueNext = false;
        public bool CanContinueNext
        {
            get => _canContinueNext;
            set => SetProperty(ref _canContinueNext, value);
        }

        // 免责声明
        private string _disclaimerText = "此成绩仅为卷面原始成绩！对考场上发生的违纪行为暂未处理，待核准后按有关规定处理。最终成绩以正式公布的成绩为准。";
        public string DisclaimerText
        {
            get => _disclaimerText;
            set => SetProperty(ref _disclaimerText, value);
        }

        private bool _showDisclaimer = false;
        public bool ShowDisclaimer
        {
            get => _showDisclaimer;
            set => SetProperty(ref _showDisclaimer, value);
        }

        // 自动返回倒计时
        private int _autoReturnSeconds = 0;
        public int AutoReturnSeconds
        {
            get => _autoReturnSeconds;
            set => SetProperty(ref _autoReturnSeconds, value);
        }

        private string _autoReturnText = "";
        public string AutoReturnText
        {
            get => _autoReturnText;
            set => SetProperty(ref _autoReturnText, value);
        }

        private bool _isLoading = true;
        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        #endregion

        #region 命令

        private readonly RelayCommand _continueNextCommand;
        public ICommand ContinueNextCommand => _continueNextCommand;

        #endregion

        private string _jiaoJuanType = "0";
        private bool _pollStopped = false;

        public ResultViewModel(Action<string> navigateAction)
        {
            _navigateAction = navigateAction;
            _cts = new CancellationTokenSource();

            _continueNextCommand = new RelayCommand(_ => ContinueNext(), _ => CanContinueNext);

            // 成绩轮询定时器（30秒间隔）
            var pollInterval = 30;
            int.TryParse(System.Configuration.ConfigurationManager.AppSettings["ScorePollInterval"], out pollInterval);
            _pollTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(pollInterval) };
            _pollTimer.Tick += async (s, e) => await PollScoreAsync();

            // 自动返回定时器（1秒间隔）
            _autoReturnTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _autoReturnTimer.Tick += OnAutoReturnTick;

            Initialize();
        }

        /// <summary>
        /// 初始化
        /// </summary>
        private void Initialize()
        {
            var student = ExamSession.Instance.CurrentStudent;
            if (student != null)
            {
                StuName = student.StuName ?? "";
                ZkzNum = student.ZNum ?? "";
                SeatNum = student.SeatNum ?? "";
            }

            var config = ExamSession.Instance.SystemConfig;
            if (config != null)
            {
                CurrentMode = config.Model ?? "";
            }

            // 随机延迟 1-3 秒后首次请求成绩（避免所有客户端同时请求）
            var delay = new Random().Next(1000, 3000);
            Task.Delay(delay).ContinueWith(_ =>
            {
                Application.Current.Dispatcher.InvokeAsync(async () =>
                {
                    await PollScoreAsync();
                    if (!_pollStopped)
                    {
                        _pollTimer.Start();
                    }
                });
            });
        }

        /// <summary>
        /// 轮询成绩 — 对应 success.js 的 init()
        /// </summary>
        private async Task PollScoreAsync()
        {
            if (_pollStopped) return;

            try
            {
                var result = await ApiClient.Instance.GetExamPoint(_cts.Token);

                if (result == null) return;

                var code = result.Code;

                // Token 过期或 IP 不匹配
                if (code == "888")
                {
                    StopPolling();
                    _navigateAction("SeatNumber");
                    return;
                }
                if (code == "777")
                {
                    StopPolling();
                    _navigateAction("SeatNumber");
                    return;
                }

                // 更新交卷状态
                if (code == "112")
                {
                    _jiaoJuanType = "2";
                    ExamSession.Instance.JiaoJuanType = "2";
                }
                else
                {
                    _jiaoJuanType = "1";
                    ExamSession.Instance.JiaoJuanType = "1";
                }

                // 处理下一科信息
                UpdateNextSubjectInfo(result.NextKm);

                if (code == "200")
                {
                    // 单科成绩
                    IsLoading = false;
                    IsWaiting = false;
                    HasScore = true;
                    ShowDisclaimer = true;

                    ScoreItems.Clear();
                    if (result.Data != null)
                    {
                        ScoreItems.Add(new ScoreItem
                        {
                            Subject = result.Data.ExamSubject ?? "",
                            Score = result.Data.Defen ?? ""
                        });

                        StuName = result.Data.StuName ?? StuName;
                        ZkzNum = result.Data.ZNum ?? ZkzNum;
                        SeatNum = result.Data.SeatNum ?? SeatNum;
                    }

                    StopPolling();
                    StartAutoReturn();
                    CanContinueNext = HasNextSubject;
                }
                else if (code == "201")
                {
                    // 多科成绩
                    IsLoading = false;
                    IsWaiting = false;
                    HasScore = true;
                    ShowDisclaimer = true;

                    ScoreItems.Clear();
                    if (result.Data?.KemuList != null)
                    {
                        foreach (var item in result.Data.KemuList)
                        {
                            if (item != null && item.Count >= 2)
                            {
                                ScoreItems.Add(new ScoreItem
                                {
                                    Subject = item[0] ?? "",
                                    Score = item[1] ?? ""
                                });
                            }
                        }

                        StuName = result.Data.StuName ?? StuName;
                        ZkzNum = result.Data.ZNum ?? ZkzNum;
                        SeatNum = result.Data.SeatNum ?? SeatNum;
                    }

                    StopPolling();
                    StartAutoReturn();
                    CanContinueNext = HasNextSubject;
                }
                else
                {
                    HandleScoreErrorCode(code);
                }
            }
            catch (Exception ex)
            {
                Logger.Warn("成绩页：轮询成绩失败: " + ex.Message);
            }
        }

        /// <summary>
        /// 处理成绩错误码
        /// </summary>
        private void HandleScoreErrorCode(string code)
        {
            IsLoading = false;
            IsWaiting = true;

            switch (code)
            {
                case "111":
                    WaitingMessage = "有考试未开始";
                    StopPolling();
                    break;
                case "112":
                    WaitingMessage = "等待教师收卷中，请耐心等候...";
                    break;
                case "113":
                    WaitingMessage = "当前模式不显示分数";
                    break;
                case "114":
                    WaitingMessage = "查询非本机IP对应考生的分数";
                    StopPolling();
                    break;
                case "115":
                case "116":
                    WaitingMessage = "当前模式暂不显示分数";
                    break;
                default:
                    WaitingMessage = "正在查询成绩，请稍候...";
                    break;
            }
        }

        /// <summary>
        /// 更新下一科信息 — 对应 success.js 中 nextKm 处理
        /// </summary>
        private void UpdateNextSubjectInfo(NextKemuInfo nextKm)
        {
            if (nextKm != null && !string.IsNullOrEmpty(nextKm.NKemu))
            {
                HasNextSubject = true;
                NextSubjectName = nextKm.NKemu ?? "";
                NextSubjectTime = nextKm.NTime ?? "";
                CanContinueNext = true;
            }
            else if (nextKm != null && !string.IsNullOrEmpty(nextKm.Kemu))
            {
                HasNextSubject = true;
                NextSubjectName = nextKm.Kemu ?? "";
                NextSubjectTime = (nextKm.StartTime ?? "") + " - " + (nextKm.EndTime ?? "");
                CanContinueNext = true;
            }
            else
            {
                HasNextSubject = false;
            }
        }

        private void StopPolling()
        {
            _pollStopped = true;
            _pollTimer.Stop();
        }

        /// <summary>
        /// 启动自动返回倒计时 — 对应 success.js 的 turnIndex()
        /// </summary>
        private void StartAutoReturn()
        {
            var config = ExamSession.Instance.SystemConfig;
            var stopSeconds = config?.ScoreStop ?? 30;
            if (stopSeconds <= 0) stopSeconds = 30;

            AutoReturnSeconds = stopSeconds;
            AutoReturnText = stopSeconds + "秒后自动返回";
            _autoReturnTimer.Start();
        }

        private void OnAutoReturnTick(object sender, EventArgs e)
        {
            if (AutoReturnSeconds <= 0)
            {
                _autoReturnTimer.Stop();
                ContinueNext();
                return;
            }

            AutoReturnSeconds--;
            AutoReturnText = AutoReturnSeconds + "秒后自动返回";
        }

        /// <summary>
        /// 继续下一场考试 — 对应 success.js 的 continuenext()
        /// </summary>
        private void ContinueNext()
        {
            var config = ExamSession.Instance.SystemConfig;

            if (config?.TestType == "1")
            {
                // 允许提前考试模式 → 跳转候考等待页
                ExamSession.Instance.ResetForNextSubject();
                _navigateAction("Waiting");
            }
            else
            {
                if (_jiaoJuanType == "0" || _jiaoJuanType == "2")
                {
                    WaitingMessage = "当前科目尚未交卷，请等待系统管理员收卷后继续下一科目";
                    return;
                }

                // 已交卷 → 跳转座号页
                ExamSession.Instance.Reset();
                _navigateAction("SeatNumber");
            }
        }

        public void Dispose()
        {
            _cts?.Cancel();
            _pollTimer?.Stop();
            _autoReturnTimer?.Stop();
            _cts?.Dispose();
        }
    }
}
