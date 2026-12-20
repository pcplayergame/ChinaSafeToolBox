@echo off
chcp 65001 >nul
setlocal

set CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
set OUT=华夏铁卫工具箱.exe

echo [1/4] 删除旧的主程序 PlayFunFileCleanTool.exe
if exist PlayFunFileCleanTool.exe del /f /q PlayFunFileCleanTool.exe

echo [2/4] 编译主程序 %OUT%
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 ^
    /out:%OUT% /win32manifest:app.manifest /win32icon:app.ico ^
    /reference:System.dll /reference:System.Core.dll ^
    /reference:System.Windows.Forms.dll /reference:System.Drawing.dll ^
    /resource:background.png,PlayFunFileCleanTool.background.png ^
    Program.cs Cleaner.cs SplashForm.cs MainForm.cs CleanForm.cs ScalableForm.cs GradientButton.cs ^
    BackgroundCleaner.cs PendingForm.cs MemoryCleanForm.cs VirusCleanForm.cs PendingList.cs ^
    IconFactory.cs CleanCenterForm.cs

if errorlevel 1 (
    echo Build FAILED!
    exit /b 1
)

echo [3/4] 生成各清理类型的快捷启动副本
copy /Y %OUT% usertempclean.exe        >nul
copy /Y %OUT% systentempclean.exe      >nul
copy /Y %OUT% bigfileclean.exe         >nul
copy /Y %OUT% systemupdateclean.exe    >nul
copy /Y %OUT% downloadfileclean.exe    >nul
copy /Y %OUT% systemsaveopenfile.exe   >nul
copy /Y %OUT% recyclebinclean.exe      >nul
copy /Y %OUT% browsercacheclean.exe    >nul
copy /Y %OUT% logfileclean.exe         >nul
copy /Y %OUT% thumbnailcacheclean.exe  >nul

echo [4/4] 完成，生成的文件：
dir /b *.exe

endlocal
