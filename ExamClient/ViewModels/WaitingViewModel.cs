using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;
using ExamClient.Commands;
using ExamClient.Models;
using ExamClient.Services;
using ExamClient.Utils;

namespace ExamClient.ViewModels
{
    /// <summary>
    /// 候考等待页面 ViewModel — 对应原 4.js
    /// 功能：获取试卷、倒计时、考场须知确认、心跳同步
    /// </summary>
    public class WaitingViewModel : ViewModelBase, IDisposable
    {
        private readonly Action<string> _navigateAction;
        private readonly DispatcherTimer _countdownTimer;
        private readonly DispatcherTimer _heartbeatTimer;
        private CancellationTokenSource _cts;

        #region 绑定属性

        private string _systemTitle = "";
        public string SystemTitle
        {
            get => _systemTitle;
            set => SetProperty(ref _systemTitle, value);
        }

        // 学生信息
        private string _studentPhotoUrl = "";
        public string StudentPhotoUrl
        {
            get => _studentPhotoUrl;
            set => SetProperty(ref _studentPhotoUrl, value);
        }

        private string _detailName = "";
        public string DetailName { get => _detailName; set => SetProperty(ref _detailName, value); }

        private string _detailSeatNum = "";
        public string DetailSeatNum { get => _detailSeatNum; set => SetProperty(ref _detailSeatNum, value); }

        private string _detailSubject = "";
        public string DetailSubject { get => _detailSubject; set => SetProperty(ref _detailSubject, value); }

        private string _detailGrade = "";
        public string DetailGrade { get => _detailGrade; set => SetProperty(ref _detailGrade, value); }

        private string _detailWorkType = "";
        public string DetailWorkType { get => _detailWorkType; set => SetProperty(ref _detailWorkType, value); }

        private string _detailExamNum = "";
        public string DetailExamNum { get => _detailExamNum; set => SetProperty(ref _detailExamNum, value); }

        private string _detailIdNum = "";
        public string DetailIdNum { get => _detailIdNum; set => SetProperty(ref _detailIdNum, value); }

        private string _detailExamSite = "";
        public string DetailExamSite { get => _detailExamSite; set => SetProperty(ref _detailExamSite, value); }

        // 倒计时
        private string _countdownText = "00:00:00";
        public string CountdownText
        {
            get => _countdownText;
            set => SetProperty(ref _countdownText, value);
        }

        private bool _countdownVisible = true;
        public bool CountdownVisible
        {
            get => _countdownVisible;
            set => SetProperty(ref _countdownVisible, value);
        }

        // 已开考/可进入提示（无倒计时时显示）
        private bool _examStartedVisible = false;
        public bool ExamStartedVisible
        {
            get => _examStartedVisible;
            set => SetProperty(ref _examStartedVisible, value);
        }

        private string _examStartedText = "";
        public string ExamStartedText
        {
            get => _examStartedText;
            set => SetProperty(ref _examStartedText, value);
        }

        private bool _isCountdownZero = true;
        public bool IsCountdownZero
        {
            get => _isCountdownZero;
            set
            {
                if (SetProperty(ref _isCountdownZero, value))
                {
                    OnPropertyChanged(nameof(EnterExamVisible));
                    _enterExamCommand?.RaiseCanExecuteChanged();
                }
            }
        }

        // 状态控制
        private bool _isRulesAcknowledged = false;
        public bool IsRulesAcknowledged
        {
            get => _isRulesAcknowledged;
            set
            {
                if (SetProperty(ref _isRulesAcknowledged, value))
                {
                    OnPropertyChanged(nameof(EnterExamVisible));
                    _enterExamCommand?.RaiseCanExecuteChanged();
                }
            }
        }

        private bool _isLoading = true;
        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        private string _statusText = "正在获取试卷信息...";
        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        /// <summary>
        /// 倒计时归零且已勾选"我已阅读"时，显示进入考场按钮
        /// </summary>
        public bool EnterExamVisible => IsCountdownZero && IsRulesAcknowledged && !IsLoading;

        #endregion

        #region 命令

        private readonly RelayCommand _enterExamCommand;
        public ICommand EnterExamCommand => _enterExamCommand;

        #endregion

        private PaperInfo _paperInfo;
        private long _remainingSeconds;

        public WaitingViewModel(Action<string> navigateAction)
        {
            _navigateAction = navigateAction;
            _cts = new CancellationTokenSource();

            _enterExamCommand = new RelayCommand(async _ => await EnterExamAsync(), _ => EnterExamVisible);

            _countdownTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _countdownTimer.Tick += OnCountdownTick;

            _heartbeatTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(27) };
            _heartbeatTimer.Tick += async (s, e) => await SendHeartbeatAsync();

            Initialize();
        }

        /// <summary>
        /// 初始化 — 加载学生信息，获取试卷
        /// </summary>
        private void Initialize()
        {
            // 填充学生信息
            var student = ExamSession.Instance.CurrentStudent;
            if (student != null)
            {
                DetailName = student.StuName ?? "";
                DetailSeatNum = student.SeatNum ?? "";
                DetailSubject = student.ExamSubject ?? "";
                DetailGrade = student.Grade ?? "";
                DetailWorkType = student.WorkType ?? "";
                DetailExamNum = student.ZNum ?? "";
                DetailIdNum = student.IdNum ?? "";
                DetailExamSite = student.ExamSite ?? "";
                StudentPhotoUrl = student.Image ?? "";
            }

            // 系统标题（配置缺失时也兜底，避免标题栏空白）
            SystemTitle = ExamSession.Instance.SystemConfig?.SystemTitle ?? "鼎星在线考试系统";

            // 获取试卷信息
            LoadPaperInfo();
        }

        /// <summary>
        /// 获取试卷信息 — 对应 4.js 的 initpaper()
        /// </summary>
        private async void LoadPaperInfo()
        {
            IsLoading = true;
            StatusText = "正在获取试卷信息...";

            try
            {
                Logger.Info("候考页：正在获取试卷信息...");
                var result = await ApiClient.Instance.GetPaperInfo(_cts.Token);

                if (result == null)
                {
                    StatusText = "获取试卷信息失败，请稍后重试";
                    IsLoading = false;
                    return;
                }

                var code = result.Code;

                if (code == "200")
                {
                    _paperInfo = result.Data;
                    ExamSession.Instance.CurrentPaper = _paperInfo;
                    ExamSession.Instance.LastPaperResponse = result;

                    // 更新学生信息（试卷响应可能包含更新后的学生数据）
                    if (_paperInfo?.StuInfo != null)
                    {
                        var stu = _paperInfo.StuInfo;
                        DetailName = stu.StuName ?? DetailName;
                        DetailSeatNum = stu.SeatNum ?? DetailSeatNum;
                        DetailSubject = stu.ExamSubject ?? DetailSubject;
                        DetailGrade = stu.Grade ?? DetailGrade;
                        DetailWorkType = stu.WorkType ?? DetailWorkType;
                        DetailExamNum = stu.ZNum ?? DetailExamNum;
                        DetailIdNum = stu.IdNum ?? DetailIdNum;
                        DetailExamSite = stu.ExamSite ?? DetailExamSite;
                        StudentPhotoUrl = stu.Image ?? StudentPhotoUrl;

                        // 更新会话中的学生信息
                        ExamSession.Instance.CurrentStudent = stu;
                    }

                    // 检查考试是否已结束
                    // 后端可能不返回 toEndTime（注释掉了），此时用试卷数据中的结束时间判断
                    bool examEnded = false;
                    if (result.ToEndTime > 0)
                    {
                        // 后端返回了 toEndTime，直接判断
                        examEnded = result.ToEndTime < 1;
                    }
                    // 如果后端未返回 toEndTime，不判断为已结束（让用户进入候考页等待）

                    if (examEnded)
                    {
                        Logger.Info("候考页：考试已结束，跳转成绩页");
                        _navigateAction("Result");
                        return;
                    }

                    // 检查考生是否已交卷
                    if (!string.IsNullOrEmpty(result.StuEndTime))
                    {
                        Logger.Info("候考页：考生已交卷，跳转成绩页");
                        _navigateAction("Result");
                        return;
                    }

                    // 检查考生是否正在考试（已开始但未交卷）
                    if (!string.IsNullOrEmpty(result.StuStartTime))
                    {
                        Logger.Info("候考页：考生正在考试中，直接进入考场");
                        ExamSession.Instance.RemainingSeconds = (int)(result.ToEndTime / 1000);
                        await StartExamAsync();
                        return;
                    }

                    // 处理倒计时
                    HandleCountdown(result.ToStareTime);

                    // 启动心跳
                    _heartbeatTimer.Start();

                    IsLoading = false;
                    StatusText = "";
                }
                else
                {
                    HandlePaperErrorCode(code);
                }
            }
            catch (Exception ex)
            {
                Logger.Error("候考页：获取试卷信息异常", ex);
                StatusText = "网络连接失败，请检查服务器是否启动";
                IsLoading = false;
            }
        }

        /// <summary>
        /// 处理倒计时 — 对应 4.js 的 timers()
        /// </summary>
        private void HandleCountdown(long? toStareTime)
        {
            if (toStareTime == null)
            {
                // 允许提前进入考场
                _remainingSeconds = 0;
                IsCountdownZero = true;
                CountdownText = "00:00:00";
                CountdownVisible = false;
                ExamStartedText = "可以进入考场了，请阅读下方考试须知，勾选「我已阅读」后进入考场";
                ExamStartedVisible = true;
                OnPropertyChanged(nameof(EnterExamVisible));
                Logger.Info("候考页：允许提前进入考场");
                return;
            }

            var totalSeconds = toStareTime.Value / 1000;

            if (totalSeconds <= 0)
            {
                // 开考时间已过
                _remainingSeconds = 0;
                IsCountdownZero = true;
                CountdownText = "00:00:00";
                CountdownVisible = false;
                ExamStartedText = "考试已经开始，请阅读下方考试须知，勾选「我已阅读」后进入考场";
                ExamStartedVisible = true;
                OnPropertyChanged(nameof(EnterExamVisible));
                Logger.Info("候考页：开考时间已过");
            }
            else
            {
                // 正常倒计时
                _remainingSeconds = totalSeconds;
                IsCountdownZero = false;
                ExamStartedVisible = false;
                UpdateCountdownText();
                _countdownTimer.Start();
                Logger.Info("候考页：倒计时 " + totalSeconds + " 秒");
            }
        }

        /// <summary>
        /// 处理获取试卷的错误码 — 对应 4.js 中各 code 分支
        /// </summary>
        private void HandlePaperErrorCode(string code)
        {
            IsLoading = false;

            switch (code)
            {
                case "777":
                    Logger.Warn("候考页：IP与座位号不匹配 (777)");
                    StatusText = "当前IP对应的座位号与考生登录的座位号不一致";
                    _navigateAction("SeatNumber");
                    break;
                case "666":
                case "601":
                case "602":
                case "603":
                case "333":
                case "701":
                    Logger.Warn("候考页：试卷错误码 " + code);
                    StatusText = GetErrorMessage(code);
                    _navigateAction("Login");
                    break;
                default:
                    Logger.Warn("候考页：未登录或超时，错误码 " + code);
                    StatusText = "您还未登录或登录超时，请重新登录";
                    _navigateAction("Login");
                    break;
            }
        }

        private string GetErrorMessage(string code)
        {
            switch (code)
            {
                case "666": return "当前IP对应的座位号与考生登录的座位号不一致";
                case "601": return "当前考试授权失败，不允许考试";
                case "602": return "当前考试未授权开考，不允许考试";
                case "603": return "不是当天考试的试卷，请在试卷考试当天登录";
                case "333": return "您当前登录信息正确，但未发现试卷信息，请稍等";
                case "701": return "开考已授权成功，但您没有试卷，请及时联系监考人员";
                default: return "获取试卷信息失败";
            }
        }

        /// <summary>
        /// 倒计时每秒触发 — 对应 4.js 的 timer setInterval
        /// </summary>
        private void OnCountdownTick(object sender, EventArgs e)
        {
            if (_remainingSeconds <= 0)
            {
                _countdownTimer.Stop();
                _remainingSeconds = 0;
                CountdownText = "00:00:00";
                IsCountdownZero = true;
                OnPropertyChanged(nameof(EnterExamVisible));
                _enterExamCommand?.RaiseCanExecuteChanged();

                if (IsRulesAcknowledged)
                {
                    // 自动进入考场
                    _ = EnterExamAsync();
                }
                else
                {
                    StatusText = "考试已经开始，请尽快阅读考试须知，勾选我已阅读后进入考场";
                }
                return;
            }

            _remainingSeconds--;
            UpdateCountdownText();

            // 离考试开始5分钟时提醒
            if (_remainingSeconds == 300)
            {
                StatusText = "离考试开始还有5分钟，请抓紧时间准备";
            }
        }

        /// <summary>
        /// 更新倒计时显示文本 — 格式 HH:MM:SS
        /// </summary>
        private void UpdateCountdownText()
        {
            var total = (int)_remainingSeconds;
            var hours = total / 3600;
            var minutes = (total % 3600) / 60;
            var seconds = total % 60;
            CountdownText = $"{hours:D2}:{minutes:D2}:{seconds:D2}";
        }

        /// <summary>
        /// 心跳请求 — 对应 4.js 的 getServerTime()
        /// </summary>
        private async Task SendHeartbeatAsync()
        {
            try
            {
                var student = ExamSession.Instance.CurrentStudent;
                var result = await ApiClient.Instance.PushOnlineTime(
                    student?.Zid ?? "",
                    student?.WorkCode ?? "",
                    "4",
                    _cts.Token);

                if (result == null) return;

                if (result.Code == "112")
                {
                    Logger.Warn("候考页：心跳返回112，考试已结束");
                    StatusText = "当前考试已经结束";
                    return;
                }

                if (result.Code == "405")
                {
                    Logger.Warn("候考页：心跳返回405，IP变化");
                    _navigateAction("SeatNumber");
                    return;
                }

                // 同步服务器倒计时
                var serverSeconds = result.ToStareTime / 1000;

                _countdownTimer.Stop();

                if (serverSeconds <= 0)
                {
                    _remainingSeconds = 0;
                    IsCountdownZero = true;
                    CountdownText = "00:00:00";
                    OnPropertyChanged(nameof(EnterExamVisible));
                    _enterExamCommand?.RaiseCanExecuteChanged();

                    if (IsRulesAcknowledged)
                    {
                        _ = EnterExamAsync();
                    }
                }
                else
                {
                    _remainingSeconds = serverSeconds;
                    IsCountdownZero = false;
                    UpdateCountdownText();
                    _countdownTimer.Start();
                }
            }
            catch (Exception ex)
            {
                Logger.Warn("候考页：心跳请求失败: " + ex.Message);
            }
        }

        /// <summary>
        /// 进入考场（勾选我已阅读 + 倒计时归零） — 对应 4.js 的 waitshow()/intotests()
        /// </summary>
        private async Task EnterExamAsync()
        {
            if (!IsRulesAcknowledged)
            {
                StatusText = "请认真阅读考试须知并勾选我已阅读";
                return;
            }

            await StartExamAsync();
        }

        /// <summary>
        /// 记录开考时间并导航到考试页 — 对应 4.js 的 showKs()
        /// </summary>
        private async Task StartExamAsync()
        {
            IsLoading = true;
            StatusText = "正在进入考场...";

            try
            {
                var student = ExamSession.Instance.CurrentStudent;
                var result = await ApiClient.Instance.SaveStartExamTime(
                    student?.ExamSubject ?? "",
                    _cts.Token);

                if (result != null && result["code"]?.ToString() == "200")
                {
                    // 更新考试结束时间（提前考试时服务器可能返回新时间）
                    var toEndTime = result["toEndTime"];
                    if (toEndTime != null)
                    {
                        var seconds = (long)toEndTime / 1000;
                        ExamSession.Instance.RemainingSeconds = (int)seconds;
                    }

                    Logger.Info("候考页：进入考场成功");
                    _navigateAction("Exam");
                }
                else
                {
                    Logger.Warn("候考页：记录开考时间失败，跳转登录页");
                    _navigateAction("Login");
                }
            }
            catch (Exception ex)
            {
                Logger.Error("候考页：进入考场异常", ex);
                await Task.Delay(new Random().Next(1000, 3000));
                _navigateAction("Login");
            }
        }

        public void Dispose()
        {
            _cts?.Cancel();
            _countdownTimer?.Stop();
            _heartbeatTimer?.Stop();
            _cts?.Dispose();
        }
    }
}
