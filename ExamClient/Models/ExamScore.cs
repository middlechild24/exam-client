using System.Collections.Generic;
using Newtonsoft.Json;

namespace ExamClient.Models
{
    /// <summary>
    /// 考试成绩 — getExamPoint 返回的 data
    /// </summary>
    public class ExamScore
    {
        [JsonProperty("stuName")]
        public string StuName { get; set; }

        [JsonProperty("znum")]
        public string ZNum { get; set; }

        [JsonProperty("seatNum")]
        public string SeatNum { get; set; }

        [JsonProperty("examSubject")]
        public string ExamSubject { get; set; }

        [JsonProperty("defen")]
        public string Defen { get; set; }

        /// <summary>
        /// 多科成绩列表（联考模式 code=="201"）
        /// </summary>
        [JsonProperty("kemulist")]
        public List<List<string>> KemuList { get; set; }
    }
}
