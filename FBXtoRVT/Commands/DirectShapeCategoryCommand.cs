using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Interop;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FBXtoRVT.Core;
using FBXtoRVT.UI;

namespace FBXtoRVT.Commands
{
    /// <summary>
    /// "DirectShape 장비로 변경" 버튼이 실행하는 명령.
    /// Element Id 를 입력받아, 그 DirectShape 를 Mechanical Equipment 로 다시 만든다.
    /// (로직은 Core/DirectShapeCategoryHelper 참고)
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class DirectShapeCategoryCommand : IExternalCommand
    {
        // 대화상자 제목
        private const string FeatureTitle = "DirectShape 장비로 변경";

        // 결과창에 한 번에 보여 줄 최대 줄 수 (너무 길면 창이 화면을 넘어간다)
        private const int MaxResultLines = 15;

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
                // 2) Element Id 입력창 (DirectShape 를 선택해 두었으면 그 Id 를 미리 채운다)
                IEnumerable<long> selectedIds = uiDoc.Selection.GetElementIds()
                    .Where(id => doc.GetElement(id) is DirectShape)
                    .Select(id => id.Value);

                var window = new ElementIdInputWindow(
                    FeatureTitle,
                    "입력한 DirectShape 를 Mechanical Equipment 로 다시 만들고 원본은 삭제합니다.\n" +
                    "여러 개는 쉼표로 구분하세요. Element Id 는 새 번호로 바뀝니다.",
                    selectedIds);
                new WindowInteropHelper(window).Owner = uiApp.MainWindowHandle;

                if (window.ShowDialog() != true)
                    return Result.Cancelled;

                // 3) 객체마다 변경
                var newIds = new List<ElementId>();
                var successLines = new List<string>();
                var failLines = new List<string>();
                var lostParameters = new SortedSet<string>();
                int dependentDeletedCount = 0;
                int hadTypeCount = 0;

                using (Transaction tx = new Transaction(doc, FeatureTitle))
                {
                    tx.Start();

                    foreach (long idValue in window.ElementIdValues)
                    {
                        var oldId = new ElementId(idValue);

                        // 앞 객체를 지울 때 상태가 바뀔 수 있으므로 매번 직전에 검사한다
                        string skipReason = DirectShapeCategoryHelper.GetSkipReason(doc, oldId);
                        if (skipReason != null)
                        {
                            failLines.Add($"{idValue}: {skipReason}");
                            continue;
                        }

                        // 하나가 실패하면 그 객체만 되돌리고(원본 유지) 나머지는 계속한다
                        using (SubTransaction sub = new SubTransaction(doc))
                        {
                            sub.Start();
                            try
                            {
                                DirectShapeCategoryHelper.ConvertResult converted =
                                    DirectShapeCategoryHelper.Convert(doc, oldId);
                                sub.Commit();

                                newIds.Add(converted.NewId);
                                successLines.Add($"{idValue} → {converted.NewId}");
                                lostParameters.UnionWith(converted.LostParameters);
                                dependentDeletedCount += converted.DependentDeletedCount;
                                if (converted.HadType) hadTypeCount++;
                            }
                            catch (Exception ex)
                            {
                                sub.RollBack();
                                failLines.Add($"{idValue}: {ex.Message}");
                            }
                        }
                    }

                    // 바뀐 것이 없으면 실행 취소 목록에 남기지 않는다
                    if (newIds.Count == 0)
                    {
                        tx.RollBack();
                    }
                    else if (tx.Commit() != TransactionStatus.Committed)
                    {
                        message = "Revit 이 변경을 적용하지 않았습니다. 원본은 그대로입니다.";
                        return Result.Failed;
                    }
                }

                // 4) 새로 만든 객체를 선택해 바로 확인할 수 있게 한다
                if (newIds.Count > 0)
                    uiDoc.Selection.SetElementIds(newIds);

                // 5) 결과 요약
                string summary = $"변경: {successLines.Count}개 / 변경 안 됨: {failLines.Count}개";

                if (successLines.Count > 0)
                    summary += "\n\n[기존 Id → 새 Id]\n" + JoinLines(successLines);
                if (failLines.Count > 0)
                    summary += "\n\n[변경 안 됨 - 원본 유지]\n" + JoinLines(failLines);
                if (lostParameters.Count > 0)
                    summary += "\n\n[값을 옮기지 못한 파라미터]\n" + JoinLines(lostParameters.ToList());
                if (hadTypeCount > 0)
                    summary += $"\n\n타입이 있던 {hadTypeCount}개는 타입 정보(타입 이름/타입 파라미터)가 옮겨지지 않았습니다.";
                if (dependentDeletedCount > 0)
                    summary += $"\n\n원본에 딸린 객체(태그, 치수 등) {dependentDeletedCount}개가 함께 삭제되었습니다.";

                TaskDialog.Show(FeatureTitle, summary);
                return newIds.Count > 0 ? Result.Succeeded : Result.Cancelled;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return Result.Failed;
            }
        }

        /// <summary>여러 줄을 하나로 합친다. 너무 많으면 앞부분만 보여 주고 나머지는 개수로 알린다.</summary>
        private static string JoinLines(List<string> lines)
        {
            string text = string.Join("\n", lines.Take(MaxResultLines));
            if (lines.Count > MaxResultLines)
                text += $"\n... 외 {lines.Count - MaxResultLines}개";

            return text;
        }
    }
}
