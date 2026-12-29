@echo off
setlocal
pushd "%~dp0"
echo Building AmiyaCursor V5 (.NET 10 Windows Direct3D 11)...
dotnet build "AmiyaCursor.csproj" -c Release --no-incremental --nologo
if errorlevel 1 (
    echo Build failed. Please verify .NET 10 Windows Desktop SDK is installed.
    popd
    exit /b 1
)
if not exist "amiya.ico" (
    "bin\Release\net10.0-windows\AmiyaCursor.exe" --icon "amiya.ico"
    dotnet build "AmiyaCursor.csproj" -c Release --no-incremental --nologo
    if errorlevel 1 (
        echo Rebuild with icon failed.
        popd
        exit /b 1
    )
)
echo Publishing single-file portable dist\AmiyaCursor.exe...
dotnet publish "AmiyaCursor.csproj" -c Release -r win-x64 --no-self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -p:DebugSymbols=false -o "dist" --nologo
if errorlevel 1 (
    echo Publish failed.
    popd
    exit /b 1
)
echo Done: dist\AmiyaCursor.exe is ready.
popd
endlocal
exit /b 0
