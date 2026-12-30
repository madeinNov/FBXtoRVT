using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Autodesk.Revit.DB;

namespace FBXtoRVT.Core
{
    /// <summary>
    /// "좌표로 선택" / "좌표 확인" 기능의 핵심 로직.
    ///
    /// 두 기능은 같은 기준을 쓴다. 그래서 "좌표 확인" 으로 얻은 값을
    /// "좌표로 선택" 에 그대로 넣으면 같은 객체를 다시 찾을 수 있다.
    ///   - 단위  : mm
    ///   - 원점  : Revit 내부 원점(Internal Origin)
    ///   - 객체의 좌표 : 객체의 중심점(바운딩 박스 중앙)
    /// </summary>
    public static class CoordinateHelper
    {
        // 입력 좌표와 객체 중심점이 이 거리 안이면 "중심점이 일치" 로 본다 (mm)
        private const double CenterToleranceMm = 1.0;

        // 입력 좌표 주변 이 거리 안에 객체 형상이 있으면 "그 좌표에 있다" 로 본다 (mm)
        private const double GeometryToleranceMm = 2.0;

        /// <summary>어떤 기준으로 객체를 찾았는지</summary>
        public enum MatchKind
        {
            None,         // 못 찾음
            Center,       // 중심점이 입력 좌표와 일치
            Geometry,     // 객체 형상이 입력 좌표에 있음
            BoundingBox   // 형상은 없지만 바운딩 박스 안에 입력 좌표가 있음
        }

        /// <summary>좌표로 찾은 결과</summary>
        public class FindResult
        {
            public MatchKind Kind = MatchKind.None;
            public List<ElementId> FoundIds = new List<ElementId>();
        }

        // ===== 1. 좌표 → 객체 =====

        /// <summary>
        /// 현재 뷰에 보이는 객체 중 입력 좌표(mm)에 있는 것을 찾는다.
        /// 정확한 기준부터 차례로 보고, 찾으면 거기서 멈춘다.
        ///   ① 중심점이 일치하는 객체
        ///   ② 형상이 그 좌표에 걸치는 객체
        ///   ③ 바운딩 박스가 그 좌표를 포함하는 객체 중 가장 작은 것 1개
        /// </summary>
        public static FindResult FindElementsAt(Document doc, View view, double xMm, double yMm, double zMm)
        {
            var result = new FindResult();

            var point = new XYZ(
                ElementUtils.MmToFeet(xMm),
                ElementUtils.MmToFeet(yMm),
                ElementUtils.MmToFeet(zMm));

            // 바운딩 박스가 좌표를 포함하는 객체만 먼저 추린다 (빠른 1차 검사)
            var boxFilter = new BoundingBoxContainsPointFilter(
                point, ElementUtils.MmToFeet(GeometryToleranceMm));

            List<Element> candidates = new FilteredElementCollector(doc, view.Id)
                .WhereElementIsNotElementType()
                .WherePasses(boxFilter)
                .Where(IsSelectableModelElement)
                .ToList();

            if (candidates.Count == 0) return result;

            // 규칙 1: 선택 단위는 항상 최상위 패밀리.
            // 내부 부품(Sub-Component)이 걸렸으면 그 부모로 바꿔서 다룬다.
            List<Element> topElements = candidates
                .Select(GetTopElement)
                .GroupBy(e => e.Id)
                .Select(group => group.First())
                .ToList();

            // ① 중심점 일치
            double centerTolerance = ElementUtils.MmToFeet(CenterToleranceMm);
            foreach (Element e in topElements)
            {
                XYZ center = ElementUtils.GetCenter(e);
                if (center != null && center.DistanceTo(point) <= centerTolerance)
                    result.FoundIds.Add(e.Id);
            }

            if (result.FoundIds.Count > 0)
            {
                result.Kind = MatchKind.Center;
                return result;
            }

            // ② 형상 검사: 좌표에 아주 작은 정육면체를 놓고, 거기에 닿는 객체를 찾는다
            Solid probe = CreateProbeCube(point, ElementUtils.MmToFeet(GeometryToleranceMm));
            List<ElementId> candidateIds = candidates.Select(e => e.Id).ToList();

            result.FoundIds = new FilteredElementCollector(doc, candidateIds)
                .WherePasses(new ElementIntersectsSolidFilter(probe))
                .Select(e => GetTopElement(e).Id)
                .Distinct()
                .ToList();

            if (result.FoundIds.Count > 0)
            {
                result.Kind = MatchKind.Geometry;
                return result;
            }

            // ③ 속이 빈 객체나 메시 객체는 ②에서 안 잡히므로 바운딩 박스로 판단한다.
            //    큰 객체의 박스까지 전부 선택되지 않도록 가장 작은 것 하나만 고른다.
            Element smallest = topElements
                .Where(e => ElementUtils.GetWorldBox(e) != null)
                .OrderBy(e => GetDiagonalLength(ElementUtils.GetWorldBox(e)))
                .FirstOrDefault();

            if (smallest != null)
            {
                result.FoundIds.Add(smallest.Id);
                result.Kind = MatchKind.BoundingBox;
            }

            return result;
        }

        /// <summary>
        /// 좌표로 고를 만한 "실제 모델 객체" 인지 검사.
        /// 링크·그룹·시스템·룸처럼 넓은 범위를 통째로 감싸는 것은 뺀다.
        /// </summary>
        private static bool IsSelectableModelElement(Element e)
        {
            if (e is RevitLinkInstance || e is Group || e is AssemblyInstance
                || e is MEPSystem || e is SpatialElement)
                return false;

            Category category = e.Category;
            if (category == null || category.CategoryType != CategoryType.Model) return false;

            // 배관 중심선처럼 다른 카테고리에 딸린 하위 카테고리는 제외
            if (category.Parent != null) return false;

            // 3D 뷰의 Section Box 자체는 제외
            return category.BuiltInCategory != BuiltInCategory.OST_SectionBox;
        }

        /// <summary>Sub-Component 면 최상위 부모 패밀리를, 아니면 자기 자신을 반환.</summary>
        private static Element GetTopElement(Element e)
        {
            Element current = e;
            while (current is FamilyInstance fi && fi.SuperComponent != null)
                current = fi.SuperComponent;

            return current;
        }

        /// <summary>점을 중심으로 각 방향 half 만큼인 작은 정육면체 Solid 를 만든다.</summary>
        private static Solid CreateProbeCube(XYZ center, double half)
        {
            double bottomZ = center.Z - half;

            // 바닥 사각형의 네 꼭짓점 (반시계 방향)
            var p1 = new XYZ(center.X - half, center.Y - half, bottomZ);
            var p2 = new XYZ(center.X + half, center.Y - half, bottomZ);
            var p3 = new XYZ(center.X + half, center.Y + half, bottomZ);
            var p4 = new XYZ(center.X - half, center.Y + half, bottomZ);

            CurveLoop bottomLoop = CurveLoop.Create(new List<Curve>
            {
                Line.CreateBound(p1, p2),
                Line.CreateBound(p2, p3),
                Line.CreateBound(p3, p4),
                Line.CreateBound(p4, p1)
            });

            // 바닥 사각형을 위로 밀어 올려 정육면체로 만든다
            return GeometryCreationUtilities.CreateExtrusionGeometry(
                new List<CurveLoop> { bottomLoop }, XYZ.BasisZ, half * 2);
        }

        /// <summary>박스의 대각선 길이 (크기 비교용)</summary>
        private static double GetDiagonalLength(ElementUtils.WorldBox box)
        {
            return box.Min.DistanceTo(box.Max);
        }

        // ===== 2. 객체 → 좌표 =====

        /// <summary>
        /// 객체 중심점을 "x, y, z" (mm, 소수 둘째 자리) 문자열로 반환. 위치가 없으면 null.
        /// "좌표로 선택" 입력창에 그대로 붙여넣을 수 있는 형식이다.
        /// </summary>
        public static string GetCenterText(Element e)
        {
            XYZ center = ElementUtils.GetCenter(e);
            if (center == null) return null;

            return FormatMm(center.X) + ", " + FormatMm(center.Y) + ", " + FormatMm(center.Z);
        }

        /// <summary>내부 단위(feet) 값을 mm 문자열로 변환.</summary>
        private static string FormatMm(double feet)
        {
            double mm = Math.Round(UnitUtils.ConvertFromInternalUnits(feet, UnitTypeId.Millimeters), 2);
            if (mm == 0) mm = 0; // "-0.00" 으로 표시되는 것 방지

            return mm.ToString("0.00", CultureInfo.InvariantCulture);
        }
    }
}
