using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using TableConsoleToMD.ViewModels;

namespace TableConsoleToMD.Views
{
    /// <summary>
    /// Окно предпросмотра Markdown с простой подсветкой синтаксиса
    /// (разделители «|» и строка-разделитель «---»).
    /// </summary>
    public partial class PreviewWindow : Window
    {
        private static readonly Brush PipeBrush = new SolidColorBrush(Color.FromRgb(0x2D, 0x7D, 0xD2));
        private static readonly Brush SeparatorBrush = new SolidColorBrush(Color.FromRgb(0x9A, 0x9A, 0x9A));
        private static readonly Brush TextBrush = new SolidColorBrush(Color.FromRgb(0x20, 0x20, 0x20));

        public PreviewWindow(PreviewViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            PipeBrush.Freeze();
            SeparatorBrush.Freeze();
            TextBrush.Freeze();
            RenderMarkdown(viewModel.Markdown);
        }

        private void RenderMarkdown(string markdown)
        {
            var doc = new FlowDocument { PagePadding = new Thickness(0) };
            string[] lines = (markdown ?? string.Empty).Replace("\r\n", "\n").Split('\n');

            // Строка-разделитель Markdown-таблицы: только |, -, : и пробелы.
            var separatorRegex = new Regex(@"^\s*\|?[\s\-:|]+\|?\s*$");

            foreach (string line in lines)
            {
                var para = new Paragraph { Margin = new Thickness(0) };

                if (separatorRegex.IsMatch(line) && line.Contains('-'))
                {
                    para.Inlines.Add(new Run(line) { Foreground = SeparatorBrush });
                }
                else
                {
                    // Подсвечиваем символы «|» отдельным цветом.
                    int start = 0;
                    for (int i = 0; i < line.Length; i++)
                    {
                        if (line[i] == '|')
                        {
                            if (i > start)
                                para.Inlines.Add(new Run(line.Substring(start, i - start)) { Foreground = TextBrush });
                            para.Inlines.Add(new Run("|") { Foreground = PipeBrush, FontWeight = FontWeights.Bold });
                            start = i + 1;
                        }
                    }
                    if (start < line.Length)
                        para.Inlines.Add(new Run(line.Substring(start)) { Foreground = TextBrush });
                }

                doc.Blocks.Add(para);
            }

            MarkdownView.Document = doc;
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();
    }
}
