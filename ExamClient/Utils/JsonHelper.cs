using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ExamClient.Utils
{
    /// <summary>
    /// JSON 序列化/反序列化辅助
    /// </summary>
    public static class JsonHelper
    {
        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore,
            DateFormatString = "yyyy-MM-dd HH:mm:ss"
        };

        /// <summary>
        /// 序列化对象为JSON字符串
        /// </summary>
        public static string ToJson(object obj)
        {
            return JsonConvert.SerializeObject(obj, Formatting.None, Settings);
        }

        /// <summary>
        /// 反序列化JSON字符串为对象
        /// </summary>
        public static T FromJson<T>(string json)
        {
            return JsonConvert.DeserializeObject<T>(json, Settings);
        }

        /// <summary>
        /// 从 JObject 中安全获取字符串值
        /// </summary>
        public static string GetString(JObject obj, string key, string defaultValue = "")
        {
            if (obj == null) return defaultValue;
            var token = obj[key];
            return token != null ? token.ToString() : defaultValue;
        }

        /// <summary>
        /// 从 JObject 中安全获取整数值
        /// </summary>
        public static int GetInt(JObject obj, string key, int defaultValue = 0)
        {
            if (obj == null) return defaultValue;
            var token = obj[key];
            return token != null ? token.Value<int>() : defaultValue;
        }

        /// <summary>
        /// 从 JObject 中安全获取长整数值
        /// </summary>
        public static long GetLong(JObject obj, string key, long defaultValue = 0)
        {
            if (obj == null) return defaultValue;
            var token = obj[key];
            return token != null ? token.Value<long>() : defaultValue;
        }
    }
}
