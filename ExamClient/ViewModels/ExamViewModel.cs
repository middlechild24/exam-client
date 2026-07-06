using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using ExamClient.Commands;
using ExamClient.Models;
using ExamClient.Services;
using ExamClient.Services.Exam;
using ExamClient.Utils;

namespace ExamClient.ViewModels
{
    /// <summary>
    /// 答题页面 ViewModel（重构版 — P0-2 拆分）
    /// 倒计时/心跳 → ExamCountdownService
    /// 答案提交/交卷 → ExamSubmissionService
    /// 翻题/题号板 → ExamNavigationService
    /// </summary>
    public class ExamViewModel : ViewModelBase, IDisposable
    {
        private readonly IExamSession _session;
        private readonly Action<string> _navigateAction;
        private readonly ExamNavigationService _navigation;
        private readonly ExamSubmissionService _submission;
        private readonly ExamCountdownService _countdown;
        private CancellationTokenSource _cts;

        public ExamViewModel(Action<string> navigateAction, IExamSession session = null)
        {
            _navigateAction = navigateAction;
            _session = session ?? ExamSession.Instance;
            _cts = new CancellationTokenSource();

            _navigation = new ExamNavigationService(_session);
            _submission = new ExamSubmissionService(_session);
            _countdown = new ExamCountdownService(_session);

            _submission.SetCancellationToken(_cts);
            _countdown.SetCancellationToken(_cts);

            _previousCommand = new RelayCommand(_ => GoToPrevious(), _ => CanNavigate && CurrentIndex > 0);
            _nextCommand = new RelayCommand(_ => GoToNext(), _ => CanNavigate && CurrentIndex < _questions?.Count - 1);
            _submitAnswerCommand = new RelayCommand(async _ => await SubmitCurrentAnswer(), _ => CanSubmit && !IsSubmitting && IsAnswerModified);
            _showTitleCommand = new RelayCommand(param => JumpToQuestion(param?.ToString()));
            _checkUnansweredCommand = new RelayCommand(_ => CheckUnanswered());
            _submitPaperCommand = new RelayCommand(_ => StartSubmitPaper());
            _finalConfirmCommand = new RelayCommand(async _ => await FinalSubmitPaper());
            _closeDialogCommand = new RelayCommand(_ => CloseAllDialogs());

            // 倒计时事件订阅
            _countdown.CountdownTextChanged += text => CountdownText = text;
            _countdown.ExamTimeUp += OnExamTimeUp;
            _countdown.WarningEvent += msg => StatusText = msg;

            Initialize();
        }

        #region 绑定属性

        private string _headerTitle = "";
        public string HeaderTitle
        {
            get => _headerTitle;
            set => SetProperty(ref _headerTitle, value);
        }

        private string _countdownText = "00:00";
        public string CountdownText
        {
            get => _countdownText;
            set => SetProperty(ref _countdownText, value);
        }

        private bool _isCountdownWarning = false;
        public bool IsCountdownWarning
        {
            get => _isCountdownWarning;
            set => SetProperty(ref _isCountdownWarning, value);
        }

        private string _stuName = "";
        public string StuName
        {
            get => _stuName;
            set => SetProperty(ref _stuName, value);
        }

        private string _stuExamSubject = "";
        public string StuExamSubject
        {
            get => _stuExamSubject;
            set => SetProperty(ref _stuExamSubject, value);
        }

        private string _stuExamNum = "";
        public string StuExamNum
        {
            get => _stuExamNum;
            set => SetProperty(ref _stuExamNum, value);
        }

        private string _stuSeatNum = "";
        public string StuSeatNum
        {
            get => _stuSeatNum;
            set => SetProperty(ref _stuSeatNum, value);
        }

        private string _stuWorkType = "";
        public string StuWorkType
        {
            get => _stuWorkType;
            set => SetProperty(ref _stuWorkType, value);
        }

        private string _stuGrade = "";
        public string StuGrade
        {
            get => _stuGrade;
            set => SetProperty(ref _stuGrade, value);
        }

        private string _studentPhotoUrl = "";
        public string StudentPhotoUrl
        {
            get => _studentPhotoUrl;
            set => SetProperty(ref _studentPhotoUrl, value);
        }

        private string _paperName = "";
        public string PaperName
        {
            get => _paperName;
            set => SetProperty(ref _paperName, value);
        }

        private string _gradeText = "";
        public string GradeText
        {
            get => _gradeText;
            set => SetProperty(ref _gradeText, value);
        }

        private QuestionItem _currentQuestion;
        public QuestionItem CurrentQuestion
        {
            get => _currentQuestion;
            set
            {
                if (SetProperty(ref _currentQuestion, value))
                {
                    OnPropertyChanged(nameof(QuestionTypeText));
                    OnPropertyChanged(nameof(QuestionScoreText));
                    OnPropertyChanged(nameof(QuestionHintText));
                    OnPropertyChanged(nameof(CurrentQuestionStem));
                    UpdateCurrentHighlight();
                    UpdateAnswerState();
                }
            }
        }

        private int _currentIndex = 0;
        public int CurrentIndex
        {
            get => _currentIndex;
            set => SetProperty(ref _currentIndex, value);
        }

        private int _totalQuestions = 0;
        public int TotalQuestions
        {
            get => _totalQuestions;
            set => SetProperty(ref _totalQuestions, value);
        }

        public string QuestionTypeText => _currentQuestion?.TitleTypeText ?? "";
        public string QuestionScoreText => GetQuestionScoreText();

        public string QuestionHintText
        {
            get
            {
                var t = _currentQuestion?.TitleTypeText;
                return string.IsNullOrEmpty(t) ? "" : $"该题目为{t}，请选择你认为正确的答案！";
            }
        }

        public string CurrentQuestionStem
        {
            get
            {
                if (_currentQuestion == null) return "";
                var no = _navigation.GetPerTypeNumber(_currentIndex);
                return $"{no}、{_currentQuestion.Title}";
            }
        }

        private void UpdateCurrentHighlight()
        {
            _navigation.UpdateCurrentHighlight(
                _currentQuestion?.TitleId,
                JudgeNumbers, SingleChoiceNumbers, MultiChoiceNumbers);
        }

        private string _selectedAnswer = "";
        public string SelectedAnswer
        {
            get => _selectedAnswer;
            set
            {
                if (SetProperty(ref _selectedAnswer, value))
                {
                    IsAnswerModified = value != _originalAnswer;
                    UpdateButtonStates();
                }
            }
        }

        private ObservableCollection<CheckBoxItem> _multiSelectOptions = new ObservableCollection<CheckBoxItem>();
        public ObservableCollection<CheckBoxItem> MultiSelectOptions
        {
            get => _multiSelectOptions;
            set => SetProperty(ref _multiSelectOptions, value);
        }

        private string _originalAnswer = "";
        private bool _isAnswerModified = false;
        public bool IsAnswerModified
        {
            get => _isAnswerModified;
            set => SetProperty(ref _isAnswerModified, value);
        }

        private bool _canNavigate = true;
        public bool CanNavigate
        {
            get => _canNavigate;
            set
            {
                if (SetProperty(ref _canNavigate, value))
                {
                    _previousCommand?.RaiseCanExecuteChanged();
                    _nextCommand?.RaiseCanExecuteChanged();
                }
            }
        }

        private bool _canSubmit = false;
        public bool CanSubmit
        {
            get => _canSubmit;
            set
            {
                if (SetProperty(ref _canSubmit, value))
                {
                    _submitAnswerCommand?.RaiseCanExecuteChanged();
                }
            }
        }

        private bool _isSubmitting = false;
        public bool IsSubmitting
        {
            get => _isSubmitting;
            set => SetProperty(ref _isSubmitting, value);
        }

        private ObservableCollection<QuestionNumberItem> _judgeNumbers = new ObservableCollection<QuestionNumberItem>();
        public ObservableCollection<QuestionNumberItem> JudgeNumbers
        {
            get => _judgeNumbers;
            set => SetProperty(ref _judgeNumbers, value);
        }

        private ObservableCollection<QuestionNumberItem> _singleChoiceNumbers = new ObservableCollection<QuestionNumberItem>();
        public ObservableCollection<QuestionNumberItem> SingleChoiceNumbers
        {
            get => _singleChoiceNumbers;
            set => SetProperty(ref _singleChoiceNumbers, value);
        }

        private ObservableCollection<QuestionNumberItem> _multiChoiceNumbers = new ObservableCollection<QuestionNumberItem>();
        public ObservableCollection<QuestionNumberItem> MultiChoiceNumbers
        {
            get => _multiChoiceNumbers;
            set => SetProperty(ref _multiChoiceNumbers, value);
        }

        private string _judgeScore = "";
        public string JudgeScore
        {
            get => _judgeScore;
            set => SetProperty(ref _judgeScore, value);
        }

        private string _singleScore = "";
        public string SingleScore
        {
            get => _singleScore;
            set => SetProperty(ref _singleScore, value);
        }

        private string _multiScore = "";
        public string MultiScore
        {
            get => _multiScore;
            set => SetProperty(ref _multiScore, value);
        }

        private bool _hasJudge = false;
        public bool HasJudge
        {
            get => _hasJudge;
            set => SetProperty(ref _hasJudge, value);
        }

        private bool _hasSingle = false;
        public bool HasSingle
        {
            get => _hasSingle;
            set => SetProperty(ref _hasSingle, value);
        }

        private bool _hasMulti = false;
        public bool HasMulti
        {
            get => _hasMulti;
            set => SetProperty(ref _hasMulti, value);
        }

        private int _answeredCount = 0;
        public int AnsweredCount
        {
            get => _answeredCount;
            set => SetProperty(ref _answeredCount, value);
        }

        private string _statusText = "";
        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        private bool _showUnansweredDialog = false;
        public bool ShowUnansweredDialog
        {
            get => _showUnansweredDialog;
            set => SetProperty(ref _showUnansweredDialog, value);
        }

        private bool _showConfirmDialog = false;
        public bool ShowConfirmDialog
        {
            get => _showConfirmDialog;
            set => SetProperty(ref _showConfirmDialog, value);
        }

        private bool _showMustSubmitDialog = false;
        public bool ShowMustSubmitDialog
        {
            get => _showMustSubmitDialog;
            set => SetProperty(ref _showMustSubmitDialog, value);
        }

        private string _unansweredInfo = "";
        public string UnansweredInfo
        {
            get => _unansweredInfo;
            set => SetProperty(ref _unansweredInfo, value);
        }

        private bool _isExamEnded = false;
        public bool IsExamEnded
        {
            get => _isExamEnded;
            set => SetProperty(ref _isExamEnded, value);
        }

        #endregion

        #region 命令

        private readonly RelayCommand _previousCommand;
        private readonly RelayCommand _nextCommand;
        private readonly RelayCommand _submitAnswerCommand;
        private readonly RelayCommand _showTitleCommand;
        private readonly RelayCommand _checkUnansweredCommand;
        private readonly RelayCommand _submitPaperCommand;
        private readonly RelayCommand _finalConfirmCommand;
        private readonly RelayCommand _closeDialogCommand;

        public ICommand PreviousCommand => _previousCommand;
        public ICommand NextCommand => _nextCommand;
        public ICommand SubmitAnswerCommand => _submitAnswerCommand;
        public ICommand ShowTitleCommand => _showTitleCommand;
        public ICommand CheckUnansweredCommand => _checkUnansweredCommand;
        public ICommand SubmitPaperCommand => _submitPaperCommand;
        public ICommand FinalConfirmCommand => _finalConfirmCommand;
        public ICommand CloseDialogCommand => _closeDialogCommand;

        #endregion

        private List<QuestionItem> _questions;

        private void Initialize()
        {
            var student = _session.CurrentStudent;
            var paper = _session.CurrentPaper;

            if (student != null)
            {
                StuName = student.StuName ?? "";
                StuExamSubject = student.ExamSubject ?? "";
                StuExamNum = student.ZNum ?? "";
                StuSeatNum = student.SeatNum ?? "";
                StuWorkType = student.WorkType ?? "";
                StuGrade = student.Grade ?? "";
                StudentPhotoUrl = student.Image ?? "";
            }

            if (paper != null)
            {
                _questions = paper.PaperList ?? new List<QuestionItem>();

                foreach (var q in _questions)
                {
                    q.Title = PaperCrypto.DecryptStem(q.Title);
                    if (q.Options != null)
                    {
                        foreach (var opt in q.Options)
                        {
                            opt.Answer = PaperCrypto.DecryptOption(opt.Answer);
                        }
                    }
                }

                TotalQuestions = _questions.Count;

                JudgeScore = paper.PandZfen ?? "0";
                SingleScore = paper.DanxZongfen ?? "0";
                MultiScore = paper.DuoxZfen ?? "0";

                HeaderTitle = "考试科目：" + (student?.ExamSubject ?? "") + "    工种：" + (student?.WorkType ?? "");

                PaperName = (student?.ExamSubject ?? "");
                GradeText = (student?.Grade ?? "");

                // 构建题号板
                var numbers = _navigation.BuildQuestionNumbers(_questions);
                JudgeNumbers = numbers.JudgeNumbers;
                SingleChoiceNumbers = numbers.SingleChoiceNumbers;
                MultiChoiceNumbers = numbers.MultiChoiceNumbers;
                HasJudge = numbers.HasJudge;
                HasSingle = numbers.HasSingle;
                HasMulti = numbers.HasMulti;
                AnsweredCount = _navigation.GetAnsweredCount();

                if (_questions.Count > 0)
                {
                    ShowQuestion(0);
                }

                _countdown.Start(_session.RemainingSeconds);

                _ = _submission.SaveStartExamTimeAsync(_cts.Token);
            }
        }

        #region 翻题导航

        private void ShowQuestion(int index)
        {
            if (index < 0 || index >= _questions.Count) return;

            var q = _questions[index];

            _originalAnswer = q.StuAns ?? "";
            SelectedAnswer = _originalAnswer;
            IsAnswerModified = false;

            MultiSelectOptions.Clear();
            if (q.TitleType == "12")
            {
                foreach (var opt in q.Options ?? new List<QuestionOption>())
                {
                    MultiSelectOptions.Add(new CheckBoxItem
                    {
                        ZOrder = opt.ZOrder,
                        DisplayText = opt.DisplayOrder + "." + opt.Answer,
                        IsChecked = _originalAnswer.Contains(opt.ZOrder ?? "")
                    });
                }
            }

            CurrentIndex = index;
            CurrentQuestion = q;

            CanNavigate = true;
            CanSubmit = false;
        }

        private void JumpToQuestion(string titleId)
        {
            if (string.IsNullOrEmpty(titleId)) return;
            if (IsAnswerModified)
            {
                StatusText = "当前答案发生改变，请提交后再切换";
                return;
            }

            var index = _navigation.FindQuestionIndex(titleId);
            if (index >= 0)
            {
                ShowQuestion(index);
                StatusText = "";
            }
        }

        private void GoToPrevious()
        {
            if (IsAnswerModified)
            {
                StatusText = "当前答案发生改变，请提交后再切换";
                return;
            }
            if (CurrentIndex > 0)
            {
                ShowQuestion(CurrentIndex - 1);
                StatusText = "";
            }
        }

        private void GoToNext()
        {
            if (IsAnswerModified)
            {
                StatusText = "当前答案发生改变，请提交后再切换";
                return;
            }
            if (CurrentIndex < _questions.Count - 1)
            {
                ShowQuestion(CurrentIndex + 1);
                StatusText = "";
            }
        }

        #endregion

        #region 答案提交

        private async Task SubmitCurrentAnswer()
        {
            if (!IsAnswerModified || IsSubmitting) return;

            var answer = GetCurrentSelectedAnswer();
            if (string.IsNullOrEmpty(answer))
            {
                StatusText = "请选择答案后再提交";
                return;
            }

            IsSubmitting = true;
            CanNavigate = false;

            var error = await _submission.SubmitAnswerAsync(answer, CurrentQuestion, _cts.Token);

            if (error == null)
            {
                CurrentQuestion.StuAns = answer;
                _originalAnswer = answer;
                SelectedAnswer = answer;
                IsAnswerModified = false;

                _navigation.UpdateQuestionNumberState(
                    JudgeNumbers, SingleChoiceNumbers, MultiChoiceNumbers,
                    CurrentQuestion.TitleId, true);
                AnsweredCount = _navigation.GetAnsweredCount();

                CanSubmit = false;
                CanNavigate = true;
                StatusText = "";
            }
            else
            {
                StatusText = error;
                CanNavigate = true;
            }

            IsSubmitting = false;
        }

        private string GetCurrentSelectedAnswer()
        {
            if (CurrentQuestion == null) return "";

            if (CurrentQuestion.TitleType == "12")
            {
                var selected = MultiSelectOptions
                    .Where(o => o.IsChecked)
                    .Select(o => o.ZOrder)
                    .OrderBy(c => c)
                    .ToList();
                return string.Join("", selected);
            }
            else
            {
                return SelectedAnswer ?? "";
            }
        }

        public void OnMultiSelectChanged()
        {
            var currentAnswer = GetCurrentSelectedAnswer();
            IsAnswerModified = currentAnswer != _originalAnswer;
            UpdateButtonStates();
        }

        private void UpdateButtonStates()
        {
            CanSubmit = IsAnswerModified;
            CanNavigate = !IsAnswerModified;
            _submitAnswerCommand?.RaiseCanExecuteChanged();
            _previousCommand?.RaiseCanExecuteChanged();
            _nextCommand?.RaiseCanExecuteChanged();
        }

        private void UpdateAnswerState()
        {
            if (CurrentQuestion == null) return;
            var answer = GetCurrentSelectedAnswer();
            IsAnswerModified = answer != _originalAnswer;
            UpdateButtonStates();
        }

        private string GetQuestionScoreText()
        {
            if (CurrentQuestion == null) return "";
            return $"该题{CurrentQuestion.ProFen}分";
        }

        #endregion

        #region 倒计时事件处理

        private void OnExamTimeUp()
        {
            IsExamEnded = true;
            var config = _session.SystemConfig;

            if (config?.OverPaperType == "1")
            {
                _navigateAction("Result");
            }
            else
            {
                ShowMustSubmitDialog = true;
            }
        }

        #endregion

        #region 交卷

        private void CheckUnanswered()
        {
            UnansweredInfo = _navigation.GetUnansweredInfo();
            AnsweredCount = _navigation.GetAnsweredCount();
            ShowUnansweredDialog = true;
        }

        private void StartSubmitPaper()
        {
            var error = _submission.CheckMinSubmitTime();
            if (error != null)
            {
                StatusText = error;
                return;
            }

            CheckUnanswered();

            ShowUnansweredDialog = false;
            ShowConfirmDialog = true;
        }

        private async Task FinalSubmitPaper()
        {
            ShowConfirmDialog = false;

            var (code, error) = await _submission.SubmitPaperAsync(_cts.Token);

            if (error == null)
            {
                _countdown.Stop();

                var nextPage = _submission.GetNextPage(code);
                if (nextPage != null)
                {
                    _navigateAction(nextPage);
                }
            }
            else
            {
                StatusText = error;
                ShowConfirmDialog = true;
            }
        }

        private void CloseAllDialogs()
        {
            ShowUnansweredDialog = false;
            ShowConfirmDialog = false;
            ShowMustSubmitDialog = false;
        }

        #endregion

        public void Dispose()
        {
            _cts?.Cancel();
            _countdown?.Dispose();
            _cts?.Dispose();
        }
    }

    /// <summary>
    /// 题号板项
    /// </summary>
    public class QuestionNumberItem : ViewModelBase
    {
        private string _titleId;
        public string TitleId
        {
            get => _titleId;
            set => SetProperty(ref _titleId, value);
        }

        private string _tiHao;
        public string TiHao
        {
            get => _tiHao;
            set => SetProperty(ref _tiHao, value);
        }

        private bool _isAnswered;
        public bool IsAnswered
        {
            get => _isAnswered;
            set => SetProperty(ref _isAnswered, value);
        }

        private bool _isCurrent;
        public bool IsCurrent
        {
            get => _isCurrent;
            set => SetProperty(ref _isCurrent, value);
        }
    }

    /// <summary>
    /// 多选框项
    /// </summary>
    public class CheckBoxItem : ViewModelBase
    {
        private string _zOrder;
        public string ZOrder
        {
            get => _zOrder;
            set => SetProperty(ref _zOrder, value);
        }

        private string _displayText;
        public string DisplayText
        {
            get => _displayText;
            set => SetProperty(ref _displayText, value);
        }

        private bool _isChecked;
        public bool IsChecked
        {
            get => _isChecked;
            set => SetProperty(ref _isChecked, value);
        }
    }
}
