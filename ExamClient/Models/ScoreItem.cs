namespace ExamClient.Models
{
    /// <summary>
    /// 成绩表格行项 — 用于成绩页面展示单科/多科成绩
    /// </summary>
    public class ScoreItem
    {
        /// <summary>
        /// 科目名称
        /// </summary>
        public string Subject { get; set; }

        /// <summary>
        /// 成绩分数
        /// </summary>
        public string Score { get; set; }
    }
}
