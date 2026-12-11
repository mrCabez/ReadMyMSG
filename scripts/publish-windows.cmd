@echo off
setlocal
set ROOT=%~dp0..
set OUT=%ROOT%\publish\win-x64

if exist "%OUT%" rmdir /s /q "%OUT%"
dotnet publish "%ROOT%\src\ReadMyMsg\ReadMyMsg.csproj" -c Release -r win-x64 --self-contained true ^
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o "%OUT%" || exit /b 1

copy /y "%ROOT%\LICENSE" "%OUT%\" >nul
copy /y "%ROOT%\THIRD-PARTY-NOTICES.md" "%OUT%\" >nul
del /q "%OUT%\*.pdb" 2>nul

powershell -NoProfile -Command "Compress-Archive -Path '%OUT%\*' -DestinationPath '%ROOT%\publish\ReadMyMSG-win-x64.zip' -Force" || exit /b 1
echo Created publish\ReadMyMSG-win-x64.zip
