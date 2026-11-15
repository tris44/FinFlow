@echo off
rem Dong goi chuong trinh thanh mot file .exe chay duoc tren may khong cai .NET.
dotnet publish src\PersonalFinance.WinForms -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
echo.
echo Xong. Chep ca thu muc "publish" sang may khac va chay PersonalFinance.WinForms.exe
