using System;
using System.Reflection;
using System.Windows.Media;
using Autodesk.Revit.UI;
using FBXtoRVT.Core;

namespace FBXtoRVT
{
    /// <summary>
    /// 애드인 시작 시 리본에 "FBXtoRVT" 탭과 기능 버튼을 생성하는 진입점.
    ///
    /// 패널 구성 (왼쪽 → 오른쪽)
    ///   1.포어라인     : 포어라인 작업용 기능
    ///   2.SCR          : SCR 작업용 기능
    ///   공용(연결)     : 부품을 장비/배관의 커넥터에 붙이는 기능
    ///   공용(배관)     : 배관을 새로 만드는 기능
    ///   공용(TAP)      : 탭 분기 자리를 정리해 이어 주는 기능
    ///   공용(뷰/가시성): 화면에 무엇을 보여줄지 다루는 기능
    ///   QC             : 모델 품질 점검 기능
    /// </summary>
    public class App : IExternalApplication
    {
        // 리본 탭 이름
        private const string TabName = "FBXtoRVT";

        public Result OnStartup(UIControlledApplication application)
        {
            // 1) 탭 생성 (이미 있으면 예외 무시)
            try
            {
                application.CreateRibbonTab(TabName);
            }
            catch (Exception)
            {
                // 같은 이름 탭이 이미 있으면 그대로 사용
            }

            // 2) 현재 이 DLL 의 경로 (버튼이 실행할 명령 어셈블리)
            string assemblyPath = Assembly.GetExecutingAssembly().Location;

            // ※ 패널 생성 순서 = 리본에 보이는 순서.
            //    패널 안에서는 AddButton 을 호출한 순서 = 버튼이 보이는 순서.
            CreatePoreLinePanel(application, assemblyPath);
            CreateScrPanel(application, assemblyPath);
            CreateCommonConnectPanel(application, assemblyPath);
            CreateCommonPipePanel(application, assemblyPath);
            CreateCommonTapPanel(application, assemblyPath);
            CreateCommonViewPanel(application, assemblyPath);
            CreateQcPanel(application, assemblyPath);

            return Result.Succeeded;
        }

        public Result OnShutdown(UIControlledApplication application)
        {
            return Result.Succeeded;
        }

        // ===== 패널별 버튼 등록 =====

        /// <summary>
        /// "1.포어라인" 패널: 포어라인 작업에서 쓰는 기능.
        /// </summary>
        private void CreatePoreLinePanel(UIControlledApplication application, string assemblyPath)
        {
            RibbonPanel panel = application.CreateRibbonPanel(TabName, "1.포어라인");

            AddButton(panel, assemblyPath,
                "SleeveAdjustButton",
                "타공 슬리브\n조정",
                "FBXtoRVT.Commands.SleeveAdjustCommand",
                "타공 SLEEVE 주변의 DC FLANGE 를 정리하고, 배관에 슬리브를 연결합니다.",
                "패밀리명에 '타공 SLEEVE' 가 포함된 객체의 바운딩 박스를 상부 100mm / 하부 2000mm 로 " +
                "확장한 뒤, 그 안에 중심점이 들어가는 'DC FLANGE' 중 상부면·하부면 중심점에 가장 가까운 " +
                "것을 각각 삭제합니다(최대 2개). 이어서 System Type 이 'Exhaust_Pumping' 인 배관 중 " +
                "끝점이 박스 안에 있는 배관을 찾아, 슬리브의 Primary 커넥터를 상부 배관 커넥터에 " +
                "이동·회전으로 연결하고, 남은 열린 커넥터를 하부 배관 커넥터에 연결합니다.",
                "타", Colors.Firebrick);

            AddButton(panel, assemblyPath,
                "DiagonalPipeButton",
                "대각 배관\n생성기",
                "FBXtoRVT.Commands.DiagonalPipeCommand",
                "평행한 두 배관을 클릭하면 45도 대각 배관을 생성합니다.",
                "첫 배관과 두 번째 배관을 차례로 클릭하면, 배관 방향으로부터 45도인 대각 배관을 " +
                "첫 배관과 동일한 타입·지름으로 생성합니다. 대각 배관의 양 끝점은 두 배관 중심선의 " +
                "연장선 위에 놓여 trim 이 가능하며, 두 중심점을 고려해 완만한 경사로 배치됩니다.",
                "대", Colors.DarkOrange);
        }

        /// <summary>
        /// "2.SCR" 패널: SCR 작업에서 쓰는 기능.
        /// </summary>
        private void CreateScrPanel(UIControlledApplication application, string assemblyPath)
        {
            RibbonPanel panel = application.CreateRibbonPanel(TabName, "2.SCR");

            // "SCR장비&플랜지/NUT" 은 삭제했다. SCR 장비도 Mechanical Equipment 이므로
            // 공용(연결) 패널의 "장비&플랜지 등" 이 그대로 처리한다.

            AddButton(panel, assemblyPath,
                "ElbowAdapterButton",
                "엘보 어댑터\n생성기",
                "FBXtoRVT.Commands.ElbowAdapterCommand",
                "양쪽이 연결된 엘보 조립품에서, 배관 쪽 ADAPTOR 파라미터를 켭니다.",
                "패밀리명에 'ASSEMBLY_ELBOW_ADPT_LOT-FLON' 이 포함된 엘보 조립품 중, End 커넥터가 " +
                "2개이고 둘 다 연결되어 있는 것만 대상으로 합니다. 엘보 중심점에서 가장 가까운 SCR 장비 " +
                "(패밀리명에 'SCRUBBER' 포함)를 그 엘보의 기준 장비로 삼고, 두 커넥터 중 그 장비 " +
                "중심점에서 더 먼 쪽을 고릅니다. 그 먼 쪽 커넥터가 배관과 연결되어 있으면, 해당 커넥터 " +
                "쪽 ADAPTOR 파라미터('ADAPTOR_상' 또는 'ADAPTOR_하')를 체크합니다. 이 패밀리는 " +
                "Primary 커넥터가 '상' 쪽이므로, 먼 쪽이 Primary 면 'ADAPTOR_상' 을 켭니다. " +
                "CLAMP 파라미터는 건드리지 않습니다.",
                "어", Colors.DarkGoldenrod);

            AddButton(panel, assemblyPath,
                "OverlapSelectButton",
                "겹침 객체\n선택",
                "FBXtoRVT.Commands.OverlapSelectCommand",
                "Main 객체의 바운딩 박스 안에 중심점이 들어가는(= 겹치는) Sub 객체를 선택합니다.",
                "실행하면 프리셋(ADPT / BELLOWS ...)을 고르거나 Main / Sub 문자열을 직접 입력받아, " +
                "현재 뷰에서 이름에 Main 이 포함된 객체의 바운딩 박스를 모으고, 이름에 Sub 가 포함된 " +
                "객체의 중심점이 그 박스 안에 들어가면 해당 Sub 객체를 선택합니다. Main 객체 자신은 " +
                "Sub 조건을 만족하더라도 선택하지 않습니다. 겹쳐서 남아 있는 객체를 한 번에 " +
                "확인·정리할 때 씁니다.",
                "겹", Colors.SeaGreen);
        }

        /// <summary>
        /// "공용(연결)" 패널: 부품을 장비/배관의 커넥터에 붙이는 기능.
        /// </summary>
        private void CreateCommonConnectPanel(UIControlledApplication application, string assemblyPath)
        {
            RibbonPanel panel = application.CreateRibbonPanel(TabName, "공용(연결)");

            AddButton(panel, assemblyPath,
                "ElbowConnectButton",
                "ELBOW&\n배관/플랜지",
                "FBXtoRVT.Commands.ElbowConnectCommand",
                "엘보의 열린 커넥터 주변 20mm 안의 FLANGE / 배관 끝점을 찾아 연결합니다.",
                "현재 뷰에서 패밀리명에 'ELBOW' 가 포함되고 열린 커넥터가 있는 객체를 모아, 그 커넥터 " +
                "원점을 중심으로 한 변 20mm 짜리 박스를 만듭니다. 박스 안에 FLANGE 가 있으면 플랜지를 " +
                "이동·회전시켜 엘보에 연결하고, 열린 배관 끝점만 있으면 엘보를 이동·회전시켜 배관에 " +
                "연결합니다. 둘 다 있으면 플랜지를 먼저 붙인 뒤, 플랜지의 반대쪽 열린 커넥터를 배관에 " +
                "연결합니다.",
                "엘", Colors.Teal);

            AddButton(panel, assemblyPath,
                "HopperFlangeButton",
                "HOPPER&\n플랜지",
                "FBXtoRVT.Commands.HopperFlangeCommand",
                "HOPPER 안에 FLANGE 가 딱 1개일 때, 파라미터를 정리하고 HOPPER 를 연결합니다.",
                "현재 뷰에서 패밀리명에 'HOPPER' 가 포함된 객체의 바운딩 박스를 모든 방향으로 50mm 확장한 " +
                "뒤, 그 안에 중심점 또는 커넥터점이 들어가는 FLANGE 가 정확히 1개일 때만 대상으로 " +
                "인식합니다. HOPPER 의 모든 커넥터 굵기(ND)가 서로 같으면 플랜지의 'ND1' 값을 HOPPER 의 " +
                "'ND1' 에 넣습니다(50A/75A 처럼 서로 다르면 넣지 않습니다). 이어서 HOPPER 에 가까운 쪽 " +
                "플랜지 커넥터가 Primary 인지에 따라 NW FLANGE 는 'FLANGE 하'/'FLANGE 상' 을, DC FLANGE 는 " +
                "'FLANGE 상'/'FLANGE 하' 를 해제하고(BLIND FLANGE 는 변경 없음), HOPPER 의 " +
                "Primary 가 아닌 커넥터를 그 플랜지 커넥터에 이동·회전으로 연결합니다.",
                "홉", Colors.Crimson);

            AddButton(panel, assemblyPath,
                "EquipmentFlangeNutButton",
                "장비&\n플랜지 등",
                "FBXtoRVT.Commands.EquipmentFlangeNutCommand",
                "Mechanical Equipment 안의 FLANGE / NUT / VCR / SOCKET 을 장비의 열린 커넥터에 연결합니다. (SCR 장비 포함)",
                "대상은 Mechanical Equipment 카테고리 전체입니다. 장비의 바운딩 박스를 모든 방향으로 20mm " +
                "확장한 뒤 그 안에서 'FLANGE' / 'NUT' / 'VCR' / 'SOCKET_SOCKET_CLEAR PVC' 부품을 찾고, 부품 바운딩 박스 안에 장비의 " +
                "열린 커넥터가 정확히 1개 들어있으면 그 커넥터를 대상으로 인식합니다. FLANGE 는 열린 커넥터가 " +
                "2개이거나 1개(Primary)면 'FLANGE 하' 체크박스를 해제하고 Primary 를 장비에 붙이고, " +
                "1개(Primary 아님)면 'FLANGE 상' 을 해제하고 그 커넥터를 장비에 붙입니다. (NW FLANGE 기준. " +
                "DC FLANGE 와 BELLOWS 는 상/하 반대 — Primary 를 붙이면 'FLANGE 상' 해제) " +
                "NUT 은 파라미터 변경 없이 연결합니다(열린 커넥터 2개면 Primary, 1개면 그 커넥터). " +
                "SOCKET 은 파라미터 변경 없이, 두 커넥터 중 장비 커넥터에 더 가까운 쪽을 붙입니다. " +
                "VCR(예: ASSEMBLY_VCR_STS316L EP)은 파라미터 변경 없이 항상 Primary 커넥터를 " +
                "장비쪽에 붙이며, Primary 가 이미 다른 객체에 붙어 있으면 떼어서 장비에 붙인 뒤 " +
                "그 객체를 반대쪽 커넥터에 다시 붙입니다. (부품이 이동·회전)",
                "V", Colors.DarkCyan);

            AddButton(panel, assemblyPath,
                "ObjectConnectButton",
                "연결",
                "FBXtoRVT.Commands.ObjectConnectCommand",
                "객체 두 개를 차례로 클릭하면 가장 가까운 열린 커넥터끼리 연결합니다. (두 번째 객체가 움직임)",
                "첫 번째 객체, 두 번째 객체를 차례로 클릭합니다. 두 객체의 열린 커넥터 조합 중 " +
                "서로 가장 가까운 한 쌍을 골라 연결하며, 첫 번째 객체는 그대로 두고 두 번째 객체가 " +
                "움직여서 붙습니다. 두 번째 객체가 배관이면 이동하지 않고 배관 길이를 늘리거나 줄여서(Stretch) " +
                "붙이며, 옆으로 어긋난 만큼은 평행이동해 맞춥니다. 배관 축과 상대 커넥터가 마주보지 않아 " +
                "Stretch 로 붙일 수 없으면 배관 길이는 그대로 두고 회전·이동으로 붙입니다. " +
                "같은 객체를 두 번 고르면 취소됩니다. " +
                "경고창이나 결과창은 띄우지 않으며, 조건이 맞지 않으면 아무것도 하지 않습니다.",
                "결", Colors.DarkGreen);
        }

        /// <summary>
        /// "공용(배관)" 패널: 배관을 새로 만드는 기능.
        /// </summary>
        private void CreateCommonPipePanel(UIControlledApplication application, string assemblyPath)
        {
            RibbonPanel panel = application.CreateRibbonPanel(TabName, "공용(배관)");

            // "직각 배관 생성기" 는 사용하지 않기로 해서 버튼(아이콘)을 제거했다.
            // 기능 코드도 Commands/RightAnglePipeCommand.cs, Core/RightAnglePipeHelper.cs 에서
            // 통째로 주석 처리해 두었으므로, 되살리려면 그 두 파일의 주석을 풀고
            // 여기에 AddButton 을 다시 추가하면 된다.
            // (아래 "직각 배관 연결기" 는 이름은 비슷하지만 다른 기능이다.
            //  생성기는 "직각인 두 배관" 을, 연결기는 "평행한 두 배관" 을 대상으로 한다)

            AddButton(panel, assemblyPath,
                "RightAngleConnectButton",
                "직각 배관\n연결기",
                "FBXtoRVT.Commands.RightAngleConnectCommand",
                "평행한 두 배관을 차례로 클릭하면 직각 배관을 만들고 엘보까지 넣어 연결합니다.",
                "평행한 첫 번째 배관, 두 번째 배관을 차례로 클릭합니다. 두 배관 중심선의 공통수선을 " +
                "구해 그 자리에 직각(90도) 배관을 만들고, 양쪽에 엘보를 넣어 세 배관을 하나로 " +
                "연결합니다(대각 배관 생성기의 90도 버전이며, Trim 까지 대신 해 줍니다). 직각 배관은 " +
                "두 배관에서 서로 마주보는 쪽 끝의 가운데에 세우고, 각 배관의 끝을 그 자리까지 " +
                "늘리거나 줄입니다. 이어 붙일 쪽 커넥터에 캡·플랜지·기존 엘보 같은 부품이 붙어 " +
                "있으면 먼저 지웁니다. 배관 타입·System Type·지름은 항상 첫 번째로 고른 배관을 " +
                "따라갑니다. 두 배관이 평행하지 않거나 같은 직선 위에 있으면 실행하지 않습니다.",
                "연", Colors.SteelBlue);

            AddButton(panel, assemblyPath,
                "FlexPipeButton",
                "Flex Pipe\n생성기",
                "FBXtoRVT.Commands.FlexPipeCommand",
                "첫 객체에서 두 번째 객체의 커넥터까지 FLEX PIPE 를 생성합니다.",
                "첫 번째, 두 번째 객체를 차례로 클릭하면 두 객체의 열린 커넥터 사이에 " +
                "'METAL HOSE_STS304(FLEX)' 타입의 FLEX PIPE 를 생성합니다. 지름과 System Type 은 " +
                "첫 객체(사용된 커넥터) 기준이며, 첫 객체에 System Type 이 없으면 Undefined(미지정) " +
                "상태로 그대로 생성합니다. 둘 중 하나라도 열린 커넥터가 없으면 실행하지 않고, " +
                "한 객체에 열린 커넥터가 2개 이상이면 서로의 객체와 가장 가까운 커넥터 쌍을 사용합니다.",
                "F", Colors.OliveDrab);

            AddButton(panel, assemblyPath,
                "ReducerButton",
                "Reducer\n생성기",
                "FBXtoRVT.Commands.ReducerCommand",
                "배관을 클릭하고 지름(mm)을 입력하면, 열린 커넥터에 오토라우팅 리듀서를 넣습니다.",
                "배관을 클릭하면 숫자 입력창(기본값 50)이 뜨고, 클릭한 지점에 가까운 열린 커넥터 " +
                "바깥쪽에 리듀서가 들어갑니다. 배관쪽 지름은 클릭한 배관의 Nominal Diameter 를 " +
                "따르고, 반대쪽 지름은 입력한 값(mm)이 됩니다. 리듀서는 배관 타입의 " +
                "Routing Preferences 에 등록된 Transition 패밀리(= 오토라우팅)를 씁니다. " +
                "리듀서만 단독으로 만들 수는 없으므로, 반대쪽에는 입력한 지름의 배관이 100mm " +
                "길이로 함께 만들어집니다. 클릭한 배관의 길이는 변하지 않고, 리듀서는 커넥터 " +
                "바깥쪽으로 붙습니다. 입력한 지름이 그 배관 타입에 없는 사이즈면 쓸 수 있는 " +
                "사이즈를 알려 주고 아무것도 만들지 않습니다.",
                "R", Colors.Chocolate);
        }

        /// <summary>
        /// "공용(TAP)" 패널: 탭 분기 자리를 정리해 이어 주는 기능.
        /// </summary>
        private void CreateCommonTapPanel(UIControlledApplication application, string assemblyPath)
        {
            RibbonPanel panel = application.CreateRibbonPanel(TabName, "공용(TAP)");

            AddButton(panel, assemblyPath,
                "TapButton",
                "TAP",
                "FBXtoRVT.Commands.TapCommand",
                "선택한 2커넥터 피팅에서 33mm 배관을 만들고, 주변 배관 두 토막을 합친 뒤 캡·회전·탭 연결까지 합니다. (다중 선택 가능)",
                "커넥터 2개짜리 Pipe Fitting 을 선택(여러 개 가능)하고 실행합니다. 피팅을 중심으로 한 변 120mm " +
                "정육면체 박스를 만들고, 그 안에서 캡(커넥터 1개짜리 Pipe Fitting)은 가장 가까운 것 1개, " +
                "배관 끝 커넥터는 가까운 순서로 2개를 고릅니다. 처리 순서: " +
                "① 피팅 커넥터 2개에서 각각 33mm 배관 생성(배관 타입은 피팅 패밀리명을 '_'로 나눈 마지막 단어 " +
                "STS316L BA / STS316L EP, 지름은 커넥터, System Type 은 직선배관). " +
                "② 두 배관을 하나로 합침(긴 배관이 남고 짧은 배관은 삭제, 긴 배관을 짧은 배관 반대쪽 끝까지 연장). " +
                "③ 캡의 규격(ND1)을 배관 ND 와 같게 맞춘 뒤, 캡에 가까운 쪽 33mm 배관 끝에 이동·회전시켜 연결. " +
                "④ 피팅 + 33mm 배관 2개 + 캡을 한 덩어리로 돌려 캡 없는 쪽 커넥터가 직선배관을 향하게 함(이미 향해 있으면 그대로). " +
                "⑤ 캡 없는 쪽 33mm 배관을 직선배관까지 늘려 탭(Takeoff)으로 연결. " +
                "어느 단계가 불가능해도 그 전 단계까지는 남깁니다. 결과창은 띄우지 않습니다. (로그 파일 참고)",
                "T", Colors.DarkMagenta);
        }

        /// <summary>
        /// "공용(뷰/가시성)" 패널: 화면에 무엇을 보여줄지 다루는 기능.
        /// </summary>
        private void CreateCommonViewPanel(UIControlledApplication application, string assemblyPath)
        {
            RibbonPanel panel = application.CreateRibbonPanel(TabName, "공용(뷰/가시성)");

            AddButton(panel, assemblyPath,
                "LinkVisibilityButton",
                "LINK\nON/OFF",
                "FBXtoRVT.Commands.LinkVisibilityCommand",
                "좌표조정 모델(Coordination Model, nwc) 링크를 현재 뷰에서 보이게/안 보이게 토글합니다.",
                "Insert > Coordination Model 로 붙인 Navisworks 링크(.nwc/.nwd)가 대상이며, " +
                "RVT 링크는 건드리지 않습니다. 좌표조정 모델은 Revit 이 카테고리 숨기기나 객체 " +
                "숨기기를 허용하지 않으므로, 'FBXtoRVT 좌표조정모델 ON/OFF' 라는 선택 필터를 만들어 " +
                "현재 뷰에 걸고 그 필터의 가시성을 켜짐 ↔ 꺼짐으로 전환합니다(필터는 V/G 의 Filters " +
                "탭에 보이며, 지워도 다시 만들어집니다). V/G 의 'Coordination Models' 탭 체크는 켜진 " +
                "채로 남고 화면에만 안 보이게 되는 방식입니다. 대화상자 없이 즉시 토글되므로, " +
                "Revit 의 키보드 단축키(사용자 인터페이스 > 단축키)에 등록해 쓰면 편합니다.",
                "L", Colors.SlateGray);

            AddButton(panel, assemblyPath,
                "SectionBoxButton",
                "선택\nSection Box",
                "FBXtoRVT.Commands.SectionBoxCommand",
                "선택한 객체를 감싸는 Section Box 를 50mm 여유를 주어 3D 뷰에 적용합니다.",
                "객체를 선택한 상태에서 실행하면, 선택 객체들의 합쳐진 바운딩 박스에 " +
                "모든 방향으로 50mm 여유(tolerance)를 준 Section Box 를 현재 3D 뷰에 적용합니다. " +
                "3D 뷰에서만 동작합니다.",
                "박", Colors.MediumPurple);
        }

        /// <summary>
        /// "QC" 패널: 모델 품질 점검(QC) 기능.
        /// </summary>
        private void CreateQcPanel(UIControlledApplication application, string assemblyPath)
        {
            RibbonPanel panel = application.CreateRibbonPanel(TabName, "QC");

            // 누르면 현재 문서를 대상으로 QC 비모달 창을 띄운다. (UI/QcWindow)
            // QC 항목은 아직 정하지 않았다.
            AddButton(panel, assemblyPath,
                "QcButton",
                "QC",
                "FBXtoRVT.Commands.QcCommand",
                "현재 문서를 대상으로 QC 창을 띄웁니다. (QC 항목은 준비 중)",
                "현재 열려 있는 문서를 대상으로 QC 창을 띄웁니다. 비모달 창이라 창을 띄운 채로 " +
                "Revit 을 계속 조작할 수 있습니다. 창은 하나만 뜨며, 이미 떠 있으면 앞으로 가져옵니다. " +
                "다른 문서에서 누르면 그 문서 기준으로 다시 열리고, 대상 문서를 닫으면 창도 함께 닫힙니다.",
                "Q", Colors.RoyalBlue);

            AddButton(panel, assemblyPath,
                "TertiaryTrayButton",
                "3차\nTRAY",
                "FBXtoRVT.Commands.TertiaryTrayCommand",
                "Cable Tray / Fitting / TRAY Generic Models 의 'SK_UTILITY_CATEGORY' 에 '3차 TRAY' 를 입력합니다.",
                "현재 문서 전체에서 Cable Tray, Cable Tray Fitting 전부와, Comments 값에 'TRAY' 가 " +
                "들어간 Generic Models 를 찾아 'SK_UTILITY_CATEGORY' 파라미터에 '3차 TRAY' 를 입력합니다. " +
                "(현재 뷰에 안 보이는 객체도 포함, 대소문자 무시) 이미 '3차 TRAY' 인 것은 그대로 둡니다. " +
                "파라미터가 없거나 입력할 수 없는 객체는 결과창에 개수로 알려 줍니다.",
                "3", Colors.DarkSlateBlue);

            AddButton(panel, assemblyPath,
                "SuspectUtilityButton",
                "의심UT\n수정",
                "FBXtoRVT.Commands.SuspectUtilityCommand",
                "좌/우 입력창에 적은 대로 Piping System 의 System Type 을 좌 → 우 로 바꿉니다.",
                "실행하면 좌/우 두 칸짜리 입력창이 뜹니다. 같은 줄끼리 한 쌍이며, 여러 줄을 한 번에 " +
                "넣을 수 있습니다. 현재 문서 전체에서 System Type 이 좌 칸 이름인 Piping System 을 " +
                "우 칸 이름의 System Type 으로 바꿉니다(그 시스템의 배관·피팅도 함께 바뀜). 이름은 " +
                "정확히 같아야 하며, 좌 이름의 타입이나 그 타입을 쓰는 시스템이 없으면 바뀌지 않습니다. " +
                "우 이름의 타입이 문서에 없어도 바뀌지 않습니다. 결과창에 줄마다 결과를 보여 주며, " +
                "입력값은 Revit 을 끄기 전까지 기억합니다.",
                "의", Colors.IndianRed);

            AddButton(panel, assemblyPath,
                "CoordinateSelectButton",
                "좌표로\n선택",
                "FBXtoRVT.Commands.CoordinateSelectCommand",
                "X, Y, Z 좌표(mm)를 입력하면 그 좌표에 있는 객체를 선택합니다.",
                "현재 뷰에 보이는 객체 중에서 찾습니다. 좌표는 mm 단위, Revit 내부 원점 기준입니다. " +
                "먼저 중심점이 그 좌표와 일치하는 객체를 찾고, 없으면 형상이 그 좌표에 걸치는 객체를, " +
                "그것도 없으면 그 좌표를 감싸는 가장 작은 객체 1개를 선택합니다. '좌표 확인' 에서 " +
                "복사한 'x, y, z' 를 입력칸에 그대로 붙여넣을 수 있습니다.",
                "선", Colors.DodgerBlue);

            AddButton(panel, assemblyPath,
                "CoordinateInfoButton",
                "좌표\n확인",
                "FBXtoRVT.Commands.CoordinateInfoCommand",
                "선택한 객체의 X, Y, Z 좌표(mm)를 보여 줍니다. (다중 선택 가능)",
                "객체를 선택한 상태에서 실행하면 객체 중심점(바운딩 박스 중앙)의 X, Y, Z 를 창에 " +
                "보여 줍니다. 좌표는 mm 단위, Revit 내부 원점 기준입니다. '좌표 복사' 버튼으로 " +
                "좌표만 복사할 수 있습니다.",
                "좌", Colors.MediumSeaGreen);

            AddButton(panel, assemblyPath,
                "DirectShapeCategoryButton",
                "DirectShape\n장비로 변경",
                "FBXtoRVT.Commands.DirectShapeCategoryCommand",
                "Element Id 를 입력하면 그 DirectShape 를 Mechanical Equipment 로 다시 만듭니다.",
                "Revit 은 DirectShape 의 카테고리를 직접 바꿀 수 없어서, 같은 형상으로 Mechanical " +
                "Equipment DirectShape 를 새로 만들고 원본을 삭제합니다. Id 는 쉼표로 구분해 여러 개를 " +
                "넣을 수 있고, DirectShape 를 선택한 뒤 실행하면 Id 가 미리 채워집니다. 파라미터 값은 " +
                "옮길 수 있는 것만 옮기며, Element Id 는 새 번호로 바뀝니다. 형상을 옮길 수 없는 객체는 " +
                "원본을 그대로 둡니다. Ctrl+Z 로 되돌릴 수 있습니다.",
                "D", Colors.DarkOrchid);
        }

        // ===== 공통 =====

        /// <summary>
        /// 패널에 버튼 하나를 등록한다. (아이콘은 사각 테두리 + 글자로 코드에서 생성)
        /// </summary>
        /// <param name="buttonId">리본 내부 식별자(중복 불가)</param>
        /// <param name="buttonText">버튼에 보이는 텍스트</param>
        /// <param name="commandClassName">실행할 명령의 전체 클래스명</param>
        /// <param name="glyph">아이콘 가운데 글자</param>
        private void AddButton(RibbonPanel panel, string assemblyPath,
            string buttonId, string buttonText, string commandClassName,
            string toolTip, string longDescription, string glyph, Color color)
        {
            var data = new PushButtonData(buttonId, buttonText, assemblyPath, commandClassName);

            data.ToolTip = toolTip;
            data.LongDescription = longDescription;

            data.LargeImage = IconFactory.Create(32, glyph, color);
            data.Image = IconFactory.Create(16, glyph, color);

            panel.AddItem(data);
        }
    }
}
