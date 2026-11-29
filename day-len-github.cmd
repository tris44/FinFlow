@echo off
chcp 65001 >nul
rem Day ma nguon len GitHub: https://github.com/tris44/finflow
cd /d "%~dp0"

echo [1/5] Xoa font Plus Jakarta Sans khong con dung...
del /q "src\PersonalFinance.Web\wwwroot\fonts\plus-jakarta-sans-*.woff2" "src\PersonalFinance.Web\wwwroot\fonts\LICENSE-PlusJakartaSans.txt" 2>nul

echo [2/5] Kiem tra ten va email cho git...
git config user.email >nul 2>&1 || git config user.email "tringuyen0104@gmail.com"
git config user.name >nul 2>&1 || git config user.name "tris44"

echo [3/5] Ghi lai thay doi (commit)...
git add -A
git reset -q -- day-len-github.cmd
git commit -m "FinFlow: giao dien moi, trang gioi thieu, README va anh chup" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -m "Claude-Session: https://claude.ai/code/session_014DSg56Pb5GTC5XKDt9sy94"

echo [4/5] Dat nhanh chinh la main, gan dia chi GitHub...
git branch -M main
git remote get-url origin >nul 2>&1 || git remote add origin https://github.com/tris44/finflow.git

echo [5/5] Day len GitHub (lan dau se hien cua so dang nhap)...
git push -u origin main
echo.
echo Xong. Mo https://github.com/tris44/finflow de kiem tra.
pause
