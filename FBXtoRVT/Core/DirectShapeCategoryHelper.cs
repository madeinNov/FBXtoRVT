using System;
using System.Collections.Generic;
using Autodesk.Revit.DB;

namespace FBXtoRVT.Core
{
    /// <summary>
    /// "DirectShape 장비로 변경" 기능의 핵심 로직.
    ///
    /// Revit 은 이미 만들어진 DirectShape 의 카테고리를 바꿀 수 없다.
    /// 그래서 같은 형상으로 Mechanical Equipment DirectShape 를 새로 만들고, 원본을 삭제한다.
    /// (새로 만들기 때문에 Element Id 가 바뀐다)
    /// </summary>
    public static class DirectShapeCategoryHelper
    {
        // 새로 만들 DirectShape 의 카테고리
        private static readonly ElementId TargetCategoryId =
            new ElementId(BuiltInCategory.OST_MechanicalEquipment);

        /// <summary>객체 1개를 변경한 결과</summary>
        public class ConvertResult
        {
            public ElementId NewId;                                    // 새로 만든 객체 Id
            public List<string> LostParameters = new List<string>();   // 값을 옮기지 못한 파라미터 이름
            public int DependentDeletedCount;                          // 원본과 함께 삭제된 딸린 객체 수 (태그 등)
            public bool HadType;                                       // 원본에 타입이 있었는지 (타입 정보는 옮기지 않음)
        }

        /// <summary>
        /// 변경할 수 없는 객체면 그 이유를 반환. 변경할 수 있으면 null.
        /// </summary>
        public static string GetSkipReason(Document doc, ElementId id)
        {
            Element element = doc.GetElement(id);
            if (element == null) return "현재 문서에 없는 Id";
            if (!(element is DirectShape)) return "DirectShape 가 아님";

            if (element.Category != null && element.Category.Id == TargetCategoryId)
                return "이미 Mechanical Equipment";

            // 그룹/조립품 안의 객체를 지우고 새로 만들면 묶음이 깨지므로 건드리지 않는다
            if (element.GroupId != ElementId.InvalidElementId) return "그룹에 들어 있음 (그룹 해제 후 실행)";
            if (element.AssemblyInstanceId != ElementId.InvalidElementId) return "조립품(Assembly)에 들어 있음";

            // 새 객체는 "지금 활성화된" 디자인 옵션에 만들어지므로, 원본과 다르면 자리가 바뀌어 버린다
            ElementId optionId = element.DesignOption != null
                ? element.DesignOption.Id
                : ElementId.InvalidElementId;
            if (optionId != DesignOption.GetActiveDesignOptionId(doc))
                return "현재 활성화된 디자인 옵션의 객체가 아님";

            return null;
        }

        /// <summary>
        /// DirectShape 1개를 Mechanical Equipment 로 다시 만들고 원본을 삭제한다.
        /// 형상을 온전히 옮길 수 없으면 예외를 던진다. 이때 부르는 쪽에서 되돌리면 원본이 그대로 남는다.
        /// (외부에서 Transaction 을 열고 호출)
        /// </summary>
        public static ConvertResult Convert(Document doc, ElementId oldId)
        {
            var result = new ConvertResult();
            var oldShape = (DirectShape)doc.GetElement(oldId);

            // 1) 원본 형상 읽기
            var geometry = new List<GeometryObject>();
            CollectGeometry(oldShape.get_Geometry(new Options()), geometry);

            if (geometry.Count == 0)
                throw new InvalidOperationException("옮길 형상이 없음");

            // 2) 새 DirectShape 를 만들고 같은 형상을 넣는다
            DirectShape newShape = DirectShape.CreateElement(doc, TargetCategoryId);
            newShape.ApplicationId = oldShape.ApplicationId;
            newShape.ApplicationDataId = oldShape.ApplicationDataId;

            if (!newShape.IsValidShape(geometry))
                throw new InvalidOperationException("Mechanical Equipment 로 옮길 수 없는 형상");

            newShape.SetShape(geometry);

            if (!string.IsNullOrEmpty(oldShape.Name))
                newShape.SetName(oldShape.Name);

            // 3) 형상이 실제로 만들어졌는지 확인한다 (확인 전에는 원본을 지우지 않는다)
            doc.Regenerate();
            if (newShape.get_BoundingBox(null) == null)
                throw new InvalidOperationException("새 객체에 형상이 만들어지지 않음");

            // 4) 파라미터 값 옮기기
            CopyParameters(oldShape, newShape, result.LostParameters);
            result.HadType = oldShape.GetTypeId() != ElementId.InvalidElementId;

            // 5) 원본 삭제 (고정(Pin)되어 있으면 풀고 지운 뒤, 새 객체를 고정한다)
            bool wasPinned = oldShape.Pinned;
            if (wasPinned) oldShape.Pinned = false;

            ICollection<ElementId> deletedIds = doc.Delete(oldId);
            result.DependentDeletedCount = Math.Max(0, deletedIds.Count - 1);

            if (wasPinned) newShape.Pinned = true;

            result.NewId = newShape.Id;
            return result;
        }

        /// <summary>
        /// 형상을 하나씩 꺼내 목록에 담는다.
        /// 타입이 있는 DirectShape 는 형상이 GeometryInstance 안에 들어 있으므로 풀어서 담는다.
        /// </summary>
        private static void CollectGeometry(GeometryElement source, List<GeometryObject> output)
        {
            if (source == null) return;

            foreach (GeometryObject item in source)
            {
                if (item is GeometryInstance instance)
                {
                    // 실제 모델 위치로 옮겨진 형상을 가져온다
                    CollectGeometry(instance.GetInstanceGeometry(), output);
                    continue;
                }

                // Revit 이 가끔 끼워 넣는 빈 Solid 는 제외
                if (item is Solid solid && solid.Faces.Size == 0) continue;

                output.Add(item);
            }
        }

        /// <summary>
        /// 원본에서 사용자가 고칠 수 있는 파라미터 값을 새 객체로 복사한다.
        /// 새 객체에 없거나 넣을 수 없는 것은 이름을 lostNames 에 담는다.
        /// </summary>
        private static void CopyParameters(Element from, Element to, List<string> lostNames)
        {
            foreach (Parameter source in from.Parameters)
            {
                if (source.IsReadOnly || !source.HasValue || IsTypeParameter(source)) continue;

                // 빈 글자는 옮길 필요가 없다
                if (source.StorageType == StorageType.String && string.IsNullOrEmpty(source.AsString())) continue;

                Parameter target = to.get_Parameter(source.Definition);
                bool copied = false;

                try
                {
                    copied = target != null && CopyValue(source, target);
                }
                catch (Exception)
                {
                    // 파라미터 하나 때문에 전체가 실패하지 않도록, 옮기지 못한 것으로만 기록한다
                }

                if (!copied) lostNames.Add(source.Definition.Name);
            }
        }

        /// <summary>패밀리/타입을 가리키는 파라미터인지 검사. (타입은 카테고리가 달라 옮길 수 없다)</summary>
        private static bool IsTypeParameter(Parameter parameter)
        {
            long id = parameter.Id.Value;
            return id == (long)BuiltInParameter.ELEM_TYPE_PARAM
                || id == (long)BuiltInParameter.ELEM_FAMILY_PARAM
                || id == (long)BuiltInParameter.ELEM_FAMILY_AND_TYPE_PARAM;
        }

        /// <summary>값 하나를 복사한다. 이미 같은 값이거나 복사에 성공하면 true.</summary>
        private static bool CopyValue(Parameter source, Parameter target)
        {
            if (source.StorageType != target.StorageType) return false;

            switch (source.StorageType)
            {
                case StorageType.String:
                    return target.AsString() == source.AsString()
                        || (!target.IsReadOnly && target.Set(source.AsString()));

                case StorageType.Double:
                    return (target.HasValue && target.AsDouble() == source.AsDouble())
                        || (!target.IsReadOnly && target.Set(source.AsDouble()));

                case StorageType.Integer:
                    return (target.HasValue && target.AsInteger() == source.AsInteger())
                        || (!target.IsReadOnly && target.Set(source.AsInteger()));

                case StorageType.ElementId:
                    return target.AsElementId() == source.AsElementId()
                        || (!target.IsReadOnly && target.Set(source.AsElementId()));

                default:
                    return false;
            }
        }
    }
}
