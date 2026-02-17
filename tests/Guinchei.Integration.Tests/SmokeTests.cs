using FluentAssertions;

namespace Guinchei.Integration.Tests;

public sealed class SmokeTests
{
    [Fact]
    public void ProjectIsConfigured()
    {
        true.Should().BeTrue();
    }
}
