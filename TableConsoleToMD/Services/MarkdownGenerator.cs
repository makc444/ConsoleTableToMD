using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TableConsoleToMD.Models;

namespace TableConsoleToMD.Services
{
    /// <summary>
    /// Генератор Markdown-таблиц из <see cref="TableData"/>.
    /// Выполняет экранирование спецсимволов и выравнивает колонки по ширине
    /// для читаемого результата.
    /// </summary>
    public sealed class MarkdownGenerator
    {
        public string Generate(TableData data)
        {
            string[] headers = data.GetHeaders();
            List<string[]> rows = data.GetRows();
            return Generate(headers, rows);
        }

        public string Generate(IReadOnlyList<string> headers, IReadOnlyList<string[]> rows)
        {
            int cols = headers.Count;
            if (cols == 0)
                return string.Empty;

            // Экранируем все ячейки.
            var escapedHeaders = headers.Select(Escape).ToArray();
            var escapedRows = rows
                .Select(r => Enumerable.Range(0, cols)
                    .Select(c => Escape(c < r.Length ? r[c] : string.Empty))
                    .ToArray())
                .ToList();

            // Вычисляем ширину каждой колонки для выравнивания (минимум 3 — под «---»).
            var widths = new int[cols];
            for (int c = 0; c < cols; c++)
            {
                int w = escapedHeaders[c].Length;
                foreach (var row in escapedRows)
                    w = Math.Max(w, row[c].Length);
                widths[c] = Math.Max(w, 3);
            }

            var sb = new StringBuilder();
            AppendRow(sb, escapedHeaders, widths);
            AppendSeparator(sb, widths);
            foreach (var row in escapedRows)
                AppendRow(sb, row, widths);

            return sb.ToString().TrimEnd('\r', '\n');
        }

        private static void AppendRow(StringBuilder sb, string[] cells, int[] widths)
        {
            sb.Append("| ");
            for (int c = 0; c < widths.Length; c++)
            {
                string value = c < cells.Length ? cells[c] : string.Empty;
                sb.Append(value.PadRight(widths[c]));
                sb.Append(c == widths.Length - 1 ? " |" : " | ");
            }
            sb.AppendLine();
        }

        private static void AppendSeparator(StringBuilder sb, int[] widths)
        {
            sb.Append("| ");
            for (int c = 0; c < widths.Length; c++)
            {
                sb.Append(new string('-', widths[c]));
                sb.Append(c == widths.Length - 1 ? " |" : " | ");
            }
            sb.AppendLine();
        }

        /// <summary>
        /// Экранирование под Markdown-таблицу: «|» → «\|», переносы строк → «&lt;br&gt;».
        /// </summary>
        private static string Escape(string? value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            return value
                .Replace("\r\n", "\n")
                .Replace("\r", "\n")
                .Replace("|", "\\|")
                .Replace("\n", "<br>");
        }
    }
}
