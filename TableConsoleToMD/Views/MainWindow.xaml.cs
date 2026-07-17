using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using TableConsoleToMD.ViewModels;

namespace TableConsoleToMD.Views
{
    /// <summary>
    /// Главное окно. Code-behind содержит только взаимодействие, специфичное
    /// для представления (диалоги, drag-and-drop, выбор колонок/строк в DataGrid).
    /// Бизнес-логика находится в <see cref="MainViewModel"/>.
    /// </summary>
    public partial class MainWindow : Window
    {
        private MainViewModel ViewModel => (MainViewModel)DataContext;

        public MainWindow()
        {
            InitializeComponent();

            // Подключаем «хуки» представления к ViewModel.
            ViewModel.ShowPreviewRequested = ShowPreview;
            ViewModel.RequestColumnName = prompt =>
                InputDialog.Ask(this, "Введите имя колонки:", prompt);
            ViewModel.RefreshViewRequested = RefreshGrid;
        }

        /// <summary>
        /// Принудительно перестраивает колонки DataGrid после структурных изменений
        /// (добавление/удаление/переименование колонок, загрузка, отмена).
        /// </summary>
        private void RefreshGrid()
        {
            TableGrid.ItemsSource = null;
            BindingOperations.SetBinding(
                TableGrid,
                ItemsControl.ItemsSourceProperty,
                new Binding(nameof(MainViewModel.TableView)));
        }

        private void ShowPreview(string markdown)
        {
            var window = new PreviewWindow(new PreviewViewModel(markdown)) { Owner = this };
            window.ShowDialog();
        }

        // ----------------------------- Drag & Drop -----------------------------

        private void Window_DragOver(object sender, DragEventArgs e)
        {
            e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop)
                ? DragDropEffects.Copy
                : DragDropEffects.None;
            e.Handled = true;
        }

        private void Window_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop))
                return;

            if (e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
                ViewModel.LoadFileAuto(files[0]);
        }

        // ----------------------------- Строки -----------------------------

        private void RemoveRows_Click(object sender, RoutedEventArgs e)
        {
            var rows = TableGrid.SelectedItems
                .OfType<DataRowView>()
                .ToList();

            if (rows.Count == 0)
            {
                MessageBox.Show("Выберите одну или несколько строк для удаления.", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            ViewModel.RemoveRows(rows);
        }

        // ----------------------------- Колонки -----------------------------

        private void ColumnHeader_MouseDoubleClick(object sender, RoutedEventArgs e)
        {
            if (sender is DataGridColumnHeader header && header.Content is string name)
                ViewModel.RenameColumn(name);
        }

        private void RenameColumn_Click(object sender, RoutedEventArgs e)
        {
            string? name = GetCurrentColumnName();
            if (name == null)
            {
                MessageBox.Show("Сначала выберите ячейку в нужной колонке.", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            ViewModel.RenameColumn(name);
        }

        private void RemoveColumn_Click(object sender, RoutedEventArgs e)
        {
            string? name = GetCurrentColumnName();
            if (name == null)
            {
                MessageBox.Show("Сначала выберите ячейку в нужной колонке.", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            ViewModel.RemoveColumn(name);
        }

        private string? GetCurrentColumnName() => TableGrid.CurrentColumn?.Header as string;

        // ----------------------------- Редактирование -----------------------------

        private void TableGrid_BeginningEdit(object sender, DataGridBeginningEditEventArgs e)
        {
            // Делаем снимок состояния до правки ячейки — для поддержки отмены (Ctrl+Z).
            ViewModel.PushUndo();
        }
    }
}
