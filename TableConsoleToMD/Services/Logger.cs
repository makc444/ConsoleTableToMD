using System;
using System.IO;
using System.Text;

namespace TableConsoleToMD.Services
{
    /// <summary>
    /// Простой потокобезопасный логгер ошибок. Пишет в файл <c>error.log</c>
    /// рядом с исполняемым файлом приложения.
    /// </summary>
    public static class Logger
    {
        private static readonly object Sync = new();

        public static string LogPath =>
            Path.Combine(AppContext.BaseDirectory, "error.log");

        public static void Error(string message, Exception? ex = null)
        {
            try
            {
                var sb = new StringBuilder();
                sb.Append('[').Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")).Append("] ");
                sb.AppendLine(message);
                if (ex != null)
                {
                    sb.AppendLine(ex.GetType().FullName + ": " + ex.Message);
                    sb.AppendLine(ex.StackTrace);
                }
                sb.AppendLine(new string('-', 60));

                lock (Sync)
                {
                    File.AppendAllText(LogPath, sb.ToString(), Encoding.UTF8);
                }
            }
            catch
            {
                // Логгер не должен сам бросать исключения.
            }
        }
    }
}
