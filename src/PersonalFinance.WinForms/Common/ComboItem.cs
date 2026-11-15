namespace PersonalFinance.WinForms.Common;

/// <summary>Một dòng trong ô chọn: chữ hiển thị cho người dùng và giá trị thật đi kèm.</summary>
internal sealed record ComboItem<T>(string Text, T Value)
{
    public override string ToString()
    {
        return Text;
    }
}
