using System.Windows;
using System.Windows.Input;

namespace TableConsoleToMD.Views
{
    /// <summary>Простой модальный диалог ввода одной строки.</summary>
    public partial class InputDialog : Window
    {
        public string ResponseText => InputBox.Text;

        public InputDialog(string prompt, string initialValue = "")
        {
            InitializeComponent();
            PromptText.Text = prompt;
            InputBox.Text = initialValue;
            Loaded += (_, _) =>
            {
                InputBox.Focus();
                InputBox.SelectAll();
            };
        }

        /// <summary>Показывает диалог и возвращает введённое значение или null при отмене.</summary>
        public static string? Ask(Window? owner, string prompt, string initialValue = "")
        {
            var dlg = new InputDialog(prompt, initialValue) { Owner = owner };
            return dlg.ShowDialog() == true ? dlg.ResponseText : null;
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void InputBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                DialogResult = true;
            }
        }
    }
}
