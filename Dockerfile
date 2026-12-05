# Đóng gói FinFlow thành container để chạy trên máy chủ đám mây (VD: Render), mở được từ điện thoại.
# Bản này chạy dữ liệu mẫu trong bộ nhớ (không cần SQL Server): máy chủ khởi động lại thì dữ liệu về như ban đầu.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish src/PersonalFinance.Web -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_ENVIRONMENT=Production \
    UseInMemoryDemo=true \
    DemoToday=2026-11-28
EXPOSE 8080
# Máy chủ đám mây báo cổng qua biến PORT; chạy trên máy thường thì dùng 8080.
CMD ["sh", "-c", "dotnet PersonalFinance.Web.dll --urls http://0.0.0.0:${PORT:-8080}"]
