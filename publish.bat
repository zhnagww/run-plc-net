@echo off
setlocal

set "ROOT=%~dp0"
set "PUBLISH_DIR=%ROOT%publish"

if not exist "%PUBLISH_DIR%" (
  mkdir "%PUBLISH_DIR%"
)

echo Publishing to: %PUBLISH_DIR%
dotnet publish "%ROOT%src\RunPlcNet.App\RunPlcNet.App.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o "%PUBLISH_DIR%"
if errorlevel 1 (
  echo Publish failed.
  exit /b 1
)

if exist "%ROOT%app.db" (
  echo Copying database: %ROOT%app.db
  copy /Y "%ROOT%app.db" "%PUBLISH_DIR%\app.db" >nul
) else if exist "%ROOT%data\app.db" (
  echo Copying database: %ROOT%data\app.db
  copy /Y "%ROOT%data\app.db" "%PUBLISH_DIR%\app.db" >nul
) else (
  echo No existing app.db found. The app will create a new database on first run.
)

echo Done.
echo Output: %PUBLISH_DIR%\RunPlcNet.App.exe
endlocal
