using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using ExamClient.Models;
using ExamClient.Utils;

namespace ExamClient.Services.Exam
{
    /// <summary>
    /// 考试答案提交 + 交卷流程服务
    /// 从 ExamViewModel 拆分（P0-2）
    /// </summary>
    public class ExamSubmissionService
    {
        private readonly IExamSession _session;
        private CancellationTokenSource _cts;

        public ExamSubmissionService(IExamSession session = null)
        {
            _session = session ?? ExamSession.Instance;
        }

        public void SetCancellationToken(CancellationTokenSource cts)
        {
            _cts = cts;
        }

        /// <summary>
        /// 提交单题答案
        /// </summary>
        /// <returns>null=成功，否则返回错误消息</returns>
        public async Task<string> SubmitAnswerAsync(
            string answer,
            QuestionItem currentQuestion,
            CancellationToken ct)
        {
            if (string.IsNullOrEmpty(answer)) return "请选择答案后再提交";

            try
            {
                var student = _session.CurrentStudent;
                var paper = _session.CurrentPaper;
                var result = await ApiClient.Instance.PushExamAnswer(
                    student?.Zid ?? "",
                    currentQuestion.TitleId,
                    answer,
                    student?.IpAddress ?? "",
                    paper?.PaperId ?? "",
                    currentQuestion.TitleType,
                    ct);

                if (result != null && result.IsSuccess)
                {
                    return null; // 成功
                }

                return "提交失败，请重试";
            }
            catch (Exception ex)
            {
                Logger.Error("提交答案异常", ex);
                return "网络异常，请稍后重试";
            }
        }

        /// <summary>
        /// 检查最小交卷时间是否满足
        /// </summary>
        /// <returns>null=可以交卷，否则返回错误消息</returns>
        public string CheckMinSubmitTime()
        {
            var config = _session.SystemConfig;
            if (config != null && config.OverMinTime > 0)
            {
                if (_session.ElapsedSeconds < config.OverMinTime * 60)
                {
                    return $"当前开考不满{config.OverMinTime}分钟不能交卷";
                }
            }
            return null;
        }

        /// <summary>
        /// 执行交卷
        /// </summary>
        /// <returns>交卷结果码 + 错误消息</returns>
        public async Task<(string code, string error)> SubmitPaperAsync(CancellationToken ct)
        {
            try
            {
                var student = _session.CurrentStudent;
                var paper = _session.CurrentPaper;
                var result = await ApiClient.Instance.PushExamPaper(
                    student?.Zid ?? "",
                    paper?.PaperId ?? "",
                    ct);

                if (result != null && IsPaperSubmitted(result.Code))
                {
                    return (result.Code, null);
                }

                return (result?.Code, result?.Message ?? "交卷失败，请重试");
            }
            catch (Exception ex)
            {
                Logger.Error("交卷异常", ex);
                return (null, "网络异常，请检查后重试");
            }
        }

        /// <summary>
        /// 根据交卷结果码确定跳转目标
        /// </summary>
        public string GetNextPage(string code)
        {
            switch (code)
            {
                case "200":
                    return "Result";       // 最后一科交卷完成 → 成绩页
                case "307":
                    _session.Reset();
                    return "Login";
                case "308":
                case "309":
                    _session.ResetForNextSubject();
                    return "Waiting";      // 进入下一科候考
                default:
                    return null;
            }
        }

        /// <summary>
        /// 判断交卷结果码是否表示试卷已成功提交
        /// 200/307/308/309 都表示交卷已落库
        /// </summary>
        private static bool IsPaperSubmitted(string code)
        {
            return code == "200" || code == "307" || code == "308" || code == "309";
        }

        /// <summary>
        /// 记录开考时间
        /// </summary>
        public async Task SaveStartExamTimeAsync(CancellationToken ct)
        {
            try
            {
                var student = _session.CurrentStudent;
                await ApiClient.Instance.SaveStartExamTime(student?.ExamSubject ?? "", ct);
            }
            catch (Exception ex)
            {
                Logger.Warn("记录开考时间失败: " + ex.Message);
            }
        }
    }
}
