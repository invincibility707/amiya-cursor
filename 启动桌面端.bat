@echo off
setlocal
pushd "%~dp0"
set "EXE=dist\AmiyaCursor.exe"
if not exist "%EXE%" set "EXE=bin\Release\net10.0-windows\AmiyaCursor.exe"
if not exist "%EXE%" (
    dotnet publish "AmiyaCursor.csproj" -c Release -r win-x64 --no-self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -p:DebugSymbols=false -o "dist" --nologo
    if errorlevel 1 (
        dotnet build "AmiyaCursor.csproj" -c Release --nologo
        if errorlevel 1 (
            echo Build failed. Please verify .NET 10 Windows Desktop SDK is installed.
            popd
            exit /b 1
        )
        set "EXE=bin\Release\net10.0-windows\AmiyaCursor.exe"
    ) else (
        set "EXE=dist\AmiyaCursor.exe"
    )
)
start "" "%EXE%" %*
popd
endlocal
exit /b 0
