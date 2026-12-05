using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.WebEncoders;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Security;
using PersonalFinance.Domain.Time;
using PersonalFinance.Infrastructure.Configuration;
using PersonalFinance.Infrastructure.Persistence;
using PersonalFinance.Infrastructure.Persistence.SqlServer;
using PersonalFinance.Infrastructure.Security;
using PersonalFinance.Infrastructure.Time;
using PersonalFinance.Services.Security;
using PersonalFinance.Web.Common;
using PersonalFinance.Web.Composition;

// =====================================================================
// Composition root của bản web: nơi duy nhất biết tới tầng Infrastructure.
// Các trang (Pages) chỉ nhận AppServices, không biết dữ liệu nằm ở SQL Server hay trong bộ nhớ.
// =====================================================================
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

AppConfig config;
ILedgerCatalog ledgers;
IClock clock = new SystemClock();
var hasher = new Pbkdf2PasswordHasher();
try
{
    config = AppConfigLoader.Load(builder.Environment.ContentRootPath);

    // Cho phép bật dữ liệu mẫu mà không sửa appsettings.json, VD: dotnet run -- --UseInMemoryDemo=true
    // (biến môi trường UseInMemoryDemo=true cũng được; kiểm thử giao diện dùng cách này).
    if (builder.Configuration.GetValue<bool?>("UseInMemoryDemo") is bool demo)
    {
        config = config with { UseInMemoryDemo = demo };
    }
    if (config.UseInMemoryDemo)
    {
        // Chạy thử: mỗi sổ là một bộ kho trong bộ nhớ, dùng chung cho mọi lượt yêu cầu.
        // Sổ gốc nạp sẵn dữ liệu mẫu; người đăng ký mới nhận một sổ trống.
        ledgers = new InMemoryLedgerCatalog(DemoData.Create(hasher));
    }
    else
    {
        // Chạy thật: chuẩn bị CSDL gốc một lần lúc khởi động (tạo bảng, dữ liệu mẫu nếu còn trống, danh bạ đăng nhập).
        // Mỗi người đăng ký sau có một CSDL riêng, tạo lúc đăng ký.
        string scripts = Path.Combine(AppContext.BaseDirectory, "Database");
        ledgers = SqlServerLedgerCatalog.Prepare(config.ConnectionString, scripts, config.SeedSampleData);
    }
}
catch (AppException ex)
{
    Console.Error.WriteLine("Không khởi động được chương trình:");
    Console.Error.WriteLine(ex.Message);
    return 1;
}

Format.CurrencyCode = config.CurrencyCode == "VND" ? "đ" : config.CurrencyCode;

// Trình diễn: ghim "hôm nay" vào một ngày cố định để dữ liệu mẫu (tháng 11/2026) luôn hiện đúng như kịch bản.
string? demoToday = builder.Configuration["DemoToday"];
if (!string.IsNullOrWhiteSpace(demoToday))
{
    if (!DateOnly.TryParseExact(demoToday.Trim(), "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out DateOnly pinned))
    {
        Console.Error.WriteLine($"Không khởi động được chương trình: DemoToday = \"{demoToday}\" không đúng dạng yyyy-MM-dd.");
        return 1;
    }
    clock = new FixedClock(pinned);
    Console.WriteLine($"Đang ghim ngày hôm nay là {pinned:dd/MM/yyyy} (cấu hình DemoToday).");
}

builder.Services.AddSingleton(config);
builder.Services.AddSingleton<IClock>(clock);
builder.Services.AddSingleton<IPasswordHasher>(hasher);
builder.Services.AddSingleton(ledgers);
builder.Services.AddHttpContextAccessor();

// Mỗi lượt yêu cầu làm việc trên đúng sổ ghi trong cookie đăng nhập.
// SQL Server: mỗi lượt một bộ kho (một kết nối) riêng; chạy thử: bộ kho trong bộ nhớ của sổ đó.
builder.Services.AddScoped(services => CurrentLedger.From(
    services.GetRequiredService<IHttpContextAccessor>().HttpContext?.User, ledgers));
builder.Services.AddScoped<IDataStore>(services => services.GetRequiredService<CurrentLedger>().Store);

// Mỗi lượt yêu cầu: một phiên đăng nhập và một bộ service riêng.
builder.Services.AddScoped<UserSession>();
builder.Services.AddScoped(services => AppServices.Create(
    services.GetRequiredService<CurrentLedger>(),
    ledgers,
    services.GetRequiredService<UserSession>(),
    clock,
    hasher,
    config));

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/dang-nhap";
        options.AccessDeniedPath = "/dang-nhap";
        options.Cookie.Name = "pf.auth";
        options.Cookie.HttpOnly = true;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        // Khách chưa đăng nhập mở địa chỉ gốc thì thấy trang giới thiệu; các trang khác vẫn chuyển tới trang đăng nhập.
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.Redirect(context.Request.Path == "/" ? "/gioi-thieu" : context.RedirectUri);
            return Task.CompletedTask;
        };
    });

// Giữ nguyên chữ tiếng Việt trong HTML (mặc định ASP.NET mã hoá thành &#x...; khó đọc khi xem mã nguồn trang).
builder.Services.Configure<WebEncoderOptions>(options =>
    options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

builder.Services.AddRazorPages(options =>
{
    // Mọi trang đều phải đăng nhập, trừ trang đăng nhập và trang báo lỗi.
    options.Conventions.AuthorizeFolder("/");
    options.Conventions.AllowAnonymousToPage("/frm000_dang_nhap");
    options.Conventions.AllowAnonymousToPage("/frm018_dang_ky");
    options.Conventions.AllowAnonymousToPage("/frm011_gioi_thieu");
    options.Conventions.AllowAnonymousToPage("/frm012_chinh_sach_bao_mat");
    options.Conventions.AllowAnonymousToPage("/frm013_dieu_khoan");
    options.Conventions.AllowAnonymousToPage("/frm014_lien_he");
    options.Conventions.AllowAnonymousToPage("/Error");
}).AddMvcOptions(options =>
{
    // Câu báo lỗi mặc định của ASP.NET khi đọc ô nhập là tiếng Anh ("The value '' is invalid."): đổi sang tiếng Việt.
    var messages = options.ModelBindingMessageProvider;
    messages.SetAttemptedValueIsInvalidAccessor((value, _) =>
        string.IsNullOrWhiteSpace(value) ? "Ô này không được để trống." : $"'{value}' không phải là giá trị hợp lệ.");
    messages.SetValueMustNotBeNullAccessor(_ => "Ô này không được để trống.");
    messages.SetValueIsInvalidAccessor(value => $"'{value}' không phải là giá trị hợp lệ.");
    messages.SetValueMustBeANumberAccessor(_ => "Hãy nhập một số.");
    messages.SetMissingBindRequiredValueAccessor(_ => "Thiếu giá trị bắt buộc.");
});

WebApplication app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
}

app.UseStaticFiles();

if (config.UseInMemoryDemo)
{
    // Dữ liệu mẫu trong bộ nhớ là một bộ kho dùng chung, không an toàn khi nhiều người ghi cùng lúc.
    // Cho các lượt yêu cầu (trừ file tĩnh ở trên) đi qua lần lượt từng lượt một; mỗi lượt chỉ vài mili giây
    // nên nhiều người dùng cùng lúc vẫn thấy mượt. Chế độ SQL Server không cần vì CSDL tự xử lý đồng thời.
    var oneAtATime = new SemaphoreSlim(1, 1);
    app.Use(async (context, next) =>
    {
        await oneAtATime.WaitAsync(context.RequestAborted);
        try
        {
            await next(context);
        }
        finally
        {
            oneAtATime.Release();
        }
    });
}

app.UseRouting();
app.UseAuthentication();
app.UseMiddleware<SessionLoader>();
app.UseAuthorization();
app.MapRazorPages();

app.Run();
return 0;
