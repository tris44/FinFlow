namespace PersonalFinance.WinForms.Dialogs;

/// <summary>Hộp thoại nhập một dòng chữ (dùng cho đổi tên).</summary>
internal sealed class TextPromptDialog : InputDialog
{
    private readonly TextBox _text = new();
    private readonly Func<string, bool> _commit;

    public TextPromptDialog(string title, string label, string initialText, Func<string, bool> commit)
        : base(title)
    {
        _commit = commit;
        _text.Text = initialText;
        AddRow(label, _text);
    }

    protected override bool TryCommit()
    {
        return _commit(_text.Text);
    }
}
