using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace FBXtoRVT.Commands
{
    /// <summary>
    /// "QC" 패널의 QC 버튼 명령.
    /// 기능은 아직 정해지지 않았으므로, 지금은 "준비 중" 안내만 띄운다.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class QcCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            TaskDialog.Show("QC", "QC 기능은 준비 중입니다.");
            return Result.Succeeded;
        }
    }
}
