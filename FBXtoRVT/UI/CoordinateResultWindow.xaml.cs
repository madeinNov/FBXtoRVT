using System.Runtime.InteropServices;
using System.Windows;

namespace FBXtoRVT.UI
{
    /// <summary>
    /// 선택한 객체의 좌표를 보여 주는 WPF 창. "좌표 복사" 로 클립보드에 담을 수 있다.
    /// </summary>
    public partial class CoordinateResultWindow : Window
    {
        // 복사 버튼을 눌렀을 때 클립보드에 넣을 글 (객체 이름 없이 좌표만)
        private readonly string copyText;

        /// <param name="displayText">창에 보여 줄 글 (객체 이름 + 좌표)</param>
        /// <param name="copyText">복사할 글 (좌표만)</param>
        public CoordinateResultWindow(string displayText, string copyText)
        {
            InitializeComponent();

            ResultBox.Text = displayText;
            this.copyText = copyText;
        }

        private void Copy_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Clipboard.SetDataObject(copyText, true);
                CopyButton.Content = "복사됨";
            }
            catch (ExternalException)
            {
                // 다른 프로그램이 클립보드를 쓰고 있으면 잠깐 실패할 수 있다
                MessageBox.Show(this, "클립보드를 사용할 수 없습니다. 잠시 후 다시 눌러 주세요.",
                    "좌표 확인", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
