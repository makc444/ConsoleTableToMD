using System;
using System.Text;

namespace TableConsoleToMD.Services
{
    /// <summary>
    /// Помощник по работе с кодировками. Регистрирует провайдер кодовых страниц,
    /// чтобы был доступен Windows-1251 в .NET 8.
    /// </summary>
    public static class EncodingHelper
    {
        public static readonly string[] SupportedNames = { "UTF-8", "Windows-1251", "UTF-16" };

        static EncodingHelper()
        {
            // Без этого Windows-1251 недоступен в .NET Core / .NET 5+.
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }

        public static Encoding Resolve(string? name)
        {
            return name switch
            {
                "Windows-1251" => Encoding.GetEncoding(1251),
                "UTF-16" => Encoding.Unicode,
                _ => new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)
            };
        }
    }
}
