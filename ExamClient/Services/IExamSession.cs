using System.Collections.Generic;
using ExamClient.Models;

namespace ExamClient.Services
{
    /// <summary>
    /// ExamSession 接口 — 支持 DI 注入和单元测试 Mock
    /// </summary>
    public interface IExamSession
    {
        SeatInfo CurrentSeat { get; set; }
        StudentInfo CurrentStudent { get; set; }
        PaperInfo CurrentPaper { get; set; }
        SystemConfig SystemConfig { get; set; }
        bool IsExamStarted { get; set; }
        int CurrentQuestionIndex { get; set; }
        string LocalIpAddress { get; set; }
        int RemainingSeconds { get; set; }
        int ElapsedSeconds { get; set; }
        List<int> RandomCaptureIds { get; set; }
        PaperApiResponse LastPaperResponse { get; set; }
        bool IsMultiSubjectExam { get; set; }
        int CurrentSubjectIndex { get; set; }
        string JiaoJuanType { get; set; }

        void Reset();
        void ResetForNextSubject();
        void InitRandomCaptureIds(int count);
        bool ShouldCapture(int titleId);
    }
}
