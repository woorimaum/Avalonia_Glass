using AvaloniaGlass.Common.Enums;

namespace AvaloniaGlass.Models
{
    /// <summary>
    /// 앱이 쓰는 아이콘 전부. 앞의 13개는 liquid-glass (MIT) 의 아이콘이고 나머지는 같은 격자와 굵기로 새로 그린 것이다.
    /// </summary>
    public static class IconLibrary
    {
        private static readonly Dictionary<string, IconInfo> ByName = new(StringComparer.Ordinal);

        static IconLibrary()
        {
            foreach (IconInfo icon in CreateAll())
            {
                All.Add(icon);
                ByName.Add(icon.Name, icon);
            }
        }

        public static List<IconInfo> All { get; } = [];

        public static IconInfo? Find(string? name)
        {
            return name != null && ByName.TryGetValue(name, out IconInfo? icon) ? icon : null;
        }

        private static string Circle(double x, double y, double radius)
        {
            return FormattableString.Invariant($"M{x - radius} {y}a{radius} {radius} 0 1 0 {radius * 2} 0a{radius} {radius} 0 1 0 {-radius * 2} 0");
        }

        private static IEnumerable<IconInfo> CreateAll()
        {
            yield return new IconInfo("sun", "해", Circle(12, 12, 4) + "M12 2.5v2M12 19.5v2M4.6 4.6l1.4 1.4M18 18l1.4 1.4M2.5 12h2M19.5 12h2M4.6 19.4L6 18M18 6l1.4-1.4", IconMotion.Spin);
            yield return new IconInfo("moon", "달", "M20.5 14.2A8.5 8.5 0 0 1 9.8 3.5a8.5 8.5 0 1 0 10.7 10.7Z", IconMotion.Swing);
            yield return new IconInfo("plus", "더하기", "M12 5v14M5 12h14", IconMotion.Spin);
            yield return new IconInfo("minus", "빼기", "M5 12h14", IconMotion.Draw);
            yield return new IconInfo("check", "체크", "M5 12.5l4.5 4.5L19 7.5", IconMotion.Draw);
            yield return new IconInfo("close", "닫기", "M6 6l12 12M18 6L6 18", IconMotion.Spin);
            yield return new IconInfo("search", "검색", Circle(11, 11, 6.5) + "M16 16l4.5 4.5", IconMotion.Swing);
            yield return new IconInfo("arrow-right", "오른쪽", "M4.5 12h15M13.5 6l6 6-6 6", IconMotion.SlideRight);
            yield return new IconInfo("chevron-down", "펼치기", "M6 9l6 6 6-6", IconMotion.SlideDown);
            yield return new IconInfo("settings", "설정", Circle(12, 12, 3) + "M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 1 1-4 0v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06A1.65 1.65 0 0 0 4.6 15a1.65 1.65 0 0 0-1.51-1H3a2 2 0 1 1 0-4h.09A1.65 1.65 0 0 0 4.6 9a1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 1 1 2.83-2.83l.06.06A1.65 1.65 0 0 0 9 4.6a1.65 1.65 0 0 0 1-1.51V3a2 2 0 1 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 1 1 2.83 2.83l-.06.06A1.65 1.65 0 0 0 19.4 9a1.65 1.65 0 0 0 1.51 1H21a2 2 0 1 1 0 4h-.09a1.65 1.65 0 0 0-1.51 1Z", IconMotion.Spin);
            yield return new IconInfo("bell", "알림", "M18 8.5a6 6 0 1 0-12 0c0 7-3 8.5-3 8.5h18c0 0-3-1.5-3-8.5ZM13.7 20.5a2 2 0 0 1-3.4 0", IconMotion.Swing);
            yield return new IconInfo("volume", "소리", "M11 5L6 9H2.5v6H6l5 4V5ZM15.5 8.5a5 5 0 0 1 0 7M18.5 5.5a9 9 0 0 1 0 13", IconMotion.Draw);
            yield return new IconInfo("sparkle", "반짝임", "M12 3c.8 5.8 3.2 8.2 9 9-5.8.8-8.2 3.2-9 9-.8-5.8-3.2-8.2-9-9 5.8-.8 8.2-3.2 9-9Z", IconMotion.Pop);

            yield return new IconInfo("arrow-left", "왼쪽", "M19.5 12h-15M10.5 6l-6 6 6 6", IconMotion.SlideLeft);
            yield return new IconInfo("home", "홈", "M4 10.5L12 4l8 6.5V19a1.5 1.5 0 0 1-1.5 1.5h-13A1.5 1.5 0 0 1 4 19ZM9.5 20.5v-6h5v6", IconMotion.Draw);
            yield return new IconInfo("grid", "격자", "M5.5 4h3A1.5 1.5 0 0 1 10 5.5v3A1.5 1.5 0 0 1 8.5 10h-3A1.5 1.5 0 0 1 4 8.5v-3A1.5 1.5 0 0 1 5.5 4ZM15.5 4h3A1.5 1.5 0 0 1 20 5.5v3a1.5 1.5 0 0 1-1.5 1.5h-3A1.5 1.5 0 0 1 14 8.5v-3A1.5 1.5 0 0 1 15.5 4ZM5.5 14h3a1.5 1.5 0 0 1 1.5 1.5v3A1.5 1.5 0 0 1 8.5 20h-3A1.5 1.5 0 0 1 4 18.5v-3A1.5 1.5 0 0 1 5.5 14ZM15.5 14h3a1.5 1.5 0 0 1 1.5 1.5v3a1.5 1.5 0 0 1-1.5 1.5h-3a1.5 1.5 0 0 1-1.5-1.5v-3a1.5 1.5 0 0 1 1.5-1.5Z", IconMotion.Draw);
            yield return new IconInfo("play", "재생", "M7 5.3v13.4a1 1 0 0 0 1.5.86l11-6.7a1 1 0 0 0 0-1.72l-11-6.7A1 1 0 0 0 7 5.3Z", IconMotion.Pop);
            yield return new IconInfo("pause", "일시정지", "M8.5 5v14M15.5 5v14", IconMotion.Draw);
            yield return new IconInfo("alarm", "알람", Circle(12, 13, 7) + "M12 9v4l2.5 1.5M4.5 4.5L2.5 6.5M19.5 4.5l2 2M6.5 18.5L5 20.5M17.5 18.5l1.5 2", IconMotion.Swing);
            yield return new IconInfo("cloud", "구름", "M7 18.5a4.5 4.5 0 0 1-.6-8.96 6 6 0 0 1 11.5 1.5A3.75 3.75 0 0 1 17.25 18.5Z", IconMotion.Pop);
            yield return new IconInfo("navigation", "방향", "M20 4L4 10.8l6.8 2.4L13.2 20Z", IconMotion.Swing);
            yield return new IconInfo("archive", "보관", "M3.5 5h17v4h-17ZM5 9v9.5A1.5 1.5 0 0 0 6.5 20h11a1.5 1.5 0 0 0 1.5-1.5V9M10 13h4", IconMotion.Draw);
            yield return new IconInfo("flag", "깃발", "M5.5 21V4M5.5 4.5c4-2 8 2 13 0v9c-5 2-9-2-13 0", IconMotion.Draw);
            yield return new IconInfo("more", "더 보기", Circle(5.5, 12, 0.75) + Circle(12, 12, 0.75) + Circle(18.5, 12, 0.75), IconMotion.Pop);
            yield return new IconInfo("copy", "복사", "M10 8.5h8.5A1.5 1.5 0 0 1 20 10v8.5a1.5 1.5 0 0 1-1.5 1.5H10a1.5 1.5 0 0 1-1.5-1.5V10A1.5 1.5 0 0 1 10 8.5ZM5.5 15.5A1.5 1.5 0 0 1 4 14V5.5A1.5 1.5 0 0 1 5.5 4H14a1.5 1.5 0 0 1 1.5 1.5", IconMotion.Draw);
            yield return new IconInfo("pencil", "편집", "M4 20l1-4.5L16.2 4.3a1.8 1.8 0 0 1 2.5 0l1 1a1.8 1.8 0 0 1 0 2.5L8.5 19ZM14 6.5l3.5 3.5", IconMotion.Draw);
            yield return new IconInfo("heart", "하트", "M12 20s-8-4.6-8-10.6A4.4 4.4 0 0 1 12 6.8a4.4 4.4 0 0 1 8 2.6C20 15.4 12 20 12 20Z", IconMotion.Pop);
            yield return new IconInfo("star", "별", "M12 3.5l2.6 5.4 5.9.8-4.3 4.1 1 5.9L12 16.9l-5.2 2.8 1-5.9-4.3-4.1 5.9-.8Z", IconMotion.Spin);
            yield return new IconInfo("download", "내려받기", "M12 4v11M7 10.5l5 5 5-5M4.5 19.5h15", IconMotion.SlideDown);
            yield return new IconInfo("mail", "메일", "M5 5.5h14A1.5 1.5 0 0 1 20.5 7v10a1.5 1.5 0 0 1-1.5 1.5H5A1.5 1.5 0 0 1 3.5 17V7A1.5 1.5 0 0 1 5 5.5ZM4 6.5l8 6.5 8-6.5", IconMotion.Draw);
            yield return new IconInfo("lock", "잠금", "M6.5 10.5h11A1.5 1.5 0 0 1 19 12v7a1.5 1.5 0 0 1-1.5 1.5h-11A1.5 1.5 0 0 1 5 19v-7a1.5 1.5 0 0 1 1.5-1.5ZM8 10.5V7.5a4 4 0 0 1 8 0v3", IconMotion.Draw);
            yield return new IconInfo("calendar", "달력", "M5.5 5h13A1.5 1.5 0 0 1 20 6.5v12a1.5 1.5 0 0 1-1.5 1.5h-13A1.5 1.5 0 0 1 4 18.5v-12A1.5 1.5 0 0 1 5.5 5ZM4 9.5h16M8 3v4M16 3v4", IconMotion.Draw);
            yield return new IconInfo("folder", "폴더", "M3.5 18V6.5A1.5 1.5 0 0 1 5 5h4.5l2 2.5H19A1.5 1.5 0 0 1 20.5 9v9a1.5 1.5 0 0 1-1.5 1.5H5A1.5 1.5 0 0 1 3.5 18Z", IconMotion.Draw);
            yield return new IconInfo("user", "사용자", Circle(12, 8.5, 4) + "M4.5 20.5a7.5 7.5 0 0 1 15 0", IconMotion.Draw);
            yield return new IconInfo("wifi", "와이파이", "M3 9.5a13 13 0 0 1 18 0M6.2 13a8.4 8.4 0 0 1 11.6 0M9.4 16.4a3.8 3.8 0 0 1 5.2 0M12 19.8v.01", IconMotion.Draw);
            yield return new IconInfo("trash", "삭제", "M4.5 6.5h15M9 6.5V4.8A1.3 1.3 0 0 1 10.3 3.5h3.4A1.3 1.3 0 0 1 15 4.8v1.7M6.5 6.5l.8 12.6a1.5 1.5 0 0 0 1.5 1.4h6.4a1.5 1.5 0 0 0 1.5-1.4l.8-12.6M10 10.5v6M14 10.5v6", IconMotion.Swing);
            yield return new IconInfo("droplet", "물방울", "M12 3.5s6.5 6.6 6.5 11a6.5 6.5 0 0 1-13 0c0-4.4 6.5-11 6.5-11Z", IconMotion.Pop);
            yield return new IconInfo("layers", "레이어", "M12 3.5l8.5 4.5-8.5 4.5L3.5 8ZM3.5 12.5L12 17l8.5-4.5M3.5 16.5L12 21l8.5-4.5", IconMotion.Draw);
            yield return new IconInfo("stop", "정지", "M7.5 4h9A3.5 3.5 0 0 1 20 7.5v9a3.5 3.5 0 0 1-3.5 3.5h-9A3.5 3.5 0 0 1 4 16.5v-9A3.5 3.5 0 0 1 7.5 4Z", IconMotion.Pop, true);
        }
    }
}
