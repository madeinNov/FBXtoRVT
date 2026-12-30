using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace FBXtoRVT.UI
{
    /// <summary>
    /// X / Y / Z 좌표(mm)를 입력받는 WPF 창. 소수와 음수도 입력할 수 있다.
    /// OK 로 닫으면 XValue / YValue / ZValue 에 입력값이 들어간다.
    /// </summary>
    public partial class CoordinateInputWindow : Window
    {
        public double XValue { get; private set; }
        public double YValue { get; private set; }
        public double ZValue { get; private set; }

        // 마지막에 입력한 값. Revit 을 끄기 전까지 다음 실행 때 다시 채워 준다.
        private static string lastX = "";
        private static string lastY = "";
        private static string lastZ = "";

        public CoordinateInputWindow()
        {
            InitializeComponent();

            XBox.Text = lastX;
            YBox.Text = lastY;
            ZBox.Text = lastZ;

            // 어느 칸에 붙여넣어도 "x, y, z" 를 나눠 담을 수 있게 한다
            foreach (TextBox box in new[] { XBox, YBox, ZBox })
            {
                DataObject.AddPastingHandler(box, CoordinateBox_Pasting);

                // Tab 으로 칸을 옮기면 전체 선택 (곧바로 덮어쓸 수 있게)
                box.GotKeyboardFocus += (s, e) => ((TextBox)s).SelectAll();
            }

            // 창이 뜨면 바로 X 칸에 입력할 수 있게 한다
            Loaded += (s, e) => XBox.Focus();
        }

        /// <summary>
        /// 붙여넣는 글이 숫자 3개면 X / Y / Z 칸에 나눠 담는다. 아니면 평소처럼 붙여넣는다.
        /// </summary>
        private void CoordinateBox_Pasting(object sender, DataObjectPastingEventArgs e)
        {
            string pasted = e.DataObject.GetData(typeof(string)) as string;
            if (pasted == null) return;

            // 쉼표 / 공백 / 탭 / 줄바꿈 / 세미콜론으로 나눈다
            string[] parts = pasted.Split(
                new[] { ',', ' ', '\t', '\r', '\n', ';' },
                StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length != 3) return;

            foreach (string part in parts)
            {
                if (!TryParseNumber(part, out _)) return;
            }

            XBox.Text = parts[0];
            YBox.Text = parts[1];
            ZBox.Text = parts[2];
            e.CancelCommand(); // 이미 나눠 담았으므로 원래 붙여넣기는 취소
        }

        /// <summary>글자를 숫자로 변환. (소수점은 항상 '.')</summary>
        private static bool TryParseNumber(string text, out double value)
        {
            return double.TryParse((text ?? "").Trim(), NumberStyles.Float,
                       CultureInfo.InvariantCulture, out value)
                   && double.IsFinite(value);
        }

        /// <summary>입력칸 하나를 읽는다. 숫자가 아니면 안내하고 그 칸으로 이동한다.</summary>
        private bool TryReadBox(TextBox box, string axisName, out double value)
        {
            if (TryParseNumber(box.Text, out value)) return true;

            MessageBox.Show(this, $"{axisName} 칸에 숫자를 입력하세요. (예: -1234.5)\n천 단위 쉼표는 빼 주세요.",
                "입력 확인", MessageBoxButton.OK, MessageBoxImage.Warning);
            box.Focus();
            return false;
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            if (!TryReadBox(XBox, "X", out double x)) return;
            if (!TryReadBox(YBox, "Y", out double y)) return;
            if (!TryReadBox(ZBox, "Z", out double z)) return;

            XValue = x;
            YValue = y;
            ZValue = z;

            // 다음 실행 때 다시 채워 줄 값 기억
            lastX = XBox.Text;
            lastY = YBox.Text;
            lastZ = ZBox.Text;

            DialogResult = true; // 창도 함께 닫힌다
        }
    }
}
