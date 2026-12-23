using AppleDeviceHub.Core.Connection;

namespace AppleDeviceHub.Core.Tests.Connection;

public sealed class UnreadableEndpointTrackerTests
{
    private readonly UnreadableEndpointTracker _tracker = new();

    private bool Attempt(string id = "a", bool known = false)
    {
        _tracker.BeginRead();
        return _tracker.RecordFailure(id, known);
    }

    [Fact]
    public void The_first_failure_fails_the_read_and_the_second_in_a_row_is_skipped()
    {
        Assert.False(Attempt());
        Assert.True(Attempt());
        Assert.True(Attempt("A")); // ids ignore case
    }

    [Fact]
    public void A_recovered_endpoint_fails_the_read_again()
    {
        Attempt();
        _tracker.BeginRead(); // read without a failure

        Assert.False(Attempt());
    }

    [Fact]
    public void An_endpoint_of_a_paired_device_is_never_skipped()
    {
        Assert.False(Attempt(known: true));
        Assert.False(Attempt(known: true));
    }

    [Fact]
    public void Two_broken_endpoints_need_only_one_failed_read()
    {
        _tracker.BeginRead();
        Assert.False(_tracker.RecordFailure("a", false));
        Assert.False(_tracker.RecordFailure("b", false));

        _tracker.BeginRead();
        Assert.True(_tracker.RecordFailure("a", false));
        Assert.True(_tracker.RecordFailure("b", false));
    }
}
