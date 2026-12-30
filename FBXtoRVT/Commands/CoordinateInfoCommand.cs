using System;
using System.Collections.Generic;
using System.Windows.Interop;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FBXtoRVT.Core;
using FBXtoRVT.UI;

namespace FBXtoRVT.Commands
{
    /// <summary>
    /// "좌표 확인" 버튼이 실행하는 명령.
    /// 객체를 선택한 상태에서 실행하면, 각 객체 중심점의 X / Y / Z 를 보여 준다.
    /// (로직은 Core/CoordinateHelper 참고)
    /// </summary>
    [Transaction(TransactionMode.ReadOnly)]
    public class CoordinateInfoCommand : IExternalCommand
    {
        // 대화상자 제목
        private const string FeatureTitle = "좌표 확인";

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

            // 2) 선택 객체 확인
            ICollection<ElementId> selectedIds = uiDoc.Selection.GetElementIds();
            if (selectedIds.Count == 0)
            {
                TaskDialog.Show(FeatureTitle, "객체를 먼저 선택한 뒤 실행하세요.");
                return Result.Cancelled;
            }

            try
            {
                // 3) 객체마다 좌표를 글로 만든다
                var displayLines = new List<string>(); // 창에 보여 줄 글 (이름 + 좌표)
                var copyLines = new List<string>();    // 복사할 글 (좌표만)

                foreach (ElementId id in selectedIds)
                {
                    Element element = doc.GetElement(id);
                    if (element == null) continue;

                    string coordinateText = CoordinateHelper.GetCenterText(element);
                    string categoryName = element.Category != null ? element.Category.Name : "카테고리 없음";

                    displayLines.Add($"[{id}] {categoryName} / {element.Name}");
                    displayLines.Add(coordinateText ?? "(위치 정보가 없는 객체입니다)");
                    displayLines.Add("");

                    if (coordinateText != null)
                        copyLines.Add(coordinateText);
                }

                if (copyLines.Count == 0)
                {
                    TaskDialog.Show(FeatureTitle, "선택한 객체에서 좌표를 얻지 못했습니다.");
                    return Result.Cancelled;
                }

                // 4) 결과창 표시
                var window = new CoordinateResultWindow(
                    string.Join(Environment.NewLine, displayLines).TrimEnd(),
                    string.Join(Environment.NewLine, copyLines));
                new WindowInteropHelper(window).Owner = uiApp.MainWindowHandle;
                window.ShowDialog();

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
