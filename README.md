# DevClock

서브 모니터 위에 떠 있는 Windows용 시계입니다. C#, WPF, .NET Framework 4.8로 만들었습니다.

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
