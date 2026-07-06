using System;
using System.Collections.Generic;
using System.Linq;
using ExamClient.Models;

namespace ExamClient.Services
{
    /// <summary>
    /// 考试会话状态管理 — 贯穿整个考试流程的全局状态
    /// 对应前端 papermap 变量和各个页面的共享状态
    /// </summary>
    public class ExamSession : IExamSession
    {
        private static readonly Lazy<ExamSession> _instance = new Lazy<ExamSession>(() => new ExamSession());
        public static ExamSession Instance => _instance.Value;

        /// <summary>
        /// 当前座号
        /// </summary>
        public SeatInfo CurrentSeat { get; set; }

        /// <summary>
        /// 当前考生信息
        /// </summary>
        public StudentInfo CurrentStudent { get; set; }

        /// <summary>
        /// 当前试卷信息
        /// </summary>
        public PaperInfo CurrentPaper { get; set; }

        /// <summary>
        /// 系统配置
        /// </summary>
        public SystemConfig SystemConfig { get; set; }

        /// <summary>
        /// 考试是否已开始
        /// </summary>
        public bool IsExamStarted { get; set; }

        /// <summary>
        /// 当前显示的题目索引
        /// </summary>
        public int CurrentQuestionIndex { get; set; }

        /// <summary>
        /// 本机IP地址
        /// </summary>
        public string LocalIpAddress { get; set; }

        /// <summary>
        /// 考试倒计时剩余秒数
        /// </summary>
        public int RemainingSeconds { get; set; }

        /// <summary>
        /// 开考已过秒数（用于判断最小交卷时间限制）
        /// </summary>
        public int ElapsedSeconds { get; set; }

        /// <summary>
        /// 随机抓拍题目ID列表
        /// </summary>
        public List<int> RandomCaptureIds { get; set; }

        /// <summary>
        /// 上一次获取的试卷响应（含倒计时等额外字段）
        /// </summary>
        public PaperApiResponse LastPaperResponse { get; set; }

        /// <summary>
        /// 是否多科目联考
        /// </summary>
        public bool IsMultiSubjectExam { get; set; }

        /// <summary>
        /// 当前科目索引（多科目联考时递增）
        /// </summary>
        public int CurrentSubjectIndex { get; set; }

        /// <summary>
        /// 交卷状态: "0"未知 / "1"已交卷 / "2"未交卷
        /// </summary>
        public string JiaoJuanType { get; set; }

        /// <summary>
        /// 重置会话（考试结束后调用）
        /// </summary>
        public void Reset()
        {
            CurrentPaper = null;
            IsExamStarted = false;
            CurrentQuestionIndex = 0;
            RemainingSeconds = 0;
            ElapsedSeconds = 0;
            RandomCaptureIds = null;
            LastPaperResponse = null;
            IsMultiSubjectExam = false;
            CurrentSubjectIndex = 0;
            JiaoJuanType = "0";
        }

        /// <summary>
        /// 多科目联考时，重置为下一科状态（保留学生信息和系统配置）
        /// </summary>
        public void ResetForNextSubject()
        {
            CurrentPaper = null;
            IsExamStarted = false;
            CurrentQuestionIndex = 0;
            RemainingSeconds = 0;
            ElapsedSeconds = 0;
            RandomCaptureIds = null;
            LastPaperResponse = null;
            JiaoJuanType = "0";
            CurrentSubjectIndex++;
        }

        /// <summary>
        /// 初始化随机抓拍题目
        /// </summary>
        public void InitRandomCaptureIds(int count)
        {
            if (CurrentPaper?.PaperList == null || count <= 0)
            {
                RandomCaptureIds = new List<int>();
                return;
            }

            var ids = new List<int>();
            foreach (var q in CurrentPaper.PaperList)
            {
                if (int.TryParse(q.TitleId, out int id))
                {
                    ids.Add(id);
                }
            }

            // Fisher-Yates洗牌后取前count个
            var random = new Random();
            var shuffled = new List<int>(ids);
            for (var i = shuffled.Count - 1; i > 0; i--)
            {
                var j = random.Next(0, i + 1);
                var temp = shuffled[i];
                shuffled[i] = shuffled[j];
                shuffled[j] = temp;
            }

            RandomCaptureIds = shuffled.Take(Math.Min(count, shuffled.Count)).ToList();
        }

        /// <summary>
        /// 检查指定题目是否需要抓拍
        /// </summary>
        public bool ShouldCapture(int titleId)
        {
            return RandomCaptureIds != null && RandomCaptureIds.Contains(titleId);
        }
    }
}
