using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace TableConsoleToMD.Models
{
    /// <summary>
    /// Модель данных таблицы. Является тонкой обёрткой над <see cref="DataTable"/>,
    /// которая отлично подходит для редактируемого WPF <c>DataGrid</c> с динамическими
    /// колонками (добавление/удаление/переименование) и поддержкой редактирования ячеек.
    /// </summary>
    public sealed class TableData
    {
        public DataTable Table { get; }

        public TableData() : this(new DataTable("Table")) { }

        public TableData(DataTable table)
        {
            Table = table;
        }

        public int RowCount => Table.Rows.Count;
        public int ColumnCount => Table.Columns.Count;

        /// <summary>
        /// Создаёт таблицу из набора заголовков и строк данных.
        /// Если заголовки не заданы, они генерируются как «Колонка 1», «Колонка 2» …
        /// Строки автоматически выравниваются по количеству колонок.
        /// </summary>
        public static TableData FromRows(IReadOnlyList<string>? headers, IReadOnlyList<string[]> rows)
        {
            int columns = Math.Max(
                headers?.Count ?? 0,
                rows.Count == 0 ? 0 : rows.Max(r => r.Length));

            if (columns == 0)
                columns = 1;

            var table = new DataTable("Table");

            for (int c = 0; c < columns; c++)
            {
                string name = headers != null && c < headers.Count && !string.IsNullOrWhiteSpace(headers[c])
                    ? headers[c]
                    : $"Колонка {c + 1}";

                table.Columns.Add(MakeUniqueColumnName(table, name), typeof(string));
            }

            foreach (var row in rows)
            {
                var dr = table.NewRow();
                for (int c = 0; c < columns; c++)
                    dr[c] = c < row.Length ? row[c] : string.Empty;
                table.Rows.Add(dr);
            }

            return new TableData(table);
        }

        /// <summary>Гарантирует уникальность имени колонки в пределах таблицы.</summary>
        public static string MakeUniqueColumnName(DataTable table, string desired)
        {
            string baseName = string.IsNullOrWhiteSpace(desired) ? "Колонка" : desired.Trim();
            string name = baseName;
            int i = 2;
            while (table.Columns.Contains(name))
                name = $"{baseName} ({i++})";
            return name;
        }

        public string[] GetHeaders() =>
            Table.Columns.Cast<DataColumn>().Select(c => c.ColumnName).ToArray();

        public List<string[]> GetRows()
        {
            var result = new List<string[]>(Table.Rows.Count);
            foreach (DataRow row in Table.Rows)
            {
                if (row.RowState == DataRowState.Deleted)
                    continue;
                result.Add(row.ItemArray.Select(v => v?.ToString() ?? string.Empty).ToArray());
            }
            return result;
        }

        /// <summary>Глубокая копия — используется для снимков отмены (Undo).</summary>
        public TableData Clone() => new(Table.Copy());
    }
}
