using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TableConsoleToMD.Models;

namespace TableConsoleToMD.Services
{
    /// <summary>
    /// Парсер «псевдографических» таблиц, скопированных из консоли.
    /// Поддерживает Unicode box-drawing (┌ ─ ┐ │ ├ ┼ ┤ └ ┴ ┬ ┘ и т.п.)
    /// и ASCII-стиль (+, -, =, |). Устойчив к разной ширине колонок и к
    /// многострочным ячейкам (перенос текста внутри одной логической строки).
    /// </summary>
    public sealed class AsciiTableParser
    {
        // Вертикальные разделители ячеек.
        private const string VerticalChars = "│┃║|";

        // Символы, из которых состоят горизонтальные линии/рамки (без содержимого).
        private const string RuleChars =
            "─━┄┅╌╍═┼┿╪╫┬┭┮┯┰┱┲┳┴┵┶┷┸┹┺┻├┝┞┟┠┡┢┣┤┥┦┧┨┩┪┫" +
            "┌┍┎┏┐┑┒┓└┕┖┗┘┙┚┛╔╗╚╝╠╣╦╩╬╦╤╥╧╨╲╱+-=";

        /// <summary>
        /// Разбирает текст ASCII-таблицы в <see cref="TableData"/>.
        /// </summary>
        public TableData Parse(string text)
        {
            var rawLines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

            // 1. Оставляем только содержательные строки таблицы (рамки + строки данных),
            //    отбрасываем пустые строки и текст вокруг таблицы.
            var lines = rawLines
                .Where(l => l.Length > 0 && (IsRule(l) || ContainsVertical(l)))
                .ToList();

            if (lines.Count == 0)
                throw new InvalidDataException("Не найдена таблица в формате псевдографики.");

            // 2. Определяем позиции вертикальных разделителей по строке данных,
            //    в которой их больше всего (таблицы консоли имеют фиксированную ширину).
            var boundaries = DetectBoundaries(lines);
            if (boundaries.Count < 2)
                throw new InvalidDataException("Не удалось определить границы колонок таблицы.");

            // 3. Группируем строки данных в «логические записи»: строки-рамки
            //    (├─┼─┤, ┌──┐, └──┘) служат разделителями записей; несколько подряд
            //    идущих строк данных между рамками — это одна запись с переносами.
            var groups = new List<List<string>>();
            var current = new List<string>();

            foreach (var line in lines)
            {
                if (IsRule(line))
                {
                    if (current.Count > 0)
                    {
                        groups.Add(current);
                        current = new List<string>();
                    }
                }
                else
                {
                    current.Add(line);
                }
            }
            if (current.Count > 0)
                groups.Add(current);

            if (groups.Count == 0)
                throw new InvalidDataException("Таблица не содержит строк данных.");

            // 4. Каждую группу превращаем в массив ячеек (с объединением переносов).
            var records = groups.Select(g => MergeGroup(g, boundaries)).ToList();

            // 5. Первая запись — заголовки, остальные — данные.
            string[] headers = records[0];
            List<string[]> dataRows;

            if (records.Count > 1)
            {
                dataRows = records.Skip(1).ToList();
            }
            else
            {
                // Запасной вариант: разделителя заголовка не было.
                // Первую физическую строку считаем заголовком, остальные — данными.
                var only = groups[0];
                headers = SplitCells(only[0], boundaries);
                dataRows = only.Skip(1)
                    .Select(l => SplitCells(l, boundaries))
                    .ToList();
            }

            return TableData.FromRows(headers, dataRows);
        }

        /// <summary>Определяет x-позиции вертикальных разделителей.</summary>
        private static List<int> DetectBoundaries(List<string> lines)
        {
            // Берём строку данных с максимальным числом вертикальных разделителей.
            string? canonical = lines
                .Where(ContainsVertical)
                .OrderByDescending(l => l.Count(IsVertical))
                .FirstOrDefault();

            canonical ??= lines.OrderByDescending(l => l.Length).First();

            var positions = new List<int>();
            for (int i = 0; i < canonical.Length; i++)
            {
                if (IsVertical(canonical[i]))
                    positions.Add(i);
            }
            return positions;
        }

        /// <summary>
        /// Разбивает одну физическую строку на ячейки по позициям разделителей.
        /// </summary>
        private static string[] SplitCells(string line, List<int> boundaries)
        {
            var cells = new List<string>();
            for (int i = 0; i < boundaries.Count - 1; i++)
            {
                int start = boundaries[i] + 1;
                int end = boundaries[i + 1];

                if (start >= line.Length)
                {
                    cells.Add(string.Empty);
                    continue;
                }

                end = Math.Min(end, line.Length);
                string cell = start < end ? line.Substring(start, end - start) : string.Empty;
                cells.Add(CleanCell(cell));
            }
            return cells.ToArray();
        }

        /// <summary>
        /// Объединяет группу физических строк в одну запись: для каждой колонки
        /// непустые фрагменты из всех строк соединяются пробелом (перенос текста).
        /// </summary>
        private static string[] MergeGroup(List<string> group, List<int> boundaries)
        {
            int cols = boundaries.Count - 1;
            var parts = new List<string>[cols];
            for (int i = 0; i < cols; i++)
                parts[i] = new List<string>();

            foreach (var line in group)
            {
                var cells = SplitCells(line, boundaries);
                for (int c = 0; c < cols; c++)
                {
                    string value = c < cells.Length ? cells[c] : string.Empty;
                    if (value.Length > 0)
                        parts[c].Add(value);
                }
            }

            return parts.Select(p => string.Join(" ", p)).ToArray();
        }

        private static string CleanCell(string cell)
        {
            // Убираем возможные остаточные символы рамки по краям и лишние пробелы.
            return cell.Trim().Trim(RuleChars.ToCharArray()).Trim();
        }

        private static bool IsVertical(char c) => VerticalChars.IndexOf(c) >= 0;

        private static bool ContainsVertical(string line) => line.Any(IsVertical);

        /// <summary>
        /// Строка является «линейкой»/рамкой, если содержит хотя бы один символ
        /// горизонтальной линии и не содержит букв/цифр (т.е. в ней нет данных).
        /// </summary>
        private static bool IsRule(string line)
        {
            bool hasRuleChar = false;
            foreach (char c in line)
            {
                if (char.IsLetterOrDigit(c))
                    return false;
                if (RuleChars.IndexOf(c) >= 0)
                    hasRuleChar = true;
            }
            return hasRuleChar;
        }
    }
}
