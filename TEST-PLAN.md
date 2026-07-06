# 集成测试计划

## 测试框架

使用 NUnit 3 + Moq（.NET Framework 4.8 兼容）。

## 测试项目结构

```
ExamClient.Tests/
├── ExamClient.Tests.csproj
├── Services/
│   ├── ExamNavigationServiceTests.cs
│   ├── ExamSubmissionServiceTests.cs
│   └── ExamCountdownServiceTests.cs
├── ViewModels/
│   └── ExamViewModelTests.cs
└── Mocks/
    └── MockExamSession.cs
```

## 测试用例

### ExamNavigationService

| ID | 测试 | 输入 | 期望 |
|----|------|------|------|
| NAV-01 | BuildQuestionNumbers 空列表 | questions=null | HasJudge/HasSingle/HasMulti 均为 false |
| NAV-02 | BuildQuestionNumbers 正常数据 | 6题（2判断+3单选+1多选） | 各组数量正确，TiHao 从1递增 |
| NAV-03 | FindQuestionIndex 存在 | titleId="3" | 返回正确索引 |
| NAV-04 | FindQuestionIndex 不存在 | titleId="999" | 返回 -1 |
| NAV-05 | GetPerTypeNumber | 单选第2题（index=3） | 返回 2 |
| NAV-06 | GetAnsweredCount | 3题已答 | 返回 3 |
| NAV-07 | GetUnansweredInfo | 2题未答 | 返回含"2道未答题"的字符串 |

### ExamSubmissionService

| ID | 测试 | 输入 | 期望 |
|----|------|------|------|
| SUB-01 | SubmitAnswerAsync 空答案 | answer="" | 返回 "请选择答案后再提交" |
| SUB-02 | CheckMinSubmitTime 未到时间 | ElapsedSeconds=600, OverMinTime=30 | 返回 "当前开考不满30分钟不能交卷" |
| SUB-03 | CheckMinSubmitTime 已到时间 | ElapsedSeconds=2000, OverMinTime=30 | 返回 null |
| SUB-04 | GetNextPage 200 | code="200" | 返回 "Result" |
| SUB-05 | GetNextPage 307 | code="307" | 返回 "Login"（且 session.Reset() 被调用） |
| SUB-06 | GetNextPage 308 | code="308" | 返回 "Waiting"（且 session.ResetForNextSubject() 被调用） |

### ExamViewModel

| ID | 测试 | 输入 | 期望 |
|----|------|------|------|
| VM-01 | Initialize 加载学生信息 | Mock session 有 Student | StuName/StuExamSubject 正确设置 |
| VM-02 | Initialize 加载试卷 | Mock session 有 Paper | TotalQuestions=6, 题号板构建正确 |
| VM-03 | GoToNext 边界 | CurrentIndex=5（最后一题） | 不执行跳转 |
| VM-04 | GoToPrevious 边界 | CurrentIndex=0 | 不执行跳转 |
| VM-05 | SelectedAnswer 变更 | 选新答案 | IsAnswerModified=true, CanSubmit=true |
| VM-06 | Dispose 清理 | 调用 Dispose() | _cts 被取消, _countdown 被 Dispose |

## 运行方式

在 Windows VM 中：
```bash
cd ExamClient.Tests
nuget restore
msbuild
nunit3-console bin\Debug\ExamClient.Tests.dll
```
