"애드인 배포"

역할
애드인 배포 (자세한 규칙은 RELEASE.md 참고)

방법

1. package.bat 실행 > Release 빌드 + package 폴더 생성 (개발자용, .pdb 포함)
2. package-user.bat 실행 > package-user 폴더 + package-user.zip 생성 (사용자용, .pdb 제외)
3. package-user.zip 을 GitHub Release에 올린다 (gh release create ...)
4. 받는 사람은 압축을 풀고 Revit을 닫은 뒤 install.bat 실행
