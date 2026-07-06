using Newtonsoft.Json;

namespace ExamClient.Models
{
    /// <summary>
    /// 考生信息 — 对应 getStuname 和 getStuDetailInfo 返回的 stuinfo
    /// </summary>
    public class StudentInfo
    {
        [JsonProperty("zid")]
        public string Zid { get; set; }

        [JsonProperty("stuName")]
        public string StuName { get; set; }

        [JsonProperty("zname")]
        public string ZName { get; set; }

        [JsonProperty("worktype")]
        public string WorkType { get; set; }

        [JsonProperty("workcode")]
        public string WorkCode { get; set; }

        [JsonProperty("examSubject")]
        public string ExamSubject { get; set; }

        [JsonProperty("grade")]
        public string Grade { get; set; }

        [JsonProperty("znum")]
        public string ZNum { get; set; }

        [JsonProperty("idNum")]
        public string IdNum { get; set; }

        [JsonProperty("zcard")]
        public string ZCard { get; set; }

        [JsonProperty("znumber")]
        public string ZNumber { get; set; }

        [JsonProperty("examSite")]
        public string ExamSite { get; set; }

        [JsonProperty("seatNum")]
        public string SeatNum { get; set; }

        [JsonProperty("sitnumber")]
        public string SitNumber { get; set; }

        [JsonProperty("ipaddress")]
        public string IpAddress { get; set; }

        [JsonProperty("image")]
        public string Image { get; set; }

        [JsonProperty("startTime")]
        public string StartTime { get; set; }

        [JsonProperty("endTime")]
        public string EndTime { get; set; }

        [JsonProperty("yctime")]
        public long YcTime { get; set; }
    }

    /// <summary>
    /// 考生基本信息（getStuname返回的简化版）
    /// </summary>
    public class StudentBasicInfo
    {
        [JsonProperty("ip")]
        public string Ip { get; set; }

        [JsonProperty("seatnum")]
        public string SeatNum { get; set; }

        [JsonProperty("stuname")]
        public string StuName { get; set; }

        [JsonProperty("takepho")]
        public string TakePho { get; set; }
    }
}
