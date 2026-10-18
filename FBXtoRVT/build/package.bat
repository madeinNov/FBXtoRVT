@echo off
chcp 65001 > nul
rem ===================================================================
rem  package.bat : 개발자용 패키지(package 폴더) 만들기
rem   - 먼저 Release 빌드를 직접 실행한다 (따로 빌드할 필요 없음)
rem   - Release 빌드 결과(bin\Release\net8.0-windows)를 그대로 담는다
rem   - .dll + .pdb(문제 추적용) + .addin + install.bat
rem   - 인수로 nopause 를 주면 마지막에 멈추지 않는다 (스크립트에서 호출할 때)
rem ===================================================================

echo ===================================
echo  FBXtoRVT - Package (developer)
echo ===================================
echo.

set PROJECT_DIR=%~dp0..
set CSPROJ=%PROJECT_DIR%\FBXtoRVT.csproj
set REVIT_API=C:\Program Files\Autodesk\Revit 2025
set DLL_SOURCE=%PROJECT_DIR%\bin\Release\net8.0-windows
set ADDIN_PATH=%PROJECT_DIR%\manifest\FBXtoRVT.addin
set BAT_PATH=%PROJECT_DIR%\build\install.bat
set PACKAGE_DIR=%PROJECT_DIR%\build\package
set PACKAGE_DLL_DIR=%PACKAGE_DIR%\FBXtoRVT

echo Project    : %CSPROJ%
echo DLL source : %DLL_SOURCE%
echo Addin file : %ADDIN_PATH%
echo.

rem 빌드에 필요한 Revit 2025 API(RevitAPI.dll)가 설치되어 있는지 확인
if not exist "%REVIT_API%\RevitAPI.dll" (
    echo [FAILED] RevitAPI.dll not found in:
    echo          %REVIT_API%
    goto END
)

if not exist "%ADDIN_PATH%" (
    echo [FAILED] FBXtoRVT.addin not found.
    goto END
)

if not exist "%BAT_PATH%" (
    echo [FAILED] install.bat not found.
    goto END
)

rem Release 모드로 빌드 (실패하면 여기서 멈춘다)
echo Building Release...
echo.
dotnet build "%CSPROJ%" -c Release
if errorlevel 1 (
    echo.
    echo [FAILED] Build failed. See the errors above.
    goto END
)

rem 빌드가 끝났는데도 DLL이 없으면 멈춘다
if not exist "%DLL_SOURCE%\FBXtoRVT.dll" (
    echo.
    echo [FAILED] FBXtoRVT.dll not found in:
    echo          %DLL_SOURCE%
    goto END
)

echo.
echo Creating package...

if exist "%PACKAGE_DIR%" (
    rmdir /S /Q "%PACKAGE_DIR%"
)
mkdir "%PACKAGE_DIR%"
mkdir "%PACKAGE_DLL_DIR%"

echo Copying DLL / PDB files to FBXtoRVT\...

for %%f in ("%DLL_SOURCE%\*.dll" "%DLL_SOURCE%\*.pdb") do (
    copy /Y "%%f" "%PACKAGE_DLL_DIR%" > nul
    echo [OK] FBXtoRVT\%%~nxf
)

echo.
echo Copying FBXtoRVT.addin...
copy /Y "%ADDIN_PATH%" "%PACKAGE_DIR%" > nul
echo [OK] FBXtoRVT.addin

echo.
echo Copying install.bat...
copy /Y "%BAT_PATH%" "%PACKAGE_DIR%" > nul
echo [OK] install.bat

echo.
echo Package ready: %PACKAGE_DIR%

:END
echo.
if /I not "%~1"=="nopause" pause
