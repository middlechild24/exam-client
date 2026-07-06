using System.Collections.Generic;
using Newtonsoft.Json;

namespace ExamClient.Models
{
    /// <summary>
    /// 试卷信息 — 对应 getPaperInfo 返回的完整数据
    /// </summary>
    public class PaperInfo
    {
        [JsonProperty("paperid")]
        public string PaperId { get; set; }

        [JsonProperty("paperlist")]
        public List<QuestionItem> PaperList { get; set; }

        [JsonProperty("stuinfo")]
        public StudentInfo StuInfo { get; set; }

        [JsonProperty("toEndTime")]
        public long ToEndTime { get; set; }

        [JsonProperty("toStareTime")]
        public long? ToStareTime { get; set; }

        [JsonProperty("pandzfen")]
        public string PandZfen { get; set; }

        [JsonProperty("danxzongfen")]
        public string DanxZongfen { get; set; }

        [JsonProperty("duoxzfen")]
        public string DuoxZfen { get; set; }

        [JsonProperty("answersort")]
        public string AnswerSort { get; set; }

        [JsonProperty("jibie")]
        public string JiBie { get; set; }

        [JsonProperty("nextkemu")]
        public NextKemuInfo NextKemu { get; set; }

        /// <summary>
        /// 考试科目详情信息（联考多科时）
        /// </summary>
        [JsonProperty("kemulist")]
        public List<KemuInfo> KemuList { get; set; }
    }

    /// <summary>
    /// 下一科目信息
    /// </summary>
    public class NextKemuInfo
    {
        [JsonProperty("kemu")]
        public string Kemu { get; set; }

        [JsonProperty("starttime")]
        public string StartTime { get; set; }

        [JsonProperty("endtime")]
        public string EndTime { get; set; }

        /// <summary>
        /// 下一科目名称（getExamPoint 响应中使用）
        /// </summary>
        [JsonProperty("nkemu")]
        public string NKemu { get; set; }

        /// <summary>
        /// 下一科目考试时间描述（getExamPoint 响应中使用）
        /// </summary>
        [JsonProperty("ntime")]
        public string NTime { get; set; }
    }

    /// <summary>
    /// 科目信息
    /// </summary>
    public class KemuInfo
    {
        [JsonProperty("kemu")]
        public string Kemu { get; set; }

        [JsonProperty("starttime")]
        public string StartTime { get; set; }

        [JsonProperty("endtime")]
        public string EndTime { get; set; }

        [JsonProperty("worktype")]
        public int? WorkType { get; set; }
    }
}
