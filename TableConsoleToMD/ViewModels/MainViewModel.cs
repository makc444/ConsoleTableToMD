using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.IO;
using System.Linq;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using TableConsoleToMD.Models;
using TableConsoleToMD.Services;

namespace TableConsoleToMD.ViewModels
{
    /// <summary>
    /// ViewModel главного окна: загрузка данных, редактирование таблицы,
    /// настройки, конвертация и сохранение в Markdown.
    /// </summary>
    public sealed partial class MainViewModel : ObservableObject
    {
        private readonly CsvParser _csvParser = new();
        private readonly AsciiTableParser _asciiParser = new();
        private readonly MarkdownGenerator _markdownGenerator = new();
        private readonly MarkdownFileWriter _fileWriter = new();
        private readonly SettingsManager _settingsManager = new();
        private readonly Stack<TableData> _undoStack = new();

        private bool _loadingSettings;

        // --- Хуки во View (устанавливаются в code-behind), чтобы не нарушать MVVM ---

        /// <summary>Показать окно предпросмотра с переданным Markdown.</summary>
        public Action<string>? ShowPreviewRequested { get; set; }

        /// <summary>Запросить у пользователя имя колонки (диалог ввода). Возврат null — отмена.</summary>
        public Func<string, string?>? RequestColumnName { get; set; }

        /// <summary>Принудительно перестроить колонки DataGrid после структурных изменений.</summary>
        public Action? RefreshViewRequested { get; set; }

        public MainViewModel()
        {
            EncodingOptions = new ObservableCollection<string>(EncodingHelper.SupportedNames);

            DelimiterOptions = new ObservableCollection<OptionItem<DelimiterMode>>
            {
                new(DelimiterMode.Auto, "Авто"),
                new(DelimiterMode.Comma, "Запятая (,)"),
                new(DelimiterMode.Semicolon, "Точка с запятой (;)"),
                new(DelimiterMode.Tab, "Табуляция"),
            };

            SaveModeOptions = new ObservableCollection<OptionItem<SaveMode>>
            {
                new(SaveMode.NewFile, "Создать новый файл"),
                new(SaveMode.Append, "Добавить в конец файла"),
            };

            LoadSettings();
            UpdateStatus();
        }

        // ----------------------------- Свойства данных -----------------------------

        [ObservableProperty]
        private TableData? _tableData;

        /// <summary>Представление таблицы для привязки к DataGrid.</summary>
        public DataView? TableView => TableData?.Table.DefaultView;

        partial void OnTableDataChanged(TableData? value)
        {
            OnPropertyChanged(nameof(TableView));
            UpdateStatus();
        }

        [ObservableProperty]
        private string _statusText = "Готово";

        // ----------------------------- Настройки (combo) -----------------------------

        public ObservableCollection<string> EncodingOptions { get; }
        public ObservableCollection<OptionItem<DelimiterMode>> DelimiterOptions { get; }
        public ObservableCollection<OptionItem<SaveMode>> SaveModeOptions { get; }

        [ObservableProperty] private string _selectedEncoding = "UTF-8";
        [ObservableProperty] private DelimiterMode _selectedDelimiter = DelimiterMode.Auto;
        [ObservableProperty] private SaveMode _selectedSaveMode = SaveMode.NewFile;

        private string? _lastFilePath;

        partial void OnSelectedEncodingChanged(string value) => PersistSettings();
        partial void OnSelectedDelimiterChanged(DelimiterMode value) => PersistSettings();
        partial void OnSelectedSaveModeChanged(SaveMode value) => PersistSettings();

        // ----------------------------- Команды загрузки -----------------------------

        [RelayCommand]
        private void LoadCsv()
        {
            var dlg = new OpenFileDialog
            {
                Title = "Выберите CSV-файл",
                Filter = "CSV / текстовые файлы (*.csv;*.txt)|*.csv;*.txt|Все файлы (*.*)|*.*",
                InitialDirectory = GetInitialDirectory()
            };

            if (dlg.ShowDialog() == true)
                SafeRun(() => LoadCsvFile(dlg.FileName), "Не удалось загрузить CSV-файл.");
        }

        [RelayCommand]
        private void LoadAscii()
        {
            var dlg = new OpenFileDialog
            {
                Title = "Выберите файл с ASCII-таблицей",
                Filter = "Текстовые файлы (*.txt;*.log;*.md)|*.txt;*.log;*.md|Все файлы (*.*)|*.*",
                InitialDirectory = GetInitialDirectory()
            };

            if (dlg.ShowDialog() == true)
                SafeRun(() => LoadAsciiFile(dlg.FileName), "Не удалось разобрать ASCII-таблицу.");
        }

        [RelayCommand]
        private void LoadAsciiFromClipboard()
        {
            SafeRun(() =>
            {
                if (!Clipboard.ContainsText())
                {
                    MessageBox.Show("Буфер обмена не содержит текста.", "Информация",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                string text = Clipboard.GetText();
                SetTable(_asciiParser.Parse(text));
                StatusText = "Таблица загружена из буфера обмена.";
            }, "Не удалось разобрать таблицу из буфера обмена.");
        }

        /// <summary>
        /// Загрузка файла с автоопределением типа (используется при Drag-and-Drop).
        /// </summary>
        public void LoadFileAuto(string path)
        {
            SafeRun(() =>
            {
                string ext = Path.GetExtension(path).ToLowerInvariant();
                if (ext == ".csv")
                {
                    LoadCsvFile(path);
                    return;
                }

                // Определяем по содержимому: есть ли признаки псевдографики.
                string sample = File.ReadAllText(path, EncodingHelper.Resolve(SelectedEncoding));
                if (LooksLikeAsciiTable(sample))
                    LoadAsciiFile(path);
                else
                    LoadCsvFile(path);
            }, "Не удалось загрузить файл.");
        }

        private void LoadCsvFile(string path)
        {
            var encoding = EncodingHelper.Resolve(SelectedEncoding);
            SetTable(_csvParser.Parse(path, encoding, SelectedDelimiter));
            _lastFilePath = path;
            PersistSettings();
            StatusText = $"CSV загружен: {Path.GetFileName(path)}";
        }

        private void LoadAsciiFile(string path)
        {
            var encoding = EncodingHelper.Resolve(SelectedEncoding);
            string text = File.ReadAllText(path, encoding);
            SetTable(_asciiParser.Parse(text));
            _lastFilePath = path;
            PersistSettings();
            StatusText = $"ASCII-таблица загружена: {Path.GetFileName(path)}";
        }

        private static bool LooksLikeAsciiTable(string text)
        {
            // Признаки: символы рамки Unicode либо ASCII-сетка «+---+».
            if (text.IndexOfAny(new[] { '│', '┼', '├', '┤', '┌', '┐', '└', '┘', '─' }) >= 0)
                return true;
            return text.Contains("+--") || text.Contains("--+") || text.Contains("|");
        }

        // ----------------------------- Команды редактирования -----------------------------

        [RelayCommand]
        private void AddRow()
        {
            if (TableData == null) { EnsureEmptyTable(); }
            PushUndo();
            var row = TableData!.Table.NewRow();
            TableData.Table.Rows.Add(row);
            UpdateStatus();
            StatusText = "Строка добавлена.";
        }

        /// <summary>Удаляет указанные строки (вызывается из code-behind по выбору в DataGrid).</summary>
        public void RemoveRows(IEnumerable<DataRowView> rows)
        {
            var list = rows?.ToList();
            if (TableData == null || list == null || list.Count == 0)
                return;

            PushUndo();
            foreach (var rv in list)
            {
                if (rv.Row.RowState != DataRowState.Detached &&
                    rv.Row.RowState != DataRowState.Deleted)
                {
                    rv.Row.Delete();
                }
            }
            TableData.Table.AcceptChanges();
            UpdateStatus();
            StatusText = $"Удалено строк: {list.Count}";
        }

        [RelayCommand]
        private void AddColumn()
        {
            EnsureEmptyTable();
            var data = TableData!;
            string? name = RequestColumnName?.Invoke($"Колонка {data.ColumnCount + 1}");
            if (name == null) // отмена
                return;

            PushUndo();
            string unique = TableData.MakeUniqueColumnName(data.Table,
                string.IsNullOrWhiteSpace(name) ? $"Колонка {data.ColumnCount + 1}" : name);
            data.Table.Columns.Add(unique, typeof(string));
            RefreshViewRequested?.Invoke();
            UpdateStatus();
            StatusText = $"Добавлена колонка «{unique}».";
        }

        /// <summary>Удаляет колонку по имени (из контекстного меню заголовка).</summary>
        public void RemoveColumn(string columnName)
        {
            if (TableData == null || !TableData.Table.Columns.Contains(columnName))
                return;
            if (TableData.ColumnCount <= 1)
            {
                MessageBox.Show("Нельзя удалить единственную колонку.", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            PushUndo();
            TableData.Table.Columns.Remove(columnName);
            RefreshViewRequested?.Invoke();
            UpdateStatus();
            StatusText = $"Колонка «{columnName}» удалена.";
        }

        /// <summary>Переименовывает колонку (двойной клик по заголовку).</summary>
        public void RenameColumn(string oldName)
        {
            if (TableData == null || !TableData.Table.Columns.Contains(oldName))
                return;

            string? newName = RequestColumnName?.Invoke(oldName);
            if (string.IsNullOrWhiteSpace(newName) || newName == oldName)
                return;

            PushUndo();
            string unique = newName.Trim();
            if (TableData.Table.Columns.Contains(unique))
                unique = TableData.MakeUniqueColumnName(TableData.Table, unique);
            TableData.Table.Columns[oldName]!.ColumnName = unique;
            RefreshViewRequested?.Invoke();
            StatusText = $"Колонка переименована в «{unique}».";
        }

        [RelayCommand]
        private void Undo()
        {
            if (_undoStack.Count == 0)
            {
                StatusText = "Нечего отменять.";
                return;
            }
            TableData = _undoStack.Pop();
            RefreshViewRequested?.Invoke();
            StatusText = "Действие отменено.";
        }

        /// <summary>Сохраняет снимок текущей таблицы для возможной отмены.</summary>
        public void PushUndo()
        {
            if (TableData == null)
                return;
            _undoStack.Push(TableData.Clone());
            if (_undoStack.Count > 50)
            {
                // Ограничиваем глубину истории.
                var keep = _undoStack.Take(50).Reverse().ToList();
                _undoStack.Clear();
                foreach (var t in keep)
                    _undoStack.Push(t);
            }
        }

        // ----------------------------- Конвертация / сохранение -----------------------------

        [RelayCommand]
        private void Preview()
        {
            if (!HasData())
                return;
            string md = _markdownGenerator.Generate(TableData!);
            ShowPreviewRequested?.Invoke(md);
        }

        [RelayCommand]
        private void CopyMarkdown()
        {
            if (!HasData())
                return;
            SafeRun(() =>
            {
                Clipboard.SetText(_markdownGenerator.Generate(TableData!));
                StatusText = "Markdown скопирован в буфер обмена.";
            }, "Не удалось скопировать Markdown.");
        }

        [RelayCommand]
        private void SaveMarkdown()
        {
            if (!HasData())
                return;

            var dlg = new SaveFileDialog
            {
                Title = "Сохранить как Markdown",
                Filter = "Markdown (*.md)|*.md|Все файлы (*.*)|*.*",
                DefaultExt = ".md",
                FileName = "table.md",
                InitialDirectory = GetInitialDirectory()
            };

            if (dlg.ShowDialog() != true)
                return;

            SafeRun(() =>
            {
                string md = _markdownGenerator.Generate(TableData!);
                var encoding = EncodingHelper.Resolve(SelectedEncoding);
                _fileWriter.Write(dlg.FileName, md, SelectedSaveMode, encoding);
                _lastFilePath = dlg.FileName;
                PersistSettings();
                StatusText = SelectedSaveMode == SaveMode.Append
                    ? $"Таблица добавлена в {Path.GetFileName(dlg.FileName)}"
                    : $"Файл сохранён: {Path.GetFileName(dlg.FileName)}";
            }, "Не удалось сохранить файл.");
        }

        [RelayCommand]
        private static void Exit() => Application.Current.Shutdown();

        // ----------------------------- Вспомогательное -----------------------------

        private void SetTable(TableData data)
        {
            _undoStack.Clear();
            TableData = data;
            RefreshViewRequested?.Invoke();
        }

        private void EnsureEmptyTable()
        {
            if (TableData == null)
            {
                var table = new DataTable("Table");
                table.Columns.Add("Колонка 1", typeof(string));
                TableData = new TableData(table);
                RefreshViewRequested?.Invoke();
            }
        }

        private bool HasData()
        {
            if (TableData == null || TableData.ColumnCount == 0)
            {
                MessageBox.Show("Нет данных для конвертации. Сначала загрузите таблицу.",
                    "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return false;
            }
            return true;
        }

        private void UpdateStatus()
        {
            if (TableData == null)
                StatusText = "Готово. Загрузите CSV или ASCII-таблицу.";
            else
                StatusText = $"Строк: {TableData.RowCount}    Колонок: {TableData.ColumnCount}";
        }

        private void SafeRun(Action action, string errorMessage)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                Logger.Error(errorMessage, ex);
                MessageBox.Show($"{errorMessage}\n\n{ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string GetInitialDirectory()
        {
            try
            {
                if (!string.IsNullOrEmpty(_lastFilePath))
                {
                    var dir = Path.GetDirectoryName(_lastFilePath);
                    if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                        return dir;
                }
            }
            catch { /* игнор */ }
            return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }

        // ----------------------------- Настройки -----------------------------

        private void LoadSettings()
        {
            _loadingSettings = true;
            try
            {
                var s = _settingsManager.Load();
                _lastFilePath = s.LastFilePath;
                SelectedEncoding = EncodingHelper.SupportedNames.Contains(s.EncodingName)
                    ? s.EncodingName : "UTF-8";
                SelectedDelimiter = s.CsvDelimiter;
                SelectedSaveMode = s.SaveMode;
            }
            finally
            {
                _loadingSettings = false;
            }
        }

        private void PersistSettings()
        {
            if (_loadingSettings)
                return;

            _settingsManager.Save(new AppSettings
            {
                LastFilePath = _lastFilePath,
                EncodingName = SelectedEncoding,
                CsvDelimiter = SelectedDelimiter,
                SaveMode = SelectedSaveMode
            });
        }
    }
}
