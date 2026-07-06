using Newtonsoft.Json;

namespace ExamClient.Models
{
    /// <summary>
    /// 通用API响应 — 对应后端 JSONObject 返回格式 {code, message, data}
    /// </summary>
    public class ApiResponse
    {
        [JsonProperty("code")]
        public string Code { get; set; }

        [JsonProperty("message")]
        public string Message { get; set; }

        /// <summary>
        /// 判断请求是否成功（code == "200"）
        /// </summary>
        public bool IsSuccess => Code == "200";
    }

    /// <summary>
    /// 带数据的API响应
    /// </summary>
    public class ApiResponse<T> : ApiResponse
    {
        [JsonProperty("data")]
        public T Data { get; set; }
    }

    /// <summary>
    /// 带额外字段的API响应（如试卷获取返回 toEndTime 等）
    /// </summary>
    public class PaperApiResponse : ApiResponse<PaperInfo>
    {
        [JsonProperty("toEndTime")]
        public long ToEndTime { get; set; }

        [JsonProperty("toStareTime")]
        public long? ToStareTime { get; set; }

        [JsonProperty("stuEndtime")]
        public string StuEndTime { get; set; }

        [JsonProperty("stuStartime")]
        public string StuStartTime { get; set; }
    }

    /// <summary>
    /// 心跳响应 — pushOnlineTime 返回
    /// </summary>
    public class HeartbeatResponse : ApiResponse
    {
        [JsonProperty("kaitime")]
        public long KaiTime { get; set; }

        [JsonProperty("yctime")]
        public long YcTime { get; set; }

        [JsonProperty("sytime")]
        public long SyTime { get; set; }

        [JsonProperty("testType")]
        public string TestType { get; set; }

        [JsonProperty("realyc")]
        public string RealYc { get; set; }

        [JsonProperty("toStareTime")]
        public long ToStareTime { get; set; }
    }

    /// <summary>
    /// 成绩响应 — getExamPoint 返回
    /// </summary>
    public class ScoreApiResponse : ApiResponse<ExamScore>
    {
        [JsonProperty("defen")]
        public string Defen { get; set; }

        [JsonProperty("nextKm")]
        public NextKemuInfo NextKm { get; set; }
    }

    /// <summary>
    /// 重复登录响应 — dealLoginAgain 返回
    /// </summary>
    public class LoginAgainResponse : ApiResponse
    {
        [JsonProperty("data")]
        public LoginAgainData Data { get; set; }
    }

    public class LoginAgainData
    {
        [JsonProperty("stuip")]
        public string StuIp { get; set; }

        [JsonProperty("stustart")]
        public string StuStart { get; set; }

        [JsonProperty("stuend")]
        public string StuEnd { get; set; }

        [JsonProperty("systime")]
        public string SysTime { get; set; }

        [JsonProperty("reqip")]
        public string ReqIp { get; set; }

        [JsonProperty("kemuend")]
        public string KemuEnd { get; set; }

        [JsonProperty("kemustart")]
        public string KemuStart { get; set; }
    }

    /// <summary>
    /// Token 响应 — dx/auth 返回
    /// </summary>
    public class TokenResponse
    {
        [JsonProperty("token")]
        public string Token { get; set; }
    }
}
