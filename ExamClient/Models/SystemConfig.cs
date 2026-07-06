using Newtonsoft.Json;

namespace ExamClient.Models
{
    /// <summary>
    /// 系统配置参数 — getSystemParamater 返回的 data
    /// </summary>
    public class SystemConfig
    {
        /// <summary>
        /// 系统标题
        /// </summary>
        [JsonProperty("systemtitle")]
        public string SystemTitle { get; set; }

        /// <summary>
        /// 系统图标路径
        /// </summary>
        [JsonProperty("icon")]
        public string Icon { get; set; }

        /// <summary>
        /// 是否自动测试模式（1=自动测试）
        /// </summary>
        [JsonProperty("isAutoTest")]
        public int IsAutoTest { get; set; }

        /// <summary>
        /// 考试模式: "1"允许提前考试, "2"不允许提前考试
        /// </summary>
        [JsonProperty("testtype")]
        public string TestType { get; set; }

        /// <summary>
        /// 交卷模式: "1"老师收卷（河南版）, 其他考生交卷（陕西版）
        /// </summary>
        [JsonProperty("overpapertype")]
        public string OverPaperType { get; set; }

        /// <summary>
        /// 最小交卷时间（分钟）
        /// </summary>
        [JsonProperty("overmintime")]
        public int OverMinTime { get; set; }

        /// <summary>
        /// 出分后停留时间（秒）
        /// </summary>
        [JsonProperty("scorestop")]
        public int ScoreStop { get; set; }

        /// <summary>
        /// 是否启用拍照: "on"/"off"
        /// </summary>
        [JsonProperty("takepho")]
        public string TakePho { get; set; }

        /// <summary>
        /// 抓拍张数
        /// </summary>
        [JsonProperty("catchphocount")]
        public int? CatchPhoCount { get; set; }

        /// <summary>
        /// 当前模式描述
        /// </summary>
        [JsonProperty("model")]
        public string Model { get; set; }
    }
}
