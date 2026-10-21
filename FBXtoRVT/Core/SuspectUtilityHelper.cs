using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Plumbing;

namespace FBXtoRVT.Core
{
    /// <summary>
    /// "의심UT 수정" 기능의 핵심 로직.
    ///
    /// 입력받은 (좌, 우) 쌍마다, 현재 문서 전체의 Piping System 중
    /// System Type 이름이 "좌" 인 것을 "우" 타입으로 바꾼다.
    /// (시스템의 타입을 바꾸면 그 시스템에 속한 배관·피팅·부속이 모두 따라 바뀐다)
    ///
    /// 처리 규칙
    ///  - 이름은 앞뒤 공백을 지우고 "정확히 같은" 이름만 찾는다. (대소문자 구분)
    ///  - 좌/우 중 한쪽이 비어 있거나 좌 = 우 이면 건너뛴다.
    ///  - 좌 이름의 System Type 이 없거나, 그 타입을 쓰는 Piping System 이 없으면 바꾸지 않는다. (해당 없음)
    ///  - 우 이름의 System Type 이 문서에 없으면 바꾸지 않는다. (실패)
    ///  - 바꿀 대상은 먼저 전부 정해 두고 나서 바꾼다.
    ///    그래서 "A → B", "B → C" 를 함께 넣어도 A 가 C 까지 연달아 바뀌지 않는다.
    /// </summary>
    public static class SuspectUtilityHelper
    {
        /// <summary>
        /// 줄 하나(좌 → 우)의 처리 결과.
        /// </summary>
        public class LineResult
        {
            public string Left;
            public string Right;
            public string Status;          // [변경] / [해당 없음] / [건너뜀] / [실패]
            public string Detail;          // 사람이 읽을 설명
            public int ChangedCount;       // 타입을 바꾼 Piping System 수
            public int FailedCount;        // 바꾸지 못한 Piping System 수

            // 바꿀 대상 (1단계에서 정해 두고 2단계에서 쓴다)
            public List<ElementId> SystemIds = new List<ElementId>();
            public ElementId NewTypeId;
        }

        /// <summary>
        /// 실행 결과 요약.
        /// </summary>
        public class RunResult
        {
            public List<LineResult> Lines = new List<LineResult>();

            /// <summary>결과 대화상자에 보여줄 요약 문구.</summary>
            public string BuildSummary()
            {
                int changedLines = Lines.Count(l => l.ChangedCount > 0);
                int totalChanged = Lines.Sum(l => l.ChangedCount);

                var sb = new StringBuilder();
                sb.AppendLine($"입력 {Lines.Count}줄 중 {changedLines}줄 변경 (Piping System {totalChanged}개)");
                sb.AppendLine();

                foreach (LineResult l in Lines)
                {
                    sb.AppendLine($"{l.Status} {Show(l.Left)} → {Show(l.Right)} : {l.Detail}");
                }

                return sb.ToString().TrimEnd();
            }

            /// <summary>빈 칸은 (빈칸) 으로 보여준다.</summary>
            private static string Show(string text)
            {
                return string.IsNullOrEmpty(text) ? "(빈칸)" : text;
            }
        }

        /// <summary>
        /// 메인 실행. (외부에서 Transaction 을 열고 호출해야 함)
        /// </summary>
        public static RunResult Run(Document doc, List<(string Left, string Right)> pairs)
        {
            var result = new RunResult();

            // 문서의 Piping System Type 을 이름으로 찾을 수 있게 모아 둔다
            var typesByName = new Dictionary<string, PipingSystemType>(StringComparer.Ordinal);
            foreach (PipingSystemType t in new FilteredElementCollector(doc).OfClass(typeof(PipingSystemType)))
            {
                if (!typesByName.ContainsKey(t.Name)) typesByName[t.Name] = t;
            }

            // 문서의 Piping System (실제 시스템 객체) 전부
            List<PipingSystem> allSystems = new FilteredElementCollector(doc)
                .OfClass(typeof(PipingSystem))
                .Cast<PipingSystem>()
                .ToList();

            // 1단계: 줄마다 바꿀 대상을 정한다 (아직 아무것도 바꾸지 않음)
            foreach (var pair in pairs)
            {
                result.Lines.Add(PlanLine(pair.Left, pair.Right, typesByName, allSystems));
            }

            // 2단계: 정해 둔 대상만 실제로 바꾼다
            foreach (LineResult line in result.Lines)
            {
                if (line.NewTypeId == null) continue;
                ApplyLine(doc, line);
            }

            return result;
        }

        /// <summary>
        /// 줄 하나의 대상을 정한다. 바꿀 수 있으면 NewTypeId 와 SystemIds 를 채운다.
        /// </summary>
        private static LineResult PlanLine(string left, string right,
            Dictionary<string, PipingSystemType> typesByName, List<PipingSystem> allSystems)
        {
            var line = new LineResult { Left = left, Right = right };

            if (string.IsNullOrEmpty(left) || string.IsNullOrEmpty(right))
            {
                line.Status = "[건너뜀]";
                line.Detail = "좌/우 중 한쪽이 비어 있음";
                return line;
            }

            if (left == right)
            {
                line.Status = "[건너뜀]";
                line.Detail = "좌와 우가 같음";
                return line;
            }

            PipingSystemType oldType;
            if (!typesByName.TryGetValue(left, out oldType))
            {
                line.Status = "[해당 없음]";
                line.Detail = "이 이름의 System Type 이 없음";
                return line;
            }

            PipingSystemType newType;
            if (!typesByName.TryGetValue(right, out newType))
            {
                line.Status = "[실패]";
                line.Detail = "바꿀 System Type(우) 이 문서에 없음";
                return line;
            }

            foreach (PipingSystem system in allSystems)
            {
                if (system.GetTypeId() == oldType.Id) line.SystemIds.Add(system.Id);
            }

            if (line.SystemIds.Count == 0)
            {
                line.Status = "[해당 없음]";
                line.Detail = "이 System Type 을 쓰는 Piping System 이 없음";
                return line;
            }

            line.NewTypeId = newType.Id;
            return line;
        }

        /// <summary>
        /// 정해 둔 Piping System 들의 타입을 실제로 바꾸고 결과를 기록한다.
        /// </summary>
        private static void ApplyLine(Document doc, LineResult line)
        {
            foreach (ElementId systemId in line.SystemIds)
            {
                // 앞에서 바꾼 시스템과 합쳐져서 사라졌을 수도 있으므로 다시 조회한다
                var system = doc.GetElement(systemId) as PipingSystem;
                if (system == null) continue;

                if (TryChangeSystemType(doc, system, line.NewTypeId))
                    line.ChangedCount++;
                else
                    line.FailedCount++;
            }

            if (line.ChangedCount > 0)
            {
                line.Status = "[변경]";
                line.Detail = $"Piping System {line.ChangedCount}개";
                if (line.FailedCount > 0) line.Detail += $" (실패 {line.FailedCount}개)";
            }
            else if (line.FailedCount > 0)
            {
                line.Status = "[실패]";
                line.Detail = $"Piping System {line.FailedCount}개 변경 실패";
            }
            else
            {
                line.Status = "[해당 없음]";
                line.Detail = "바꿀 Piping System 이 남아 있지 않음";
            }
        }

        /// <summary>
        /// Piping System 하나의 타입을 바꾼다.
        ///  1) 시스템 객체의 타입을 바로 바꿔 본다.
        ///  2) 안 되면, 그 시스템에 속한 배관(Pipe / Flex Pipe)의 System Type 파라미터를 바꾼다.
        /// 실패하면 그 시도는 되돌리고 false.
        /// </summary>
        private static bool TryChangeSystemType(Document doc, PipingSystem system, ElementId newTypeId)
        {
            // 배관 목록은 바꾸기 전에 미리 모아 둔다 (2번 방법에서 쓴다)
            List<ElementId> pipeIds = CollectPipeIds(system);
            ElementId systemId = system.Id;

            // 1) 시스템 타입 직접 변경
            using (var sub = new SubTransaction(doc))
            {
                try
                {
                    sub.Start();
                    system.ChangeTypeId(newTypeId);
                    sub.Commit();
                    return true;
                }
                catch (Exception ex)
                {
                    if (sub.HasStarted() && !sub.HasEnded()) sub.RollBack();
                    LogUtils.LogError(ex, $"의심UT 수정: 시스템 타입 직접 변경 실패. 시스템 Id={systemId}");
                }
            }

            // 2) 배관의 System Type 파라미터 변경
            if (pipeIds.Count == 0) return false;

            using (var sub = new SubTransaction(doc))
            {
                try
                {
                    sub.Start();

                    foreach (ElementId pipeId in pipeIds)
                    {
                        Element pipe = doc.GetElement(pipeId);
                        Parameter p = pipe?.get_Parameter(BuiltInParameter.RBS_PIPING_SYSTEM_TYPE_PARAM);
                        if (p == null || p.IsReadOnly) continue;

                        p.Set(newTypeId);
                    }

                    sub.Commit();
                    return true;
                }
                catch (Exception ex)
                {
                    if (sub.HasStarted() && !sub.HasEnded()) sub.RollBack();
                    LogUtils.LogError(ex, $"의심UT 수정: 배관 System Type 변경 실패. 시스템 Id={systemId}");
                    return false;
                }
            }
        }

        /// <summary>
        /// 시스템에 속한 배관(Pipe / Flex Pipe) Id 목록.
        /// </summary>
        private static List<ElementId> CollectPipeIds(PipingSystem system)
        {
            var ids = new List<ElementId>();

            ElementSet network = system.PipingNetwork;
            if (network == null) return ids;

            foreach (Element e in network)
            {
                if (e is Pipe || e is FlexPipe) ids.Add(e.Id);
            }

            return ids;
        }
    }
}
