using Lexora.Domain.Matters;
using Xunit;

namespace Lexora.Tests;

public class MatterTaskTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_titles_are_rejected(string title) =>
        Assert.Throws<ArgumentException>(() => new MatterTask(Guid.NewGuid(), title, null, DateTimeOffset.UtcNow));

    [Fact]
    public void Completion_is_idempotent_and_can_be_reopened()
    {
        var now = DateTimeOffset.UtcNow;
        var task = new MatterTask(Guid.NewGuid(), " Review draft ", null, now);
        Assert.Equal("Review draft", task.Title);
        task.SetCompleted(true, now);
        task.SetCompleted(true, now.AddMinutes(1));
        Assert.Equal(now, task.CompletedAt);
        task.SetCompleted(false, now.AddMinutes(2));
        Assert.Null(task.CompletedAt);
    }
}
