using System;
using System.Windows.Interop;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FBXtoRVT.Core;
using FBXtoRVT.UI;

namespace FBXtoRVT.Commands
{
    /// <summary>
    /// "QC" 패널의 "의심UT 수정" 버튼이 실행하는 명령.
    /// 좌/우 입력창을 띄우고, Piping System 의 System Type 을 좌 이름 → 우 이름으로 바꾼다.
    /// (로직은 Core/SuspectUtilityHelper 참고)
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class SuspectUtilityCommand : IExternalCommand
    {
        // 대화상자 제목
        private const string FeatureTitle = "의심UT 수정";

        // 마지막에 입력한 값. Revit 을 끄기 전까지 다음 실행 때 다시 채워 준다.
        private static string lastLeftText = "";
        private static string lastRightText = "";

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIApplication uiApp = commandData.Application;
            UIDocument uiDoc = uiApp.ActiveUIDocument;

            // 1) 열린 문서 확인
            if (uiDoc == null || uiDoc.Document == null)
            {
                message = "열린 문서가 없습니다.";
                return Result.Failed;
            }

            Document doc = uiDoc.Document;

            try
            {
                // 2) 좌/우 입력창
                var window = new TwoColumnInputWindow(
                    FeatureTitle,
                    "Piping System 의 System Type 을 바꿉니다. 같은 줄끼리 한 쌍입니다.\n" +
                    "좌 칸의 System Type 을 쓰는 Piping System 이 우 칸의 System Type 으로 바뀝니다. " +
                    "(이름은 정확히 같아야 하며, 해당하는 것이 없으면 바뀌지 않습니다)",
                    "변경 전 System Type (좌)",
                    "변경 후 System Type (우)",
                    lastLeftText, lastRightText);

                new WindowInteropHelper(window).Owner = uiApp.MainWindowHandle;

                bool? dialogResult = window.ShowDialog();
                if (dialogResult != true)
                    return Result.Cancelled;

                // 다음 실행 때 다시 채워 줄 값 기억
                lastLeftText = window.LeftText;
                lastRightText = window.RightText;

                // 3) 트랜잭션 안에서 System Type 변경
                SuspectUtilityHelper.RunResult runResult;

                using (Transaction tx = new Transaction(doc, "의심UT 수정"))
                {
                    tx.Start();
                    runResult = SuspectUtilityHelper.Run(doc, window.Pairs);
                    tx.Commit();
                }

                // 4) 결과 요약 표시
                TaskDialog.Show(FeatureTitle, runResult.BuildSummary());
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return Result.Failed;
            }
        }
    }
}
