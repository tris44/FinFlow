namespace PersonalFinance.UiTests;

/// <summary>
/// Kiểm thử giao diện mở trình duyệt thật nên chậm hơn kiểm thử đơn vị: chỉ chạy khi đặt biến môi trường FINFLOW_UI=1,
/// còn lại báo "bỏ qua" (Skipped). Trình duyệt: biến CHROME_PATH nếu có; không thì Edge trên Windows, Chrome trên Linux/macOS.
/// </summary>
public sealed class UiFactAttribute : FactAttribute
{
    public static bool Enabled => Environment.GetEnvironmentVariable("FINFLOW_UI") == "1";

    public UiFactAttribute()
    {
        if (!Enabled)
        {
            Skip = "Kiểm thử giao diện: đặt FINFLOW_UI=1 rồi chạy lại (cần Edge hoặc Chrome).";
        }
    }
}
