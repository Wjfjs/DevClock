# DevClock

서브 모니터 위에 떠 있는 Windows용 시계입니다. C#, WPF, .NET Framework 4.8로 만들었습니다.

> A lightweight always-on-top clock for your second monitor on Windows 10 and later: themes, binary and other number bases, world clocks, click-through, and auto-hide for full-screen apps. No network access, no administrator rights.

[설치 파일 받기 (Download)](https://github.com/Wjfjs/DevClock/releases/latest)

## 기능

- 12/24시간, 날짜, 요일, 켜진 시간, 세계 시간 5개
- 2, 3, 8, 10, 12, 16진법과 점 모양, 숫자가 바뀔 때의 움직임
- 테마 4개와 직접 만드는 테마
- 서브 모니터가 꺼지면 주 모니터로 옮기고, 다시 연결하면 복귀
- 클릭 통과, 전체 화면일 때 숨기기, 작업 표시줄 위에 놓기

## 문서

- [사용 설명서](docs/사용%20설명서.md)
- [설계](docs/설계.md), [시계 디자인](docs/시계%20디자인.md), [TDD 설계](docs/TDD%20설계.md)
- [변경 기록](CHANGELOG.md)

## 개발

.NET SDK가 필요합니다.

```powershell
dotnet test
```

설치 파일은 Inno Setup 6을 설치한 뒤 만듭니다. 테스트와 빌드를 거쳐 `artifacts` 폴더에 설치 파일과 SHA-256 파일이 생깁니다.

```powershell
powershell -ExecutionPolicy Bypass -File installer\build.ps1
```

버전 번호는 `Directory.Build.props`에서만 바꿉니다.

## 라이선스

[MIT](LICENSE)
