# FBXtoRVT GitHub Release 배포 규칙

## 1. 이름 규칙

| 항목 | 형식 | 예 |
|---|---|---|
| 태그 | `vYYYY.MM.DD` | `v2026.10.19` |
| 같은 날 두 번째 배포 | `vYYYY.MM.DD.2`, `.3` … | `v2026.10.19.2` |
| Release 제목 | `FBXtoRVT YYYY-MM-DD` | `FBXtoRVT 2026-10-19` |
| 같은 날 두 번째 제목 | `FBXtoRVT YYYY-MM-DD (2)` | `FBXtoRVT 2026-10-19 (2)` |
| 첨부 파일 | `package-user.zip` (항상 같은 이름) | `package-user.zip` |

- 태그는 점(.), 제목은 하이픈(-)으로 날짜를 쓴다.
- 첨부 파일 이름은 바꾸지 않는다. 버전은 태그로 구분한다.

## 2. 패키지 종류

| 이름 | 용도 | 내용 | 만드는 스크립트 |
|---|---|---|---|
| `package` | 개발자용 (직접 설치·문제 추적) | Release 빌드 결과 전체 (`.dll` + `.pdb`) + `.addin` + `install.bat` | `build\package.bat` |
| `package-user` | 사용자용 (Release·메일 배포) | `package`에서 `.pdb`를 뺀 것 + `package-user.zip` | `build\package-user.bat` |

- 이 프로젝트는 `.exe`가 없으므로 `.exe → .txt` 이름 바꾸기는 하지 않는다.
- `package`, `package-user` 폴더와 `*.zip`은 `.gitignore`로 Git에서 제외한다.
  실행 파일은 저장소가 아니라 **Release에만** 올린다.

### Debug 빌드와 Release 빌드의 차이

| | Debug 빌드 | Release 빌드 |
|---|---|---|
| 용도 | 개발 중 (Visual Studio에서 고치고 확인할 때) | 사용자에게 나눠 줄 때 |
| 최적화 | 안 함 — 코드 그대로 실행 | 함 — 더 빠르고 가볍게 실행 |
| 디버깅 | 중단점·변수 확인이 쉬움 | 일부 변수·줄이 최적화로 사라져 디버깅이 불편 |
| 출력 폴더 | `bin\Debug\net8.0-windows` | `bin\Release\net8.0-windows` |

→ 개발할 때는 Debug, **배포할 때는 Release**로 빌드한다. (package.bat은 Release 결과를 담는다)
→ `.pdb`는 오류가 났을 때 "몇 번째 줄에서 났는지" 알려 주는 파일이라 개발자용에만 넣는다.

## 3. 준비 (PC마다 한 번)

1. GitHub CLI 설치: `winget install --id GitHub.cli -e`
2. 로그인: `gh auth login --hostname github.com --git-protocol https --web`
3. 확인: `gh auth status` 에 `✓ Logged in` 이 나오면 끝

## 4. 배포 순서 (매번)

1. 코드 수정 → 커밋 → 푸시
2. 개발자용 패키지: `FBXtoRVT\build\package.bat` 실행 → Release 빌드 후 `package` 폴더 생성
   (빌드는 스크립트가 직접 하므로 따로 `dotnet build`를 실행할 필요 없음)
3. 사용자용 패키지: `FBXtoRVT\build\package-user.bat` 실행 → `package-user` 폴더와 `package-user.zip` 생성
4. Release 만들기:

```
gh release create v2026.10.19 "FBXtoRVT\build\package-user.zip" --repo madeinNov/FBXtoRVT --target main --title "FBXtoRVT 2026-10-19" --notes-file <설명.md>
```

## 5. Release 설명 양식

```markdown
## FBXtoRVT YYYY-MM-DD

### 설치 방법
1. 아래 package-user.zip을 내려받아 압축을 푼다.
2. Revit을 모두 닫는다.
3. 압축 푼 폴더에서 install.bat을 실행한다.

### 준비물
- Autodesk Revit 2025

### 이번 변경
- (사용자가 알아볼 수 있는 말로 한 줄씩)

### 알려진 사항
- (아직 확인 안 된 것, 제한 사항)
```

## 6. 주의할 점

- `--target`에는 브랜치 이름이나 커밋 번호 전체(40자리)를 쓴다. 짧은 번호를 쓰면 `target_commitish is invalid` 오류가 난다.
- 태그는 `--target`으로 지정한 시점의 커밋에 붙는다.
- **이 저장소는 공개(public)** 라서 Release 파일은 누구나 내려받을 수 있다. 외부에 보이면 안 되는 내용은 넣지 않는다.
- zip을 만들기 전에 **빌드와 패키지를 꼭 다시 만든다.** 안 그러면 소스는 최신인데 zip은 예전 것으로 올라간다.
- 같은 코드로 다시 빌드만 한 실행 파일은 커밋하지 않는다. (애초에 `.gitignore`로 제외되어 있음)
