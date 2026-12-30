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
    /// "좌표로 선택" 버튼이 실행하는 명령.
    /// X / Y / Z 를 입력받아, 현재 뷰에서 그 좌표에 있는 객체를 선택한다.
    /// (로직은 Core/CoordinateHelper 참고)
    /// </summary>
    [Transaction(TransactionMode.ReadOnly)]
    public class CoordinateSelectCommand : IExternalCommand
    {
        // 대화상자 제목
        private const string FeatureTitle = "좌표로 선택";

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIApplication uiApp = commandData.Application;
            UIDocument uiDoc = uiApp.ActiveUIDocument;

            // 1) 열린 문서 / 뷰 확인
            if (uiDoc == null || uiDoc.Document == null)
            {
                message = "열린 문서가 없습니다.";
                return Result.Failed;
            }

            Document doc = uiDoc.Document;
            View activeView = doc.ActiveView;
            if (activeView == null)
            {
                message = "활성 뷰가 없습니다.";
                return Result.Failed;
            }

            try
            {
                // 2) 좌표 입력창
                var window = new CoordinateInputWindow();
                new WindowInteropHelper(window).Owner = uiApp.MainWindowHandle;

                if (window.ShowDialog() != true)
                    return Result.Cancelled;

                // 3) 그 좌표에 있는 객체 찾기
                CoordinateHelper.FindResult findResult = CoordinateHelper.FindElementsAt(
                    doc, activeView, window.XValue, window.YValue, window.ZValue);

                if (findResult.FoundIds.Count == 0)
                {
                    TaskDialog.Show(FeatureTitle,
                        "그 좌표에 있는 객체를 찾지 못했습니다.\n\n" +
                        "현재 뷰에 보이는 객체만 찾습니다. 숨겨져 있거나 Section Box 밖에 있지 않은지 확인하세요.");
                    return Result.Cancelled;
                }

                // 4) 찾은 객체 선택
                uiDoc.Selection.SetElementIds(findResult.FoundIds);

                // 5) 정확히 맞는 객체가 아니라 근처 객체를 골랐을 때만 알려 준다
                if (findResult.Kind == CoordinateHelper.MatchKind.BoundingBox)
                {
                    TaskDialog.Show(FeatureTitle,
                        "그 좌표에 형상이 직접 닿는 객체는 없어서,\n" +
                        "좌표를 감싸고 있는 가장 작은 객체 1개를 선택했습니다.");
                }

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
