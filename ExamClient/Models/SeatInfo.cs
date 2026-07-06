using Newtonsoft.Json;

namespace ExamClient.Models
{
    /// <summary>
    /// 座号信息 — 对应 Tbseatnumber 表
    /// </summary>
    public class SeatInfo
    {
        [JsonProperty("seatnum")]
        public string SeatNum { get; set; }

        [JsonProperty("number")]
        public int Number { get; set; }

        [JsonProperty("ipaddress")]
        public string IpAddress { get; set; }
    }
}
