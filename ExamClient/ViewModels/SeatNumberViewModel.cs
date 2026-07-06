using System;
using System.Text.RegularExpressions;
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
    /// 座号页面 ViewModel
    /// </summary>
    public class SeatNumberViewModel : ViewModelBase, IDisposable
    {
        private readonly Action<string> _navigateAction;
        private CancellationTokenSource _cts;

        #region 绑定属性

        private string _title = "鼎星在线考试系统";
        public string Title
        {
            get => _title;
            set => SetProperty(ref _title, value);
        }

        private bool _hasSeatNumber = false;
        public bool HasSeatNumber
        {
            get => _hasSeatNumber;
            set => SetProperty(ref _hasSeatNumber, value);
        }

        private string _seatNumberText = "";
        public string SeatNumberText
        {
            get => _seatNumberText;
            set => SetProperty(ref _seatNumberText, value);
        }

        private string _seatInput = "";
        public string SeatInput
        {
            get => _seatInput;
            set => SetProperty(ref _seatInput, value);
        }

        private string _statusText = "正在获取座号...";
        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        private bool _isLoading = false;
        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                if (SetProperty(ref _isLoading, value))
                {
                    (_saveCommand as RelayCommand)?.RaiseCanExecuteChanged();
                    (_enterCommand as RelayCommand)?.RaiseCanExecuteChanged();
                    (_refreshCommand as RelayCommand)?.RaiseCanExecuteChanged();
                }
            }
        }

        #endregion

        #region 命令

        private readonly RelayCommand _saveCommand;
        private readonly RelayCommand _enterCommand;
        private readonly RelayCommand _refreshCommand;

        public ICommand SaveCommand => _saveCommand;
        public ICommand EnterCommand => _enterCommand;
        public ICommand RefreshCommand => _refreshCommand;

        #endregion

        private DispatcherTimer _pollTimer;
        private DispatcherTimer _initTimer;
        private bool _isRequesting = false;

        public SeatNumberViewModel(Action<string> navigateAction)
        {
            _navigateAction = navigateAction;
            _cts = new CancellationTokenSource();
            _saveCommand = new RelayCommand(async _ => await SaveSeatNumber(), _ => !IsLoading);
            _enterCommand = new RelayCommand(async _ => await EnterExam(), _ => !IsLoading);
            _refreshCommand = new RelayCommand(_ => LoadSeatNumber(), _ => !IsLoading);

            StartLoadSeat();
        }

        /// <summary>
        /// 启动座号加载（随机延迟 + 轮询）
        /// </summary>
        private void StartLoadSeat()
        {
            var random = new Random();
            var delay = random.Next(1000, 3000);

            _initTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(delay) };
            _initTimer.Tick += (s, e) =>
            {
                _initTimer.Stop();
                LoadSeatNumber();
            };
            _initTimer.Start();

            int pollInterval = 20000;
            int configInterval;
            if (int.TryParse(System.Configuration.ConfigurationManager.AppSettings["SeatPollInterval"], out configInterval))
            {
                pollInterval = configInterval * 1000;
            }

            _pollTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(pollInterval) };
            _pollTimer.Tick += (s, e) => LoadSeatNumber();
            _pollTimer.Start();
        }

        /// <summary>
        /// 获取座号
        /// </summary>
        public async void LoadSeatNumber()
        {
            if (_isRequesting) return;
            _isRequesting = true;
            IsLoading = true;

            try
            {
                Logger.Info("正在获取座号...");
                var result = await ApiClient.Instance.GetSeatNumber(_cts.Token);
                if (result != null && result.IsSuccess)
                {
                    Logger.Info("座号获取成功: " + result.Data.Number);
                    SeatNumberText = result.Data.Number.ToString();
                    HasSeatNumber = true;
                    StatusText = "";
                    ExamSession.Instance.CurrentSeat = result.Data;
                }
                else
                {
                    var code = result?.Code ?? "null";
                    Logger.Warn("座号未获取，错误码: " + code);
                    HasSeatNumber = false;
                    StatusText = "请输入座位号";
                }
            }
            catch (Exception ex)
            {
                Logger.Error("获取座号异常", ex);
                HasSeatNumber = false;
                StatusText = "网络连接失败，请检查服务器是否启动";
            }
            finally
            {
                _isRequesting = false;
                IsLoading = false;
            }
        }

        /// <summary>
        /// 保存座号
        /// </summary>
        private async Task SaveSeatNumber()
        {
            var seatNum = SeatInput?.Trim() ?? "";

            if (!IsPositiveInteger(seatNum))
            {
                StatusText = "录入的座号必须为非零正整数";
                return;
            }

            IsLoading = true;
            StatusText = "正在保存...";

            try
            {
                Logger.Info("保存座号: " + seatNum);
                var result = await ApiClient.Instance.SaveSeatNumber(seatNum, _cts.Token);
                if (result != null)
                {
                    if (result.IsSuccess)
                    {
                        Logger.Info("座号保存成功");
                        StatusText = "座号保存成功";
                        LoadSeatNumber();
                    }
                    else
                    {
                        string msg = GetSaveErrorMessage(result.Code);
                        Logger.Warn("座号保存失败: " + msg);
                        StatusText = msg;
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error("保存座号异常", ex);
                StatusText = "网络连接失败，请检查服务器是否启动";
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// 进入考场
        /// </summary>
        private async Task EnterExam()
        {
            IsLoading = true;
            StatusText = "正在验证...";

            try
            {
                var token = AuthService.Instance.Token;
                if (string.IsNullOrEmpty(token))
                {
                    _navigateAction("Login");
                    return;
                }

                var result = await ApiClient.Instance.DealLoginAgain(_cts.Token);
                if (result != null && result.IsSuccess)
                {
                    var data = result.Data;
                    if (data == null || data.StuIp == null)
                    {
                        _navigateAction("Login");
                    }
                    else if (data.StuStart != null && data.StuEnd == null)
                    {
                        _navigateAction("Waiting");
                    }
                    else if (data.StuEnd != null)
                    {
                        _navigateAction("Login");
                    }
                    else
                    {
                        _navigateAction("Waiting");
                    }
                }
                else if (result?.Code == "777")
                {
                    StatusText = "当前IP与考生登录的座位号不一致";
                }
                else
                {
                    _navigateAction("Login");
                }
            }
            catch (Exception ex)
            {
                Logger.Error("进入考场异常", ex);
                StatusText = "网络连接失败，请检查服务器是否启动";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private bool IsPositiveInteger(string str)
        {
            return !string.IsNullOrEmpty(str) && Regex.IsMatch(str, @"^[1-9]\d*$");
        }

        private string GetSaveErrorMessage(string code)
        {
            switch (code)
            {
                case "314": return "座号必须为非零正整数";
                case "302": return "当前座号已存在，请重新输入";
                case "401": return "数据库异常，请联系管理员";
                case "313": return "未插入加密锁";
                default: return "保存失败，请稍后重试";
            }
        }

        public void Dispose()
        {
            _cts?.Cancel();
            _pollTimer?.Stop();
            _pollTimer = null;
            _initTimer?.Stop();
            _initTimer = null;
            _cts?.Dispose();
        }
    }
}
