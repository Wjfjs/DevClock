; DevClock 설치 파일. build.ps1로 만든다.
; 시험할 때는 /DAppName=DevClockTest를 주어 실제 설치와 설정을 건드리지 않게 한다.
#ifndef AppName
  #define AppName "DevClock"
#endif
#ifndef SourceFolder
  #define SourceFolder "..\artifacts\app"
#endif
; 버전은 Directory.Build.props에서만 바꾼다. 여기서는 빌드된 앱에서 읽는다.
#define AppVersion GetStringFileInfo(SourceFolder + "\DevClock.exe", "ProductVersion")

[Setup]
; 업데이트와 제거가 이 값으로 같은 앱을 찾으므로 바꾸지 않는다.
AppId={#AppName}-6B0C1B5E-3C0B-4C53-9E0B-7B1D2D0A4F11
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
VersionInfoVersion={#AppVersion}
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\{#AppName}
DisableDirPage=yes
DisableProgramGroupPage=yes
MinVersion=10.0
OutputDir=..\artifacts
OutputBaseFilename={#AppName}-{#AppVersion}-setup
SetupIconFile=..\src\DevClock.App\DevClock.ico
UninstallDisplayIcon={app}\DevClock.exe
WizardStyle=modern
Compression=lzma2
SolidCompression=yes

[Languages]
Name: "korean"; MessagesFile: "compiler:Languages\Korean.isl"

[Files]
Source: "{#SourceFolder}\DevClock.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourceFolder}\DevClock.exe.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourceFolder}\DevClock.Core.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\{#AppName}"; Filename: "{app}\DevClock.exe"

[Run]
Filename: "{app}\DevClock.exe"; Description: "{#AppName} 실행"; Flags: nowait postinstall skipifsilent

[Code]
const
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';
  ApprovalKey = 'Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run';

function InitializeSetup: Boolean;
begin
  Result := IsDotNetInstalled(net48, 0);
  if not Result then
    SuppressibleMsgBox('{#AppName}을 쓰려면 .NET Framework 4.8이 필요합니다.' + #13#10 +
      'Windows 업데이트로 설치한 뒤 다시 실행해 주세요.', mbCriticalError, MB_OK, IDOK);
end;

{ 앱이 설정을 저장하고 스스로 종료하게 한다. }
procedure ExitRunningApp;
var
  Code: Integer;
begin
  if FileExists(ExpandConstant('{app}\DevClock.exe')) then
    Exec(ExpandConstant('{app}\DevClock.exe'), '--exit', '', SW_HIDE, ewWaitUntilTerminated, Code);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  ExitRunningApp;
  Result := '';
end;

{ 다른 폴더에서 실행하는 DevClock이 등록한 자동 실행은 지우지 않는다. }
procedure RemoveAutoStart;
var
  Command: String;
begin
  if RegQueryStringValue(HKCU, RunKey, '{#AppName}', Command) and
     (Pos(Lowercase(ExpandConstant('{app}\DevClock.exe')), Lowercase(Command)) > 0) then
  begin
    RegDeleteValue(HKCU, RunKey, '{#AppName}');
    RegDeleteValue(HKCU, ApprovalKey, '{#AppName}');
  end;
end;

{ 화면 없이 제거할 때는 /REMOVEDATA를 준 경우에만 설정을 지운다. }
function ShouldRemoveData: Boolean;
var
  I: Integer;
begin
  Result := False;
  if not UninstallSilent then
    Result := MsgBox('설정, 직접 만든 테마, 로그도 지울까요?' + #13#10 +
      '남겨 두면 다시 설치했을 때 그대로 쓸 수 있습니다.',
      mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES
  else
    for I := 1 to ParamCount do
      if CompareText(ParamStr(I), '/REMOVEDATA') = 0 then Result := True;
end;

procedure CurUninstallStepChanged(Step: TUninstallStep);
begin
  if Step = usUninstall then
  begin
    ExitRunningApp;
    RemoveAutoStart;
  end;
  if (Step = usPostUninstall) and ShouldRemoveData then
  begin
    DelTree(ExpandConstant('{userappdata}\{#AppName}'), True, True, True);
    DelTree(ExpandConstant('{localappdata}\{#AppName}'), True, True, True);
  end;
end;
