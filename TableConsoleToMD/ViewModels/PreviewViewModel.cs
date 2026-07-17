using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace TableConsoleToMD.ViewModels
{
    /// <summary>ViewModel окна предпросмотра Markdown-результата.</summary>
    public sealed partial class PreviewViewModel : ObservableObject
    {
        [ObservableProperty]
        private string _markdown = string.Empty;

        public PreviewViewModel(string markdown)
        {
            Markdown = markdown;
        }

        [RelayCommand]
        private void CopyToClipboard()
        {
            try
            {
                Clipboard.SetText(Markdown);
                MessageBox.Show("Markdown скопирован в буфер обмена.", "Готово",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (System.Exception ex)
            {
                Services.Logger.Error("Не удалось скопировать в буфер обмена.", ex);
                MessageBox.Show("Не удалось скопировать в буфер обмена.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
