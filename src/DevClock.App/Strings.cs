namespace DevClock.App
{
    /// <summary>화면에 보이는 문구. 다른 언어를 추가할 때 이 파일만 바꾸면 된다.</summary>
    public static class Strings
    {
        public const string AppName = "DevClock";
        public const string MenuSettings = "설정";
        public const string MenuLock = "위치 잠금";
        public const string MenuExit = "종료";

        public const string SettingsTitle = "DevClock 설정";
        public const string TimeGroup = "시간";
        public const string Hour12 = "12시간";
        public const string Hour24 = "24시간";
        public const string PeriodLabel = "오전·오후 표기";
        public const string PeriodKorean = "오전/오후";
        public const string PeriodEnglish = "AM/PM";
        public const string PeriodNone = "표시 안 함";
        public const string ShowSeconds = "초 표시";
        public const string LookGroup = "모양";
        public const string FontSize = "크기";
        public const string Background = "반투명 배경";
        public const string PositionGroup = "위치";

        public const string Radix = "진법";
        public const string Theme = "테마";
        public const string OpenThemes = "폴더";
        public const string OpenThemesHint = "테마 파일을 넣는 폴더를 엽니다. 파일을 넣고 이 창으로 돌아오면 목록에 나타납니다.";
        public const string ThemeColor = "테마 색";
        public const string Layout = "표시 모양";
        public const string LayoutAuto = "자동 (2진법은 여러 줄)";
        public const string LayoutLine = "숫자 한 줄";
        public const string LayoutRows = "숫자 여러 줄";
        public const string LayoutDots = "점 (2진법 전용)";
        public const string Animation = "움직임";
        public const string AnimationNone = "없음";
        public const string AnimationFade = "흐려지기";
        public const string AnimationSlide = "밀어 올리기";
        public const string AnimationFlip = "플립 (숫자판 넘기기)";

        public const string ShowDate = "날짜 표시";
        public const string ShowWeekday = "요일 표시";
        public const string ShowUptime = "켜진 시간 표시";
        public const string ShowUptimeHint = "마지막으로 전원을 켠 뒤의 시간입니다. 절전 시간도 포함합니다.";
        public const string OverTaskbar = "작업 표시줄 위에도 놓기";
        public const string OverTaskbarHint = "시계가 덮은 부분의 작업 표시줄 단추는 누를 수 없습니다.";
        public const string Opacity = "투명도";
        public const string TextColor = "글자색";
        public const string TextColorHint = "#RRGGBB 형식으로 입력하세요. 예: #FFCC00";
        public const string Monitor = "모니터";
        public const string MonitorAuto = "자동 (서브 모니터 우선)";
        public const string MonitorMissing = "연결되지 않은 모니터";
        public const string Snap = "화면 가장자리에 맞춤";
        public const string BehaviorGroup = "동작";
        public const string AutoStart = "Windows 시작 시 자동 실행";
        public const string ClickThrough = "클릭 통과";
        public const string ClickThroughHint = "시계를 클릭하면 뒤의 창이 클릭됩니다. 끌 때는 트레이 아이콘의 메뉴나 이 창을 사용하세요.";
        public const string HideOnFullscreen = "전체 화면일 때 숨기기";
        public const string HideOnFullscreenHint = "시계와 같은 모니터에서 영상이나 게임을 전체 화면으로 볼 때 시계를 숨깁니다.";
        public const string WorldClocks = "세계 시간";
        public const string WorldClockName = "표시할 이름";
        public const string AddWorldClock = "추가할 도시나 시간대";
        public const string RemoveWorldClock = "빼기";
        public const string Export = "내보내기";
        public const string Import = "가져오기";
        public const string FileFilter = "DevClock 설정 (*.json)|*.json";
        public const string ExportFileName = "DevClock 설정.json";
        public const string ExportFailed = "설정을 내보내지 못했습니다.";
        public const string ImportFailed = "설정을 가져오지 못했습니다. 현재 설정은 그대로입니다.";
        public const string ImportQuestion = "현재 설정을 모두 이 파일의 설정으로 바꿀까요?\n자동 실행은 바뀌지 않습니다.";
        public const string InfoGroup = "정보";
        public const string OpenLogs = "로그 폴더 열기";
        public const string Reset = "설정 초기화";
        public const string ResetQuestion =
            "모든 설정을 기본값으로 되돌릴까요?\n시계 위치도 처음 자리로 돌아갑니다. 자동 실행은 바뀌지 않습니다.";
        public const string AutoStartFailed = "자동 실행 설정을 바꾸지 못했습니다. 자세한 내용은 로그에 있습니다.";
        public const string SaveFailed = "설정을 저장하지 못했습니다. 시계는 계속 동작합니다.";

        public static string RadixLabel(int radix) => radix + "진법";

        public static string ThemeMissing(string id) => "없는 테마: " + id;

        public static string ThemesFailed(string files) => "읽지 못한 테마: " + files + "\n자세한 내용은 로그에 있습니다.";

        public static string Version(string version) => "버전 " + version;

        public static string MonitorLabel(string number, int width, int height, bool isPrimary) =>
            number + "번 모니터 (" + width + "×" + height + (isPrimary ? ", 주 모니터)" : ")");
    }
}
