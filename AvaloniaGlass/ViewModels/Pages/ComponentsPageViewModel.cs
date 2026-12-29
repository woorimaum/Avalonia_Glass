using System.Globalization;

using AvaloniaGlass.Models;
using AvaloniaGlass.Models.Messaging;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;

namespace AvaloniaGlass.ViewModels.Pages
{
    public sealed partial class ComponentsPageViewModel : ObservableObject
    {
        private static readonly int[] RouteDistances = [12, 148, 325];

        private static readonly (string Text, string Icon)[] Notices =
        [
            ("새 메일이 도착했습니다", "mail"),
            ("내려받기를 마쳤습니다", "download"),
            ("와이파이에 연결했습니다", "wifi"),
            ("일정이 10분 뒤에 시작합니다", "calendar")
        ];

        [ObservableProperty]
        private int _selectedRoute;

        [ObservableProperty]
        private int _distance = RouteDistances[0];

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(BrightnessPercent))]
        private double _brightness = 64;

        [ObservableProperty]
        private bool _isWifiOn = true;

        [ObservableProperty]
        private bool _isAlarmOn;

        [ObservableProperty]
        private bool _isDone = true;

        [ObservableProperty]
        private bool _isStarred;

        [ObservableProperty]
        private int _alarmHour = 7;

        [ObservableProperty]
        private int _alarmMinute = 30;

        [ObservableProperty]
        private int _selectedSpeed = -1;

        [ObservableProperty]
        private string _reminderText = "알림 받기";

        [ObservableProperty]
        private bool _isTrashDialogOpen;

        [ObservableProperty]
        private bool _isRenameDialogOpen;

        [ObservableProperty]
        private string _boardName = "디자인 보드";

        [ObservableProperty]
        private int _zoomPercent = 100;

        [ObservableProperty]
        private string? _email;

        [ObservableProperty]
        private string? _website;

        [ObservableProperty]
        private string? _searchQuery;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ReelText))]
        private DateTime _reelValue = DateTime.Today.AddDays(1).AddHours(9);

        private static readonly CultureInfo Korean = CultureInfo.GetCultureInfo("ko-KR");

        private int _noticeIndex;

        public IReadOnlyList<string> Routes { get; } = ["도보", "버스", "기차"];

        public IReadOnlyList<string> Speeds { get; } = ["일반 배송", "빠른 배송", "당일 배송", "매장에서 찾기"];

        public IReadOnlyList<SearchLayer> SearchLayers { get; } =
        [
            new("앱", "grid",
            [
                new("설정", "시스템", "settings", ["환경", "옵션"]),
                new("사진", "보관함", "star"),
                new("메일", "받은 편지함", "mail"),
                new("달력", "일정", "calendar"),
                new("지도", "길 찾기", "navigation"),
                new("음악", "재생 목록", "volume"),
                new("메모", "빠른 메모", "pencil")
            ]),
            new("파일", "folder",
            [
                new("디자인 시안.fig", "어제 고침", "layers"),
                new("분기 보고서.pdf", "3일 전", "archive"),
                new("설정 백업.zip", "지난주", "download"),
                new("사진 정리 목록.xlsx", "오늘", "grid"),
                new("회의록 12월.docx", "오늘", "copy")
            ]),
            new("사람", "user",
            [
                new("김서연", "디자인", null, ["디자이너"]),
                new("박지훈", "개발", null, ["개발자"]),
                new("이하은", "마케팅"),
                new("최민준", "영업")
            ]),
            new("할 일", "sparkle",
            [
                new("어두운 화면으로 바꾸기", "화면", "moon"),
                new("새 메모 만들기", "메모", "plus"),
                new("알림 끄기", "방해 금지", "bell")
            ])
        ];

        public string ReelText
        {
            get { return ReelValue.ToString("M월 d일 dddd tt h:mm", Korean); }
        }

        public int BrightnessPercent
        {
            get { return (int)Math.Round(Brightness); }
        }

        partial void OnSelectedRouteChanged(int value)
        {
            Distance = RouteDistances[Math.Clamp(value, 0, RouteDistances.Length - 1)];
        }

        private static void Notify(string text, string icon)
        {
            WeakReferenceMessenger.Default.Send(new ToastMessage(text, icon));
        }

        // 데모용 작업. 저장할 것이 없어 기다리기만 한다.
        [RelayCommand]
        private static Task SaveAsync()
        {
            return Task.Delay(1700);
        }

        [RelayCommand]
        private void Snooze()
        {
            int minutes = (AlarmHour * 60 + AlarmMinute + 5) % (24 * 60);
            AlarmHour = minutes / 60;
            AlarmMinute = minutes % 60;
        }

        [RelayCommand]
        private void StopAlarm()
        {
            Notify("알람을 껐습니다", "alarm");
        }

        [RelayCommand]
        private static void Announce(string text)
        {
            Notify(text, "check");
        }

        [RelayCommand]
        private void PickReminder(string text)
        {
            ReminderText = text;
            Notify(text + " 알려 드릴게요", "bell");
        }

        [RelayCommand]
        private void OpenTrashDialog()
        {
            IsTrashDialogOpen = true;
        }

        [RelayCommand]
        private void OpenRenameDialog()
        {
            IsRenameDialogOpen = true;
        }

        [RelayCommand]
        private static void EmptyTrash()
        {
            Notify("휴지통을 비웠습니다", "trash");
        }

        [RelayCommand]
        private void RenameBoard()
        {
            Notify($"'{BoardName}' 로 바꿨습니다", "pencil");
        }

        [RelayCommand]
        private void ZoomIn()
        {
            ZoomPercent = Math.Min(400, ZoomPercent + 25);
        }

        [RelayCommand]
        private void ZoomOut()
        {
            ZoomPercent = Math.Max(25, ZoomPercent - 25);
        }

        [RelayCommand]
        private static void OpenResult(SearchResult result)
        {
            Notify($"{result.Layer.Name} · {result.Item.Title} 열기", result.Item.Icon ?? result.Layer.Icon);
        }

        [RelayCommand]
        private void Subscribe()
        {
            Notify($"{Email} 로 소식을 보내 드릴게요", "mail");
        }

        [RelayCommand]
        private void ShowToast()
        {
            (string text, string icon) = Notices[_noticeIndex];
            _noticeIndex = (_noticeIndex + 1) % Notices.Length;
            Notify(text, icon);
        }
    }
}
