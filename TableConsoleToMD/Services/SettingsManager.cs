using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using TableConsoleToMD.Models;

namespace TableConsoleToMD.Services
{
    /// <summary>
    /// Загрузка и сохранение пользовательских настроек в JSON-файл в каталоге AppData.
    /// </summary>
    public sealed class SettingsManager
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        public string SettingsPath { get; }

        public SettingsManager()
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "TableConsoleToMD");
            Directory.CreateDirectory(dir);
            SettingsPath = Path.Combine(dir, "settings.json");
        }

        public AppSettings Load()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    string json = File.ReadAllText(SettingsPath);
                    var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                    if (settings != null)
                        return settings;
                }
            }
            catch (Exception ex)
            {
                Logger.Error("Не удалось загрузить настройки, используются значения по умолчанию.", ex);
            }
            return new AppSettings();
        }

        public void Save(AppSettings settings)
        {
            try
            {
                string json = JsonSerializer.Serialize(settings, JsonOptions);
                File.WriteAllText(SettingsPath, json);
            }
            catch (Exception ex)
            {
                Logger.Error("Не удалось сохранить настройки.", ex);
            }
        }
    }
}
