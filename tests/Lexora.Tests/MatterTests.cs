using Lexora.Domain.Matters;
using Xunit;

namespace Lexora.Tests;

public class MatterTests
{
    private static readonly DateTimeOffset Opened = new(2030, 1, 5, 2, 0, 0, TimeSpan.FromHours(2));

    private static Matter NewMatter(string title, DateOnly? deadline = null, MatterStatus status = MatterStatus.Open) =>
        new(new Client(" Example client "), "LX-001", title, "Property", "Fictional file.", status,
            MatterPriority.Normal, Opened, deadline);

    [Fact]
    public void Opening_preserves_client_and_normalizes_text_and_time()
    {
        var matter = NewMatter(" Sample matter ");
        Assert.Equal("Sample matter", matter.Title);
        Assert.Equal("Example client", matter.Client.Name);
        Assert.Equal(matter.Client.Id, matter.ClientId);
        Assert.Equal(TimeSpan.Zero, matter.OpenedAt.Offset);
        Assert.Null(matter.Deadline);
    }

    [Theory, InlineData(""), InlineData("   ")]
    public void Title_is_required(string title) => Assert.ThrowsAny<ArgumentException>(() => NewMatter(title));

    [Fact]
    public void Title_length_matches_storage_limit() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => NewMatter(new string('a', 161)));

    [Fact]
    public void Deadline_may_equal_open_date_but_cannot_precede_it()
    {
        Assert.Equal(new DateOnly(2030, 1, 5), NewMatter("Matter", new(2030, 1, 5)).Deadline);
        Assert.Throws<ArgumentException>(() => NewMatter("Matter", new(2030, 1, 4)));
    }

    [Fact]
    public void Unknown_status_is_rejected() =>
        Assert.Throws<ArgumentException>(() => NewMatter("Matter", status: (MatterStatus)99));
}
