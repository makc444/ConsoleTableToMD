using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using TableConsoleToMD.Models;

namespace TableConsoleToMD.Services
{
    /// <summary>
    /// Парсер CSV-файлов на базе CsvHelper. По требованию вся первая строка считается
    /// данными (а не заголовками) — заголовки генерируются автоматически.
    /// </summary>
    public sealed class CsvParser
    {
        private static readonly char[] Candidates = { ',', ';', '\t' };

        public TableData Parse(string filePath, Encoding encoding, DelimiterMode mode)
        {
            string text = File.ReadAllText(filePath, encoding);
            return ParseText(text, mode);
        }

        public TableData ParseText(string text, DelimiterMode mode)
        {
            char delimiter = mode switch
            {
                DelimiterMode.Comma => ',',
                DelimiterMode.Semicolon => ';',
                DelimiterMode.Tab => '\t',
                _ => DetectDelimiter(text)
            };

            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                Delimiter = delimiter.ToString(),
                HasHeaderRecord = false,   // первая строка — это данные
                BadDataFound = null,       // не падать на «грязных» данных
                MissingFieldFound = null,
                DetectColumnCountChanges = false,
                TrimOptions = TrimOptions.None
            };

            var rows = new List<string[]>();
            using var reader = new StringReader(text);
            using var csv = new CsvReader(reader, config);

            while (csv.Read())
            {
                var record = new string[csv.Parser.Count];
                for (int i = 0; i < record.Length; i++)
                    record[i] = csv.GetField(i) ?? string.Empty;
                rows.Add(record);
            }

            if (rows.Count == 0)
                throw new InvalidDataException("Файл не содержит данных.");

            // Заголовки не передаём — они будут сгенерированы как «Колонка N».
            return TableData.FromRows(headers: null, rows: rows);
        }

        /// <summary>
        /// Автоопределение разделителя: берём первые непустые строки и выбираем
        /// кандидата с максимальным и стабильным числом вхождений.
        /// </summary>
        public static char DetectDelimiter(string text)
        {
            var lines = text.Replace("\r\n", "\n").Split('\n')
                .Where(l => l.Trim().Length > 0)
                .Take(10)
                .ToList();

            if (lines.Count == 0)
                return ',';

            char best = ',';
            int bestScore = -1;

            foreach (char c in Candidates)
            {
                var counts = lines.Select(l => l.Count(ch => ch == c)).ToList();
                int min = counts.Min();
                int total = counts.Sum();

                // Хороший разделитель встречается в каждой строке примерно одинаково.
                int score = min > 0 ? total + 100 * min : total;

                if (score > bestScore)
                {
                    bestScore = score;
                    best = c;
                }
            }

            return best;
        }
    }
}
