using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using ExamClient.Models;
using ExamClient.Services;
using ExamClient.ViewModels;

namespace ExamClient.Views
{
    public partial class ExamPage : Page
    {
        private ExamViewModel _vm;

        public ExamPage(MainWindow main)
        {
            InitializeComponent();

            // 开发模式下自动注入模拟数据
            if (App.IsDevMode && ExamSession.Instance.CurrentPaper == null)
            {
                new MockDataService(ExamSession.Instance).FillAll();
            }

            _vm = new ExamViewModel(main.NavigateTo, ExamSession.Instance);
            _vm.PropertyChanged += OnViewModelPropertyChanged;
            DataContext = _vm;

            Loaded += (s, e) => BuildOptions();
        }

        /// <summary>
        /// ViewModel属性变更时，重新构建选项
        /// </summary>
        private void OnViewModelPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ExamViewModel.CurrentQuestion))
            {
                BuildOptions();
            }
        }

        /// <summary>
        /// 根据当前题目类型动态生成选项控件
        /// </summary>
        private void BuildOptions()
        {
            OptionsPanel.Children.Clear();

            if (_vm.CurrentQuestion?.Options == null) return;

            var question = _vm.CurrentQuestion;
            var currentAns = _vm.SelectedAnswer ?? "";

            switch (question.TitleType)
            {
                case "20": // 判断题
                    BuildJudgeOptions(question.Options, currentAns);
                    break;
                case "11": // 单选题
                    BuildSingleChoiceOptions(question.Options, currentAns);
                    break;
                case "12": // 多选题
                    BuildMultiChoiceOptions();
                    break;
            }
        }

        private void BuildJudgeOptions(List<QuestionOption> options, string currentAns)
        {
            foreach (var opt in options)
            {
                var rb = new RadioButton
                {
                    Content = opt.DisplayOrder,
                    GroupName = "ExamAnswer",
                    IsChecked = currentAns == opt.ZOrder,
                    FontSize = 15,
                    Margin = new Thickness(0, 8, 0, 8),
                    Tag = opt.ZOrder,
                    FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei, SimHei")
                };
                rb.Checked += OnSingleOptionSelected;
                OptionsPanel.Children.Add(rb);
            }
        }

        private void BuildSingleChoiceOptions(List<QuestionOption> options, string currentAns)
        {
            foreach (var opt in options)
            {
                var text = opt.DisplayOrder + "、" + opt.Answer;
                var rb = new RadioButton
                {
                    Content = text,
                    GroupName = "ExamAnswer",
                    IsChecked = currentAns == opt.ZOrder,
                    FontSize = 15,
                    Margin = new Thickness(0, 8, 0, 8),
                    Tag = opt.ZOrder,
                    FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei, SimHei")
                };
                rb.Checked += OnSingleOptionSelected;
                OptionsPanel.Children.Add(rb);
            }
        }

        private void BuildMultiChoiceOptions()
        {
            foreach (var item in _vm.MultiSelectOptions)
            {
                var cb = new CheckBox
                {
                    Content = item.DisplayText,
                    IsChecked = item.IsChecked,
                    FontSize = 15,
                    Margin = new Thickness(0, 8, 0, 8),
                    Tag = item,
                    FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei, SimHei")
                };
                cb.Checked += OnMultiOptionChanged;
                cb.Unchecked += OnMultiOptionChanged;
                OptionsPanel.Children.Add(cb);
            }
        }

        private void OnSingleOptionSelected(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton rb && rb.Tag is string zorder)
            {
                _vm.SelectedAnswer = zorder;
            }
        }

        private void OnMultiOptionChanged(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox cb && cb.Tag is CheckBoxItem item)
            {
                item.IsChecked = cb.IsChecked == true;
                _vm.OnMultiSelectChanged();
            }
        }
    }
}
