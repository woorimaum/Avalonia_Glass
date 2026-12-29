namespace AvaloniaGlass.Models
{
    /// <summary>찾을 수 있는 것 하나.</summary>
    public sealed record SearchItem(string Title, string? Subtitle = null, string? Icon = null, IReadOnlyList<string>? Keywords = null);

    /// <summary>찾는 곳 한 갈래. 앱, 파일, 사람처럼 같은 종류를 묶는다.</summary>
    public sealed record SearchLayer(string Name, string Icon, IReadOnlyList<SearchItem> Items);

    /// <summary>찾은 것과 그것이 나온 갈래.</summary>
    public sealed record SearchResult(SearchLayer Layer, SearchItem Item);
}
