using System.Collections.Generic;
using Newtonsoft.Json;

namespace ExamClient.Models
{
    /// <summary>
    /// 题目项 — paperlist 中的单个题目
    /// </summary>
    public class QuestionItem
    {
        /// <summary>
        /// 题目ID
        /// </summary>
        [JsonProperty("titleid")]
        public string TitleId { get; set; }

        /// <summary>
        /// 题号
        /// </summary>
        [JsonProperty("tihao")]
        public string TiHao { get; set; }

        /// <summary>
        /// 题目内容（可能含HTML img标签）
        /// </summary>
        [JsonProperty("title")]
        public string Title { get; set; }

        /// <summary>
        /// 题目类型: "20"判断题, "11"单选题, "12"多选题
        /// </summary>
        [JsonProperty("titletype")]
        public string TitleType { get; set; }

        /// <summary>
        /// 考生已答答案（null表示未答）
        /// </summary>
        [JsonProperty("stuans")]
        public string StuAns { get; set; }

        /// <summary>
        /// 该题分值
        /// </summary>
        [JsonProperty("profen")]
        public string ProFen { get; set; }

        /// <summary>
        /// 选项列表
        /// </summary>
        [JsonProperty("options")]
        public List<QuestionOption> Options { get; set; }

        /// <summary>
        /// 获取题目类型中文描述
        /// </summary>
        public string TitleTypeText
        {
            get
            {
                switch (TitleType)
                {
                    case "20": return "判断题";
                    case "11": return "单选题";
                    case "12": return "多选题";
                    default: return "未知题型";
                }
            }
        }

        /// <summary>
        /// 判断考生是否已作答
        /// </summary>
        public bool HasAnswer => !string.IsNullOrEmpty(StuAns);
    }
}
