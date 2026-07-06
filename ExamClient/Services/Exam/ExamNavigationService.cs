using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using ExamClient.Models;
using ExamClient.ViewModels;

namespace ExamClient.Services.Exam
{
    /// <summary>
    /// 考试导航服务 — 题目翻页、跳转、题号板构建
    /// 从 ExamViewModel 拆分（P0-2）
    /// </summary>
    public class ExamNavigationService
    {
        private readonly IExamSession _session;
        private List<QuestionItem> _questions;

        public ExamNavigationService(IExamSession session = null)
        {
            _session = session ?? ExamSession.Instance;
        }

        #region 题号板构建

        /// <summary>
        /// 构建题号板结果
        /// </summary>
        public class QuestionNumbersResult
        {
            public ObservableCollection<QuestionNumberItem> JudgeNumbers { get; set; } = new();
            public ObservableCollection<QuestionNumberItem> SingleChoiceNumbers { get; set; } = new();
            public ObservableCollection<QuestionNumberItem> MultiChoiceNumbers { get; set; } = new();
            public bool HasJudge => JudgeNumbers.Count > 0;
            public bool HasSingle => SingleChoiceNumbers.Count > 0;
            public bool HasMulti => MultiChoiceNumbers.Count > 0;
        }

        /// <summary>
        /// 构建按题型分组的题号板（组内从 1 开始自然数递增）
        /// </summary>
        public QuestionNumbersResult BuildQuestionNumbers(List<QuestionItem> questions)
        {
            _questions = questions;
            var result = new QuestionNumbersResult();

            if (questions == null) return result;

            int judgeNo = 0, singleNo = 0, multiNo = 0;
            var judge = new List<QuestionNumberItem>();
            var single = new List<QuestionNumberItem>();
            var multi = new List<QuestionNumberItem>();

            foreach (var q in questions)
            {
                switch (q.TitleType)
                {
                    case "20":
                        judgeNo++;
                        judge.Add(new QuestionNumberItem { TitleId = q.TitleId, TiHao = judgeNo.ToString(), IsAnswered = q.HasAnswer });
                        break;
                    case "11":
                        singleNo++;
                        single.Add(new QuestionNumberItem { TitleId = q.TitleId, TiHao = singleNo.ToString(), IsAnswered = q.HasAnswer });
                        break;
                    case "12":
                        multiNo++;
                        multi.Add(new QuestionNumberItem { TitleId = q.TitleId, TiHao = multiNo.ToString(), IsAnswered = q.HasAnswer });
                        break;
                }
            }

            // 按 TiHao 数值升序展示，用左侧补零排序避免字符串序导致 "1,10,11,2"
            foreach (var item in judge.OrderBy(n => n.TiHao.PadLeft(4, '0'))) result.JudgeNumbers.Add(item);
            foreach (var item in single.OrderBy(n => n.TiHao.PadLeft(4, '0'))) result.SingleChoiceNumbers.Add(item);
            foreach (var item in multi.OrderBy(n => n.TiHao.PadLeft(4, '0'))) result.MultiChoiceNumbers.Add(item);

            return result;
        }

        #endregion

        #region 翻题

        /// <summary>
        /// 显示指定索引的题目，返回当前题序号（题型组内）。
        /// 调用方负责设置 CurrentIndex 和 VM 绑定属性。
        /// </summary>
        /// <returns>per-type number (1-based), or 0 if invalid</returns>
        public int GetPerTypeNumber(int index)
        {
            if (_questions == null || index < 0 || index >= _questions.Count) return 0;
            var t = _questions[index].TitleType;
            var n = 0;
            for (var i = 0; i <= index; i++)
            {
                if (_questions[i].TitleType == t) n++;
            }
            return n;
        }

        /// <summary>
        /// 根据 TitleId 查找题目索引
        /// </summary>
        public int FindQuestionIndex(string titleId)
        {
            if (_questions == null || string.IsNullOrEmpty(titleId)) return -1;
            return _questions.FindIndex(q => q.TitleId == titleId);
        }

        /// <summary>
        /// 获取题目总数
        /// </summary>
        public int TotalQuestions => _questions?.Count ?? 0;

        /// <summary>
        /// 获取已答题数
        /// </summary>
        public int GetAnsweredCount()
        {
            return _questions?.Count(q => q.HasAnswer) ?? 0;
        }

        /// <summary>
        /// 获取按类型分组的未答题列表
        /// </summary>
        public string GetUnansweredInfo()
        {
            if (_questions == null) return "";
            var unanswered = _questions.Where(q => !q.HasAnswer).ToList();

            if (unanswered.Count == 0)
                return "所有题目均已作答";

            var info = $"您有{unanswered.Count}道未答题\n";
            var judgeUn = unanswered.Where(q => q.TitleType == "20").ToList();
            var singleUn = unanswered.Where(q => q.TitleType == "11").ToList();
            var multiUn = unanswered.Where(q => q.TitleType == "12").ToList();

            if (judgeUn.Count > 0)
                info += $"\n判断题未答：{string.Join("、", judgeUn.Select(q => q.TiHao))}";
            if (singleUn.Count > 0)
                info += $"\n单选题未答：{string.Join("、", singleUn.Select(q => q.TiHao))}";
            if (multiUn.Count > 0)
                info += $"\n多选题未答：{string.Join("、", multiUn.Select(q => q.TiHao))}";

            return info;
        }

        /// <summary>
        /// 更新题号板中指定题目的答题状态
        /// </summary>
        public void UpdateQuestionNumberState(
            ObservableCollection<QuestionNumberItem> judgeNumbers,
            ObservableCollection<QuestionNumberItem> singleChoiceNumbers,
            ObservableCollection<QuestionNumberItem> multiChoiceNumbers,
            string titleId, bool isAnswered)
        {
            var all = judgeNumbers.Concat(singleChoiceNumbers).Concat(multiChoiceNumbers);
            foreach (var item in all)
            {
                if (item.TitleId == titleId)
                {
                    item.IsAnswered = isAnswered;
                    break;
                }
            }
        }

        /// <summary>
        /// 高亮答题卡中当前题号
        /// </summary>
        public void UpdateCurrentHighlight(
            string currentTitleId,
            ObservableCollection<QuestionNumberItem> judgeNumbers,
            ObservableCollection<QuestionNumberItem> singleChoiceNumbers,
            ObservableCollection<QuestionNumberItem> multiChoiceNumbers)
        {
            foreach (var item in judgeNumbers.Concat(singleChoiceNumbers).Concat(multiChoiceNumbers))
            {
                item.IsCurrent = item.TitleId == currentTitleId;
            }
        }

        #endregion
    }
}
