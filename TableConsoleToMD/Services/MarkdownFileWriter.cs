using System.IO;
using System.Text;
using TableConsoleToMD.Models;

namespace TableConsoleToMD.Services
{
    /// <summary>Запись Markdown в файл: создание нового или дозапись в конец.</summary>
    public sealed class MarkdownFileWriter
    {
        public void Write(string filePath, string markdown, SaveMode mode, Encoding encoding)
        {
            if (mode == SaveMode.Append && File.Exists(filePath))
            {
                var sb = new StringBuilder();
                string existing = File.ReadAllText(filePath, encoding);
                sb.Append(existing.TrimEnd('\r', '\n'));
                // Отделяем добавляемую таблицу горизонтальной линией.
                sb.Append("\n\n---\n\n");
                sb.Append(markdown);
                sb.Append('\n');
                File.WriteAllText(filePath, sb.ToString(), encoding);
            }
            else
            {
                File.WriteAllText(filePath, markdown + "\n", encoding);
            }
        }
    }
}
