using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace FBXtoRVT.UI
{
    /// <summary>
    /// 좌/우 두 칸에 여러 줄을 입력받는 WPF 창.
    ///
    /// 같은 줄 번호끼리 한 쌍이 된다. (좌 1번째 줄 ↔ 우 1번째 줄)
    /// 두 칸의 세로 스크롤은 함께 움직여서, 줄이 많아도 짝을 맞춰 보기 쉽다.
    /// 실행을 누르면 <see cref="Pairs"/> 에 (좌, 우) 목록이 들어간다.
    /// </summary>
    public partial class TwoColumnInputWindow : Window
    {
        /// <summary>
        /// 입력된 (좌, 우) 쌍 목록. 앞뒤 공백은 지우고, 양쪽이 모두 빈 줄은 뺀다.
        /// 한쪽만 비어 있는 줄은 그대로 넣는다. (그 줄을 어떻게 다룰지는 호출한 쪽이 정한다)
        /// </summary>
        public List<(string Left, string Right)> Pairs { get; private set; } = new List<(string, string)>();

        /// <summary>실행을 눌렀을 때의 좌 칸 원본 글자 (다음 실행 때 다시 채우는 용도)</summary>
        public string LeftText => LeftBox.Text;

        /// <summary>실행을 눌렀을 때의 우 칸 원본 글자 (다음 실행 때 다시 채우는 용도)</summary>
        public string RightText => RightBox.Text;

        // 한쪽 스크롤을 따라 다른 쪽을 움직이는 중인지 (서로 계속 따라 움직이는 것을 막음)
        private bool isSyncingScroll;

        /// <param name="title">창 제목</param>
        /// <param name="hint">입력칸 위에 보여줄 안내 문구</param>
        /// <param name="leftLabel">좌 칸 제목</param>
        /// <param name="rightLabel">우 칸 제목</param>
        /// <param name="leftText">좌 칸에 처음 채워 둘 글자</param>
        /// <param name="rightText">우 칸에 처음 채워 둘 글자</param>
        public TwoColumnInputWindow(string title, string hint, string leftLabel, string rightLabel,
            string leftText, string rightText)
        {
            InitializeComponent();

            Title = title;
            HintText.Text = hint ?? "";
            LeftLabel.Text = leftLabel ?? "";
            RightLabel.Text = rightLabel ?? "";
            LeftBox.Text = leftText ?? "";
            RightBox.Text = rightText ?? "";

            // 두 칸의 스크롤을 함께 움직이게 연결
            LeftBox.AddHandler(ScrollViewer.ScrollChangedEvent,
                new ScrollChangedEventHandler((s, e) => SyncScroll(e, RightBox)));
            RightBox.AddHandler(ScrollViewer.ScrollChangedEvent,
                new ScrollChangedEventHandler((s, e) => SyncScroll(e, LeftBox)));

            Loaded += (s, e) => LeftBox.Focus();
        }

        /// <summary>
        /// 한 칸이 세로로 스크롤되면 다른 칸도 같은 위치로 맞춘다.
        /// </summary>
        private void SyncScroll(ScrollChangedEventArgs e, TextBox other)
        {
            if (isSyncingScroll || e.VerticalChange == 0) return;

            isSyncingScroll = true;
            other.ScrollToVerticalOffset(e.VerticalOffset);
            isSyncingScroll = false;
        }

        /// <summary>
        /// 글자를 줄 단위로 나눈다. (줄바꿈 종류와 상관없이)
        /// </summary>
        private static string[] SplitLines(string text)
        {
            return (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            string[] leftLines = SplitLines(LeftBox.Text);
            string[] rightLines = SplitLines(RightBox.Text);

            // 더 긴 쪽 줄 수만큼 짝을 만든다 (짧은 쪽은 빈 값)
            int lineCount = Math.Max(leftLines.Length, rightLines.Length);
            var pairs = new List<(string, string)>();

            for (int i = 0; i < lineCount; i++)
            {
                string left = (i < leftLines.Length) ? leftLines[i].Trim() : "";
                string right = (i < rightLines.Length) ? rightLines[i].Trim() : "";

                if (left.Length == 0 && right.Length == 0) continue;   // 빈 줄은 무시
                pairs.Add((left, right));
            }

            if (pairs.Count == 0)
            {
                MessageBox.Show(this, "입력된 내용이 없습니다.", "입력 확인",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Pairs = pairs;

            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
