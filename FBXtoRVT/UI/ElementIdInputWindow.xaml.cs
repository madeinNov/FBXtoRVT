using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;

namespace FBXtoRVT.UI
{
    /// <summary>
    /// Element Id 를 입력받는 WPF 창. 쉼표나 공백으로 구분해 여러 개를 넣을 수 있다.
    /// OK 로 닫으면 ElementIdValues 에 입력값이 들어간다. (중복은 제거)
    /// </summary>
    public partial class ElementIdInputWindow : Window
    {
        // Id 사이를 나누는 글자들
        private static readonly char[] Separators = { ',', ';', ' ', '\t', '\r', '\n' };

        public List<long> ElementIdValues { get; private set; } = new List<long>();

        /// <param name="title">창 제목</param>
        /// <param name="hint">입력칸 위에 보여줄 안내 문구</param>
        /// <param name="initialIds">처음에 채워 둘 Id (없으면 빈 목록)</param>
        public ElementIdInputWindow(string title, string hint, IEnumerable<long> initialIds)
        {
            InitializeComponent();

            Title = title;
            HintText.Text = hint;
            IdBox.Text = string.Join(", ", initialIds);

            // 한 줄짜리 입력칸은 여러 줄을 붙여넣으면 첫 줄만 남으므로 직접 처리한다
            DataObject.AddPastingHandler(IdBox, IdBox_Pasting);

            Loaded += (s, e) =>
            {
                IdBox.Focus();
                IdBox.SelectAll();
            };
        }

        /// <summary>여러 줄(엑셀 열 등)을 붙여넣으면 쉼표로 이어서 한 줄로 바꿔 넣는다.</summary>
        private void IdBox_Pasting(object sender, DataObjectPastingEventArgs e)
        {
            string pasted = e.DataObject.GetData(typeof(string)) as string;
            if (pasted == null || pasted.IndexOfAny(new[] { '\r', '\n' }) < 0) return;

            IdBox.SelectedText = string.Join(", ",
                pasted.Split(Separators, StringSplitOptions.RemoveEmptyEntries));
            IdBox.CaretIndex = IdBox.SelectionStart + IdBox.SelectionLength;
            e.CancelCommand();
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            string[] parts = (IdBox.Text ?? "").Split(Separators, StringSplitOptions.RemoveEmptyEntries);
            var values = new List<long>();

            foreach (string part in parts)
            {
                if (!long.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out long value))
                {
                    ShowWarning($"'{part}' 은(는) Element Id 가 아닙니다. 숫자만 입력하세요.");
                    return;
                }

                values.Add(value);
            }

            if (values.Count == 0)
            {
                ShowWarning("Element Id 를 입력하세요.");
                return;
            }

            ElementIdValues = values.Distinct().ToList();
            DialogResult = true; // 창도 함께 닫힌다
        }

        private void ShowWarning(string text)
        {
            MessageBox.Show(this, text, "입력 확인", MessageBoxButton.OK, MessageBoxImage.Warning);
            IdBox.Focus();
        }
    }
}
