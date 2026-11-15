namespace PersonalFinance.WinForms.Dialogs;

/// <summary>Hộp thoại nhập một số tiền (dùng cho đổi hạn mức ngân sách).</summary>
internal sealed class AmountPromptDialog : InputDialog
{
    private readonly NumericUpDown _amount = CreateAmountBox();
    private readonly Func<decimal, bool> _commit;

    public AmountPromptDialog(string title, string label, decimal initialAmount, Func<decimal, bool> commit)
        : base(title)
    {
        _commit = commit;
        _amount.Value = Math.Min(Math.Max(initialAmount, _amount.Minimum), _amount.Maximum);
        AddRow(label, _amount);
    }

    protected override bool TryCommit()
    {
        return _commit(_amount.Value);
    }
}
