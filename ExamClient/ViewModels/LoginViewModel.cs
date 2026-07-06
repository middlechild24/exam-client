using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using ExamClient.Commands;
using ExamClient.Models;
using ExamClient.Services;
using ExamClient.Utils;
using Newtonsoft.Json.Linq;

namespace ExamClient.ViewModels
{
    /// <summary>
    /// 登录页面 ViewModel
    /// </summary>
    public class LoginViewModel : ViewModelBase, IDisposable
    {
        private readonly Action<string> _navigateAction;
        private CancellationTokenSource _cts;

        #region 绑定属性

        private string _seatNum = "";
        public string SeatNum
        {
            get => _seatNum;
            set => SetProperty(ref _seatNum, value);
        }

        private string _stuName = "";
        public string StuName
        {
            get => _stuName;
            set => SetProperty(ref _stuName, value);
        }

        private string _examNumInput = "";
        public string ExamNumInput
        {
            get => _examNumInput;
            set => SetProperty(ref _examNumInput, value);
        }

        private string _idNumInput = "";
        public string IdNumInput
        {
            get => _idNumInput;
            set => SetProperty(ref _idNumInput, value);
        }

        private bool _isPhotoMode = false;
        public bool IsPhotoMode
        {
            get => _isPhotoMode;
            set => SetProperty(ref _isPhotoMode, value);
        }

        private bool _isVerified = false;
        public bool IsVerified
        {
            get => _isVerified;
            set
            {
                if (SetProperty(ref _isVerified, value))
                {
                    _enterCommand?.RaiseCanExecuteChanged();
                }
            }
        }

        private bool _isLoading = false;
        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                if (SetProperty(ref _isLoading, value))
                {
                    _verifyCommand?.RaiseCanExecuteChanged();
                    _enterCommand?.RaiseCanExecuteChanged();
                }
            }
        }

        private string _statusText = "正在获取考生信息...";
        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        // 考生详情字段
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

        private string _detailStartTime = "";
        public string DetailStartTime { get => _detailStartTime; set => SetProperty(ref _detailStartTime, value); }

        private string _detailEndTime = "";
        public string DetailEndTime { get => _detailEndTime; set => SetProperty(ref _detailEndTime, value); }

        private string _detailExamSite = "";
        public string DetailExamSite { get => _detailExamSite; set => SetProperty(ref _detailExamSite, value); }

        private string _detailPhotoUrl = "";
        public string DetailPhotoUrl { get => _detailPhotoUrl; set => SetProperty(ref _detailPhotoUrl, value); }

        #endregion

        #region 命令

        private readonly RelayCommand _verifyCommand;
        private readonly RelayCommand _enterCommand;
        private readonly RelayCommand _returnCommand;

        public ICommand VerifyCommand => _verifyCommand;
        public ICommand EnterCommand => _enterCommand;
        public ICommand ReturnCommand => _returnCommand;

        #endregion

        private StudentBasicInfo _basicInfo;

        public LoginViewModel(Action<string> navigateAction)
        {
            _navigateAction = navigateAction;
            _cts = new CancellationTokenSource();
            _verifyCommand = new RelayCommand(async _ => await VerifyStudentInfo(), _ => !IsLoading);
            _enterCommand = new RelayCommand(async _ => await EnterExamRoom(), _ => !IsLoading && IsVerified);
            _returnCommand = new RelayCommand(_ => _navigateAction("SeatNumber"));

            LoadBasicInfo();
        }

        /// <summary>
        /// 获取考生基本信息
        /// </summary>
        private async void LoadBasicInfo()
        {
            IsLoading = true;
            StatusText = "正在获取考生信息...";

            try
            {
                Logger.Info("正在获取考生基本信息...");
                var result = await ApiClient.Instance.GetStudentName();
                if (result != null && result.IsSuccess)
                {
                    _basicInfo = result.Data;
                    SeatNum = _basicInfo?.SeatNum ?? "";
                    StuName = _basicInfo?.StuName ?? "";
                    IsPhotoMode = _basicInfo?.TakePho == "on";

                    Logger.Info("考生基本信息获取成功: 座号=" + SeatNum + ", 姓名=" + StuName);

                    if (IsPhotoMode)
                    {
                        StatusText = "请使用摄像头拍照核验";
                    }
                    else
                    {
                        StatusText = "";
                    }
                }
                else
                {
                    var code = result?.Code ?? "null";
                    Logger.Warn("考生基本信息获取失败: " + code);
                    StatusText = "获取考生信息失败，请确认座号已设置";

                    if (code == "301")
                    {
                        StatusText = "当前座号无对应考生信息";
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error("获取考生基本信息异常", ex);
                StatusText = "网络连接失败，请检查服务器是否启动";
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// 核对考生信息
        /// </summary>
        private async Task VerifyStudentInfo()
        {
            var examNum = ExamNumInput?.Trim() ?? "";
            var idNum = IdNumInput?.Trim() ?? "";
            var seatNum = SeatNum;

            if (string.IsNullOrEmpty(seatNum))
            {
                StatusText = "当前考试机未绑定座位号，请联系管理员";
                return;
            }

            if (string.IsNullOrEmpty(examNum) || string.IsNullOrEmpty(idNum))
            {
                StatusText = "请输入准考证号和身份证号";
                return;
            }

            IsLoading = true;
            StatusText = "正在核对信息...";

            try
            {
                Logger.Info("核对考生信息: 准考证号=" + examNum);
                var result = await ApiClient.Instance.GetStudentDetailInfo(idNum, examNum, seatNum, _cts.Token);

                if (result != null)
                {
                    var code = result["code"]?.ToString();

                    if (code == "200")
                    {
                        var data = result["data"];
                        if (data != null)
                        {
                            // 显示考生详情
                            DetailName = data["stuName"]?.ToString() ?? "";
                            DetailSeatNum = data["seatNum"]?.ToString() ?? "";
                            DetailSubject = data["examSubject"]?.ToString() ?? "";
                            DetailGrade = data["grade"]?.ToString() ?? "";
                            DetailWorkType = data["worktype"]?.ToString() ?? "";
                            DetailExamNum = data["znum"]?.ToString() ?? "";
                            DetailIdNum = data["idNum"]?.ToString() ?? "";
                            DetailStartTime = data["startTime"]?.ToString() ?? "";
                            DetailEndTime = data["endTime"]?.ToString() ?? "";
                            DetailExamSite = data["examSite"]?.ToString() ?? "";
                            DetailPhotoUrl = data["image"]?.ToString() ?? "";

                            IsVerified = true;
                            StatusText = "";

                            // 保存考生信息到会话
                            ExamSession.Instance.CurrentStudent = new StudentInfo
                            {
                                Zid = data["zid"]?.ToString(),
                                StuName = DetailName,
                                SeatNum = DetailSeatNum,
                                ExamSubject = DetailSubject,
                                Grade = DetailGrade,
                                WorkType = DetailWorkType,
                                WorkCode = data["workcode"]?.ToString(),
                                ZNum = DetailExamNum,
                                IdNum = DetailIdNum,
                                StartTime = DetailStartTime,
                                EndTime = DetailEndTime,
                                ExamSite = DetailExamSite,
                                Image = DetailPhotoUrl
                            };

                            Logger.Info("考生核对成功: " + DetailName);

                            // 获取 token
                            await GetAndSaveToken(idNum, data["zid"]?.ToString());
                        }
                    }
                    else
                    {
                        // 核对失败：清空表单和详情，留在当前页
                        ExamNumInput = "";
                        IdNumInput = "";
                        ClearDetails();
                        IsVerified = false;
                        StatusText = GetVerifyErrorMessage(code, result["message"]?.ToString());
                        Logger.Warn("考生核对失败: " + code);
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error("核对考生信息异常", ex);
                StatusText = "网络连接失败，请检查服务器是否启动";
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// 获取并保存 token
        /// </summary>
        private async Task GetAndSaveToken(string zcard, string stuid)
        {
            try
            {
                var tokenResult = await ApiClient.Instance.GetAuthToken(zcard, stuid, _cts.Token);
                if (tokenResult != null && !string.IsNullOrEmpty(tokenResult.Token))
                {
                    AuthService.Instance.SaveToken(tokenResult.Token);
                    Logger.Info("Token 获取成功");
                }
            }
            catch (Exception ex)
            {
                Logger.Error("获取 Token 异常", ex);
            }
        }

        /// <summary>
        /// 进入考场
        /// </summary>
        private async Task EnterExamRoom()
        {
            IsLoading = true;
            StatusText = "正在进入考场...";

            try
            {
                var token = AuthService.Instance.Token;
                if (string.IsNullOrEmpty(token))
                {
                    _navigateAction("Login");
                    return;
                }

                var examNum = ExamNumInput?.Trim() ?? "";
                var idNum = IdNumInput?.Trim() ?? "";
                var seatNum = SeatNum;

                Logger.Info("进入考场: 准考证号=" + examNum);
                var result = await ApiClient.Instance.SaveLoginIP(idNum, examNum, seatNum, _cts.Token);

                if (result != null)
                {
                    var code = result["code"]?.ToString();

                    if (code == "200")
                    {
                        Logger.Info("进入考场成功");
                        // 已交卷预检：直接跳成绩页，避免先渲染候考页造成闪烁
                        bool alreadySubmitted = false;
                        try
                        {
                            var paper = await ApiClient.Instance.GetPaperInfo(_cts.Token);
                            if (paper != null && paper.IsSuccess && !string.IsNullOrEmpty(paper.StuEndTime))
                            {
                                alreadySubmitted = true;
                            }
                        }
                        catch (Exception ex)
                        {
                            Logger.Error("进入考场-交卷预检异常", ex);
                        }
                        if (alreadySubmitted)
                        {
                            Logger.Info("考生已交卷，直接跳转成绩页");
                            _navigateAction("Result");
                        }
                        else
                        {
                            _navigateAction("Waiting");
                        }
                    }
                    else
                    {
                        StatusText = GetEnterErrorMessage(code);
                        Logger.Warn("进入考场失败: " + code);
                    }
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

        private string GetVerifyErrorMessage(string code, string message)
        {
            switch (code)
            {
                case "111": return "请输入准考证号和身份证号";
                case "112": return "当前电脑未设置座位号";
                case "113": return message ?? "未到考试时间";
                case "114": return "考试时间冲突，请联系管理员核对考试时间";
                case "115": return "考试已结束";
                case "300": return "身份证号或准考证号输入错误";
                case "301": return "当前座号无对应考生信息";
                default: return "身份证号或准考证号输入错误，请核对后重新输入";
            }
        }

        private string GetEnterErrorMessage(string code)
        {
            switch (code)
            {
                case "302": return "IP已存在，该IP已登录过考生";
                case "333": return "未发现试卷信息，请耐心等候";
                case "334": return "尚未开考，请耐心等候";
                case "888": return "登录超时，请重新核对信息";
                default: return "进入考场失败，请稍后重试";
            }
        }

        /// <summary>
        /// 清空考生详情区域
        /// </summary>
        private void ClearDetails()
        {
            DetailName = "";
            DetailSeatNum = "";
            DetailSubject = "";
            DetailGrade = "";
            DetailWorkType = "";
            DetailExamNum = "";
            DetailIdNum = "";
            DetailStartTime = "";
            DetailEndTime = "";
            DetailExamSite = "";
            DetailPhotoUrl = "";
        }

        public void Dispose()
        {
            _cts?.Cancel();
            _cts?.Dispose();
        }
    }
}
