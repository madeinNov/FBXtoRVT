using System;
using System.Collections.Generic;
using Autodesk.Revit.DB;

namespace FBXtoRVT.Core
{
    /// <summary>
    /// "3차 TRAY" 기능의 핵심 로직.
    ///
    /// 현재 문서 전체에서 아래 객체를 찾아, "SK_UTILITY_CATEGORY" 파라미터에 "3차 TRAY" 를 입력한다.
    ///  - Cable Tray 카테고리 전체
    ///  - Cable Tray Fitting 카테고리 전체
    ///  - Generic Models 중 Comments 값에 "TRAY" 가 들어간 것 (대소문자 무시)
    ///
    /// 이미 "3차 TRAY" 가 들어 있으면 건드리지 않는다.
    /// 파라미터가 없거나, 읽기 전용이거나, 문자열 파라미터가 아니면 실패로 센다.
    /// </summary>
    public static class TertiaryTrayHelper
    {
        // 값을 넣을 파라미터 이름과 넣을 값
        public const string TargetParamName = "SK_UTILITY_CATEGORY";
        public const string TargetValue = "3차 TRAY";

        // Generic Models 를 고를 때 Comments 에서 찾을 글자
        private const string CommentsKeyword = "TRAY";

        /// <summary>
        /// 카테고리 하나의 집계.
        /// </summary>
        public class CategoryCount
        {
            public int TargetCount;        // 대상 객체 수
            public int SetCount;           // 새로 값을 입력한 수
            public int AlreadySetCount;    // 이미 "3차 TRAY" 라서 그대로 둔 수
            public int NoParamCount;       // 파라미터가 없는 수
            public int ReadOnlyCount;      // 읽기 전용이거나 문자열이 아니라 못 넣은 수
        }

        /// <summary>
        /// 실행 결과 요약.
        /// </summary>
        public class RunResult
        {
            public CategoryCount CableTray = new CategoryCount();
            public CategoryCount CableTrayFitting = new CategoryCount();
            public CategoryCount GenericModel = new CategoryCount();

            /// <summary>결과 대화상자에 보여줄 요약 문구.</summary>
            public string BuildSummary()
            {
                return
                    $"'{TargetParamName}' = '{TargetValue}' 입력 결과\n\n" +
                    FormatLine("Cable Tray", CableTray) + "\n" +
                    FormatLine("Cable Tray Fitting", CableTrayFitting) + "\n" +
                    FormatLine("Generic Models (Comments 에 TRAY)", GenericModel);
            }

            /// <summary>카테고리 하나의 집계를 여러 줄로 만든다.</summary>
            private static string FormatLine(string label, CategoryCount c)
            {
                string line = $"{label}: 대상 {c.TargetCount}개\n" +
                              $"  └ 입력 {c.SetCount}개 / 이미 입력됨 {c.AlreadySetCount}개";

                // 실패가 있을 때만 실패 내역을 덧붙인다
                if (c.NoParamCount > 0 || c.ReadOnlyCount > 0)
                {
                    line += $"\n  └ 파라미터 없음 {c.NoParamCount}개 / 입력 불가 {c.ReadOnlyCount}개";
                }

                return line;
            }
        }

        /// <summary>
        /// 메인 실행. (외부에서 Transaction 을 열고 호출해야 함)
        /// </summary>
        public static RunResult Run(Document doc)
        {
            var result = new RunResult();

            // 1) Cable Tray: 전부 대상
            foreach (Element e in CollectByCategory(doc, BuiltInCategory.OST_CableTray))
            {
                ApplyValue(e, result.CableTray);
            }

            // 2) Cable Tray Fitting: 전부 대상
            foreach (Element e in CollectByCategory(doc, BuiltInCategory.OST_CableTrayFitting))
            {
                ApplyValue(e, result.CableTrayFitting);
            }

            // 3) Generic Models: Comments 에 TRAY 가 들어간 것만 대상
            foreach (Element e in CollectByCategory(doc, BuiltInCategory.OST_GenericModel))
            {
                if (!CommentsContains(e, CommentsKeyword)) continue;
                ApplyValue(e, result.GenericModel);
            }

            return result;
        }

        /// <summary>
        /// 문서 전체에서 지정한 카테고리의 객체(타입 제외)를 모은다.
        /// </summary>
        private static IList<Element> CollectByCategory(Document doc, BuiltInCategory category)
        {
            return new FilteredElementCollector(doc)
                .OfCategory(category)
                .WhereElementIsNotElementType()
                .ToElements();
        }

        /// <summary>
        /// 객체의 Comments 값에 키워드가 들어 있는지 (대소문자 무시).
        /// </summary>
        private static bool CommentsContains(Element e, string keyword)
        {
            Parameter comments = e.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS);
            string text = (comments != null) ? comments.AsString() : null;

            return !string.IsNullOrEmpty(text)
                && text.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// 객체 하나에 "SK_UTILITY_CATEGORY" = "3차 TRAY" 를 넣고 결과를 집계한다.
        /// </summary>
        private static void ApplyValue(Element e, CategoryCount count)
        {
            count.TargetCount++;

            Parameter param = e.LookupParameter(TargetParamName);
            if (param == null)
            {
                count.NoParamCount++;
                return;
            }

            // 이미 같은 값이면 그대로 둔다
            if (param.StorageType == StorageType.String && param.AsString() == TargetValue)
            {
                count.AlreadySetCount++;
                return;
            }

            // 읽기 전용이거나 문자열 파라미터가 아니면 넣을 수 없다
            if (param.IsReadOnly || param.StorageType != StorageType.String)
            {
                count.ReadOnlyCount++;
                return;
            }

            if (param.Set(TargetValue))
                count.SetCount++;
            else
                count.ReadOnlyCount++;
        }
    }
}
