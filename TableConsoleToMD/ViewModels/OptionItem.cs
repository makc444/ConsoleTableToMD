namespace TableConsoleToMD.ViewModels
{
    /// <summary>
    /// Пара «значение + подпись» для привязки к ComboBox
    /// (DisplayMemberPath=Label, SelectedValuePath=Value).
    /// </summary>
    public sealed class OptionItem<T>
    {
        public OptionItem(T value, string label)
        {
            Value = value;
            Label = label;
        }

        public T Value { get; }
        public string Label { get; }
    }
}
