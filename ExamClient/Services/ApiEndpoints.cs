namespace ExamClient.Services
{
    /// <summary>
    /// 后端 API 端点常量（P1-2 提取）
    /// </summary>
    public static class ApiEndpoints
    {
        // 座号 & 登录
        public const string GetSystemParameter = "reception/getSystemParamater";
        public const string GetSeatNumber = "reception/getSeatnum";
        public const string SaveSeatNumber = "reception/saveBigSeatnum";
        public const string GetStudentName = "reception/getStuname";
        public const string GetStudentDetailInfo = "reception/getStuDetailInfo";
        public const string SaveLoginIp = "reception/saveLoginIP";
        public const string DealLoginAgain = "reception/dealLoginAgain";

        // 试卷 & 考试
        public const string GetPaperInfo = "reception/getPaperInfo";
        public const string SaveStartExamTime = "reception/saveStartKsTime";
        public const string PushOnlineTime = "reception/pushOnlineTime";
        public const string PushExamAnswer = "reception/pushExamAnswer";
        public const string PushExamPaper = "reception/pushExamPaper";
        public const string GetExamPoint = "reception/getExamPoint";
        public const string CheckTestMode = "reception/checkTestMoshi";

        // Token
        public const string GetAuthToken = "dx/auth";

        // 拍照
        public const string SaveCatchPhoto = "photo/saveCatchphos";
        public const string SaveVerifyPhoto = "photo/saveTakephos2";
    }
}
