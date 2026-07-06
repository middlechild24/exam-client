using System.Collections.Generic;
using ExamClient.Models;

namespace ExamClient.Services
{
    /// <summary>
    /// 开发模式模拟数据服务 — 提供无需后端的测试数据
    /// 用法：ExamClient.exe --page=Exam
    /// </summary>
    public class MockDataService
    {
        private readonly IExamSession _session;

        public MockDataService(IExamSession session = null)
        {
            _session = session ?? ExamSession.Instance;
        }

        /// <summary>
        /// 填充模拟考生信息
        /// </summary>
        public void FillMockStudent()
        {
            _session.CurrentStudent = new StudentInfo
            {
                Zid = "1001",
                StuName = "张三",
                SeatNum = "12",
                ExamSubject = "电工基础",
                Grade = "中级",
                WorkType = "电工",
                ZNum = "20260518001234",
                IdNum = "410123199001011234",
                StartTime = "2026-05-18 09:00:00",
                EndTime = "2026-05-18 11:00:00",
                ExamSite = "郑州市第一考场",
                IpAddress = "192.168.1.100"
            };
        }

        /// <summary>
        /// 填充模拟试卷信息
        /// </summary>
        public void FillMockPaper()
        {
            var paper = new PaperInfo
            {
                PaperId = "PAPER001",
                PandZfen = "20",
                DanxZongfen = "60",
                DuoxZfen = "20",
                AnswerSort = "0",
                JiBie = "中级",
                ToEndTime = 7200000,
                PaperList = new List<QuestionItem>
                {
                    // 判断题
                    new QuestionItem
                    {
                        TitleId = "1", TiHao = "1", TitleType = "20", ProFen = "2",
                        Title = "欧姆定律是电路的基本定律之一。",
                        Options = new List<QuestionOption>
                        {
                            new QuestionOption { Answer = "", ZOrder = "T" },
                            new QuestionOption { Answer = "", ZOrder = "F" }
                        }
                    },
                    new QuestionItem
                    {
                        TitleId = "2", TiHao = "2", TitleType = "20", ProFen = "2",
                        Title = "并联电路中，各支路电压相等。",
                        Options = new List<QuestionOption>
                        {
                            new QuestionOption { Answer = "", ZOrder = "T" },
                            new QuestionOption { Answer = "", ZOrder = "F" }
                        }
                    },
                    // 单选题
                    new QuestionItem
                    {
                        TitleId = "3", TiHao = "3", TitleType = "11", ProFen = "3",
                        Title = "我国交流电的频率是多少赫兹？",
                        Options = new List<QuestionOption>
                        {
                            new QuestionOption { Answer = "25赫兹", ZOrder = "1" },
                            new QuestionOption { Answer = "50赫兹", ZOrder = "2" },
                            new QuestionOption { Answer = "60赫兹", ZOrder = "3" },
                            new QuestionOption { Answer = "100赫兹", ZOrder = "4" }
                        }
                    },
                    new QuestionItem
                    {
                        TitleId = "4", TiHao = "4", TitleType = "11", ProFen = "3",
                        Title = "下列哪种材料是导体？",
                        Options = new List<QuestionOption>
                        {
                            new QuestionOption { Answer = "橡胶", ZOrder = "1" },
                            new QuestionOption { Answer = "塑料", ZOrder = "2" },
                            new QuestionOption { Answer = "铜", ZOrder = "3" },
                            new QuestionOption { Answer = "玻璃", ZOrder = "4" }
                        }
                    },
                    new QuestionItem
                    {
                        TitleId = "5", TiHao = "5", TitleType = "11", ProFen = "3",
                        Title = "安全电压是指多少伏以下？",
                        Options = new List<QuestionOption>
                        {
                            new QuestionOption { Answer = "12V", ZOrder = "1" },
                            new QuestionOption { Answer = "24V", ZOrder = "2" },
                            new QuestionOption { Answer = "36V", ZOrder = "3" },
                            new QuestionOption { Answer = "48V", ZOrder = "4" }
                        }
                    },
                    // 多选题
                    new QuestionItem
                    {
                        TitleId = "6", TiHao = "6", TitleType = "12", ProFen = "4",
                        Title = "下列哪些是电气火灾的灭火器材？",
                        Options = new List<QuestionOption>
                        {
                            new QuestionOption { Answer = "二氧化碳灭火器", ZOrder = "1" },
                            new QuestionOption { Answer = "干粉灭火器", ZOrder = "2" },
                            new QuestionOption { Answer = "泡沫灭火器", ZOrder = "3" },
                            new QuestionOption { Answer = "1211灭火器", ZOrder = "4" }
                        }
                    }
                }
            };

            _session.CurrentPaper = paper;
            _session.RemainingSeconds = 7200;
        }

        /// <summary>
        /// 填充模拟系统配置
        /// </summary>
        public void FillMockConfig()
        {
            _session.SystemConfig = new SystemConfig
            {
                SystemTitle = "鼎星在线考试系统",
                OverMinTime = 30,
                OverPaperType = "2",
                TestType = "1",
                TakePho = "off",
                CatchPhoCount = 0,
                ScoreStop = 15
            };
        }

        /// <summary>
        /// 一键填充所有模拟数据
        /// </summary>
        public void FillAll()
        {
            FillMockStudent();
            FillMockPaper();
            FillMockConfig();
        }
    }
}
