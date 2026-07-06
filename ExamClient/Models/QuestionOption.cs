using Newtonsoft.Json;

namespace ExamClient.Models
{
    /// <summary>
    /// 题目选项
    /// </summary>
    public class QuestionOption
    {
        /// <summary>
        /// 选项内容
        /// </summary>
        [JsonProperty("answer")]
        public string Answer { get; set; }

        /// <summary>
        /// 选项序号: "1"=A, "2"=B, "3"=C, "4"=D, "5"=E, "6"=F, "T"=正确, "F"=错误
        /// </summary>
        [JsonProperty("zorder")]
        public string ZOrder { get; set; }

        /// <summary>
        /// 获取显示用的选项序号文本
        /// </summary>
        public string DisplayOrder
        {
            get
            {
                switch (ZOrder)
                {
                    case "T": return "正确";
                    case "F": return "错误";
                    case "1": return "A";
                    case "2": return "B";
                    case "3": return "C";
                    case "4": return "D";
                    case "5": return "E";
                    case "6": return "F";
                    default: return ZOrder;
                }
            }
        }
    }
}
