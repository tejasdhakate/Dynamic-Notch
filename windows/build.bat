@echo off
set CSC_PATH=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC_PATH%" set CSC_PATH=C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe

echo ===================================================
echo   Compiling Native Transparent DynamicNotch.exe
echo ===================================================

"%CSC_PATH%" /target:winexe /optimize+ /platform:anycpu /out:DynamicNotch.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.dll src\windows\NativeDynamicNotch.cs

if exist DynamicNotch.exe (
    echo.
    echo ===================================================
    echo   [SUCCESS] DynamicNotch.exe compiled successfully!
    echo ===================================================
) else (
    echo [FAILED] Compilation failed.
)
