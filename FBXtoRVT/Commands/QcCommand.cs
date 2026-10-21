using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FBXtoRVT.UI;

namespace FBXtoRVT.Commands
{
    /// <summary>
    /// "QC" 패널의 QC 버튼 명령.
    /// 현재 문서(Doc)를 대상으로 QC 비모달 창을 띄운다. (창 내용은 UI/QcWindow 참고)
    /// </summary>
    [Transaction(TransactionMode.ReadOnly)]
    public class QcCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIApplication uiApp = commandData.Application;
            UIDocument uiDoc = uiApp.ActiveUIDocument;

            // 열린 문서가 없으면 대상이 없으므로 실행하지 않는다
            if (uiDoc == null)
            {
                message = "열린 문서가 없습니다.";
                return Result.Failed;
            }

            // 비모달 창을 띄우고 바로 끝낸다 (창은 Revit 위에 계속 떠 있음)
            QcWindow.ShowFor(uiApp, uiDoc.Document);
            return Result.Succeeded;
        }
    }
}
