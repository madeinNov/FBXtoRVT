using System;
using System.Windows;
using System.Windows.Interop;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI;

namespace FBXtoRVT.UI
{
    /// <summary>
    /// QC 버튼을 누르면 뜨는 비모달(modeless) 창.
    ///
    /// - 비모달이라 창이 떠 있는 동안에도 Revit 을 그대로 조작할 수 있다.
    /// - 창을 연 시점의 현재 문서(Doc) 하나를 대상으로 한다.
    /// - 한 번에 하나만 뜬다. 이미 떠 있으면 새로 만들지 않고 앞으로 가져온다.
    /// - 대상 문서가 닫히면 창도 함께 닫힌다. (닫힌 문서를 계속 붙잡고 있으면 오류가 나기 때문)
    ///
    /// ※ 나중에 이 창에서 모델을 "수정" 하는 기능을 넣으려면 ExternalEvent 를 거쳐야 한다.
    ///    비모달 창의 버튼 클릭은 Revit API 를 직접 호출할 수 없는 시점에 실행되기 때문.
    /// </summary>
    public partial class QcWindow : Window
    {
        // 지금 떠 있는 QC 창 (없으면 null). 창이 여러 개 뜨지 않게 하는 데 쓴다.
        private static QcWindow openedWindow;

        // 이 창이 대상으로 삼는 문서
        private readonly Document targetDoc;

        // 문서 닫힘 이벤트를 걸고 풀 때 쓰는 Revit 애플리케이션
        private readonly Autodesk.Revit.ApplicationServices.Application revitApp;

        /// <summary>
        /// QC 창을 띄운다. 이미 떠 있으면 대상 문서를 확인해서
        /// 같은 문서면 앞으로 가져오고, 다른 문서면 닫고 새로 연다.
        /// </summary>
        public static void ShowFor(UIApplication uiApp, Document doc)
        {
            if (openedWindow != null)
            {
                if (openedWindow.targetDoc.Equals(doc))
                {
                    // 같은 문서: 최소화돼 있으면 되살리고 앞으로
                    if (openedWindow.WindowState == WindowState.Minimized)
                        openedWindow.WindowState = WindowState.Normal;
                    openedWindow.Activate();
                    return;
                }

                // 다른 문서: 기존 창을 닫고 새 문서로 다시 연다
                openedWindow.Close();
            }

            var window = new QcWindow(uiApp, doc);

            // Revit 메인 창을 주인(Owner)으로 지정 → Revit 위에 떠 있고, Revit 을 최소화하면 같이 숨는다
            new WindowInteropHelper(window).Owner = uiApp.MainWindowHandle;

            openedWindow = window;
            window.Show();   // Show = 비모달 (ShowDialog 는 모달)
        }

        private QcWindow(UIApplication uiApp, Document doc)
        {
            InitializeComponent();

            targetDoc = doc;
            revitApp = uiApp.Application;

            // 대상 문서 정보 표시
            Title = "QC - " + doc.Title;
            DocTitleText.Text = doc.Title;
            DocPathText.Text = string.IsNullOrEmpty(doc.PathName) ? "(저장되지 않은 문서)" : doc.PathName;
            DocPathText.ToolTip = DocPathText.Text;

            // 대상 문서가 닫히면 창도 닫도록 이벤트 연결
            revitApp.DocumentClosing += OnDocumentClosing;
            Closed += OnWindowClosed;
        }

        /// <summary>
        /// Revit 에서 문서가 닫히려 할 때 호출된다. 대상 문서면 창을 닫는다.
        /// </summary>
        private void OnDocumentClosing(object sender, DocumentClosingEventArgs e)
        {
            if (e.Document != null && e.Document.Equals(targetDoc))
            {
                Close();
            }
        }

        /// <summary>
        /// 창이 닫힌 뒤 정리: 이벤트 연결을 풀고, "떠 있는 창" 기록을 지운다.
        /// </summary>
        private void OnWindowClosed(object sender, EventArgs e)
        {
            revitApp.DocumentClosing -= OnDocumentClosing;

            if (openedWindow == this)
                openedWindow = null;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
