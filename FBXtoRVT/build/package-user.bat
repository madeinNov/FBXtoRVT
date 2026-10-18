@echo off
chcp 65001 > nul
rem ===================================================================
rem  package-user.bat : 사용자용 패키지 만들기 (GitHub Release·메일 배포용)
rem   - package 폴더에서 .pdb 를 뺀 package-user 폴더를 만든다
rem   - 그 폴더를 package-user.zip 으로 압축한다 (이름은 항상 같게)
rem   - 이 프로젝트에는 .exe 가 없으므로 .exe → .txt 이름 바꾸기는 하지 않는다
rem   - 먼저 package.bat 으로 package 폴더를 새로 만들 것
rem   - 인수로 nopause 를 주면 마지막에 멈추지 않는다 (스크립트에서 호출할 때)
rem ===================================================================

echo ===================================
echo  FBXtoRVT - Package (user)
echo ===================================
echo.

set BUILD_DIR=%~dp0
set PACKAGE_DIR=%BUILD_DIR%package
set USER_DIR=%BUILD_DIR%package-user
set USER_ZIP=%BUILD_DIR%package-user.zip

if not exist "%PACKAGE_DIR%\FBXtoRVT\FBXtoRVT.dll" (
    echo [FAILED] package folder not found. Run package.bat first.
    goto END
)

if exist "%USER_DIR%" rmdir /S /Q "%USER_DIR%"
if exist "%USER_ZIP%" del /Q "%USER_ZIP%"

rem package 폴더 전체를 복사하되 .pdb 는 제외한다
robocopy "%PACKAGE_DIR%" "%USER_DIR%" /E /XF *.pdb /NFL /NDL /NJH /NJS /NP > nul
if errorlevel 8 (
    echo [FAILED] copy to package-user failed.
    goto END
)
echo [OK] package-user folder

rem package-user 폴더 안의 내용을 zip 으로 압축한다
powershell -NoProfile -Command "Compress-Archive -Path '%USER_DIR%\*' -DestinationPath '%USER_ZIP%' -Force"
if not exist "%USER_ZIP%" (
    echo [FAILED] zip not created.
    goto END
)
echo [OK] package-user.zip

echo.
echo Ready: %USER_ZIP%

:END
echo.
if /I not "%~1"=="nopause" pause
