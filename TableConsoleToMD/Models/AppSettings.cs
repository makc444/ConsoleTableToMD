namespace TableConsoleToMD.Models
{
    /// <summary>Способ определения разделителя CSV.</summary>
    public enum DelimiterMode
    {
        Auto,
        Comma,
        Semicolon,
        Tab
    }

    /// <summary>Режим сохранения результата в файл.</summary>
    public enum SaveMode
    {
        /// <summary>Создать новый файл (перезаписать).</summary>
        NewFile,

        /// <summary>Добавить таблицу в конец существующего файла.</summary>
        Append
    }

    /// <summary>
    /// Пользовательские настройки приложения. Сериализуются в JSON и хранятся
    /// в каталоге <c>%AppData%\TableConsoleToMD\settings.json</c>.
    /// </summary>
    public sealed class AppSettings
    {
        public string? LastFilePath { get; set; }

        /// <summary>Имя кодировки: «UTF-8», «Windows-1251», «UTF-16».</summary>
        public string EncodingName { get; set; } = "UTF-8";

        public DelimiterMode CsvDelimiter { get; set; } = DelimiterMode.Auto;

        public SaveMode SaveMode { get; set; } = SaveMode.NewFile;
    }
}
