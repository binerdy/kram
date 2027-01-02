using System.Globalization;

namespace Kram.Core.Updates;

// Shown to people as 2026-12-27.17: the day it was built and the number of the build.
public readonly record struct ReleaseVersion(DateOnly Day, int Build) : IComparable<ReleaseVersion>
{
    private const string DayFormat = "yyyy-MM-dd";

    public static bool operator <(ReleaseVersion left, ReleaseVersion right) => left.CompareTo(right) < 0;

    public static bool operator >(ReleaseVersion left, ReleaseVersion right) => left.CompareTo(right) > 0;

    public static bool operator <=(ReleaseVersion left, ReleaseVersion right) => left.CompareTo(right) <= 0;

    public static bool operator >=(ReleaseVersion left, ReleaseVersion right) => left.CompareTo(right) >= 0;

    public static ReleaseVersion? Parse(string text)
    {
        var parts = text.Split('.');
        return parts.Length == 2
            && DateOnly.TryParseExact(parts[0], DayFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var build)
                ? new ReleaseVersion(day, build)
                : null;
    }

    public int CompareTo(ReleaseVersion other) => (this.Day, this.Build).CompareTo((other.Day, other.Build));

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{this.Day.ToString(DayFormat, CultureInfo.InvariantCulture)}.{this.Build}");
}
