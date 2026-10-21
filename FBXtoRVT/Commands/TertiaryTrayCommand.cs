using System;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FBXtoRVT.Core;

namespace FBXtoRVT.Commands
{
    /// <summary>
    /// "QC" 패널의 "3차 TRAY" 버튼이 실행하는 명령.
    /// 현재 문서 전체의 Cable Tray / Cable Tray Fitting / (Comments 에 TRAY 가 들어간) Generic Models 에
    /// "SK_UTILITY_CATEGORY" = "3차 TRAY" 를 입력한다. (로직은 Core/TertiaryTrayHelper 참고)
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class TertiaryTrayCommand : IExternalCommand
    {
        // 대화상자 제목
        private const string FeatureTitle = "3차 TRAY";

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument uiDoc = commandData.Application.ActiveUIDocument;

            // 1) 열린 문서 확인
            if (uiDoc == null || uiDoc.Document == null)
            {
                message = "열린 문서가 없습니다.";
                return Result.Failed;
            }

            Document doc = uiDoc.Document;

            try
            {
                // 2) 트랜잭션 안에서 파라미터 값 입력
                TertiaryTrayHelper.RunResult runResult;

                using (Transaction tx = new Transaction(doc, "3차 TRAY 입력"))
                {
                    tx.Start();
                    runResult = TertiaryTrayHelper.Run(doc);
                    tx.Commit();
                }

                // 3) 결과 요약 표시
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
