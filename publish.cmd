@echo off
rem Dong goi chuong trinh web thanh mot file .exe chay duoc tren may khong cai .NET.
dotnet publish src\PersonalFinance.Web -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
echo.
echo Xong. Chep ca thu muc "publish" sang may khac, chay PersonalFinance.Web.exe roi mo http://localhost:5000
