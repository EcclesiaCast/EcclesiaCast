using EcclesiaCast.Core.Remote;

namespace EcclesiaCast.Core.Tests.Remote;

public class PinAttemptLimiterTests
{
    private static readonly DateTimeOffset Sunday =
        new(2026, 9, 13, 10, 0, 0, TimeSpan.FromHours(-3));

    /// <summary>A different wrong PIN each time, as fast as a script sends them.</summary>
    private static void Miss(PinAttemptLimiter limiter, string client, int times, int first = 1000)
    {
        for (var i = 0; i < times; i++)
            limiter.RecordFailure(client, (first + i).ToString(), Sunday);
    }

    [Fact]
    public void A_client_that_never_missed_can_try()
    {
        var limiter = new PinAttemptLimiter();

        Assert.Null(limiter.RetryAfter("192.168.1.50", Sunday));
    }

    [Fact]
    public void A_couple_of_fat_fingered_tries_do_not_lock_anyone_out()
    {
        var limiter = new PinAttemptLimiter(maxAttempts: 5);

        Miss(limiter, "192.168.1.50", 4);

        Assert.Null(limiter.RetryAfter("192.168.1.50", Sunday));
    }

    [Fact]
    public void The_lockout_starts_at_the_last_allowed_miss()
    {
        var limiter = new PinAttemptLimiter(maxAttempts: 5, lockout: TimeSpan.FromMinutes(5));

        Miss(limiter, "192.168.1.50", 5);

        Assert.Equal(TimeSpan.FromMinutes(5), limiter.RetryAfter("192.168.1.50", Sunday));
    }

    [Fact]
    public void Waiting_it_out_clears_the_lockout()
    {
        var limiter = new PinAttemptLimiter(maxAttempts: 5, lockout: TimeSpan.FromMinutes(5));

        Miss(limiter, "192.168.1.50", 5);

        Assert.NotNull(limiter.RetryAfter("192.168.1.50", Sunday.AddMinutes(4)));
        Assert.Null(limiter.RetryAfter("192.168.1.50", Sunday.AddMinutes(6)));
    }

    [Fact]
    public void After_the_wait_the_client_starts_from_zero()
    {
        var limiter = new PinAttemptLimiter(maxAttempts: 5, lockout: TimeSpan.FromMinutes(5));

        Miss(limiter, "192.168.1.50", 5);

        var later = Sunday.AddMinutes(6);
        Assert.Null(limiter.RetryAfter("192.168.1.50", later));

        // One more miss must not put the client straight back in the corner.
        limiter.RecordFailure("192.168.1.50", "2000", later);
        Assert.Null(limiter.RetryAfter("192.168.1.50", later));
    }

    [Fact]
    public void Misses_far_apart_never_add_up()
    {
        var limiter = new PinAttemptLimiter(maxAttempts: 5, window: TimeSpan.FromMinutes(5));

        // One wrong PIN a week, forever, is a volunteer with a bad memory.
        for (var week = 0; week < 10; week++)
            limiter.RecordFailure("192.168.1.50", (1000 + week).ToString(), Sunday.AddDays(7 * week));

        Assert.Null(limiter.RetryAfter("192.168.1.50", Sunday.AddDays(70)));
    }

    [Fact]
    public void Getting_the_pin_right_wipes_the_slate()
    {
        var limiter = new PinAttemptLimiter(maxAttempts: 5);

        Miss(limiter, "192.168.1.50", 4);
        limiter.RecordSuccess("192.168.1.50", "7315");
        Miss(limiter, "192.168.1.50", 4, first: 2000);

        Assert.Null(limiter.RetryAfter("192.168.1.50", Sunday));
    }

    [Fact]
    public void The_obs_pin_does_not_buy_more_guesses_at_the_phones()
    {
        var limiter = new PinAttemptLimiter(maxAttempts: 5);

        Miss(limiter, "192.168.1.50", 4);
        limiter.RecordSuccess("192.168.1.50", "4826", forgetFailures: false);
        Miss(limiter, "192.168.1.50", 1, first: 2000);

        Assert.NotNull(limiter.RetryAfter("192.168.1.50", Sunday, "4826"));
    }

    [Fact]
    public void A_stale_page_repeating_its_old_pin_counts_as_one_miss()
    {
        // The streaming page asks three times a second. A stale PIN in OBS
        // must not lock the machine out.
        var limiter = new PinAttemptLimiter(maxAttempts: 5);

        for (var i = 0; i < 2000; i++)
            limiter.RecordFailure("192.168.1.50", "1111", Sunday.AddMilliseconds(i * 300));

        Assert.Null(limiter.RetryAfter("192.168.1.50", Sunday.AddMinutes(10)));
    }

    [Fact]
    public void Guessing_without_a_pause_gets_locked_out_at_the_fifth_pin()
    {
        var limiter = new PinAttemptLimiter(maxAttempts: 5);

        for (var i = 0; i < 5; i++)
            limiter.RecordFailure("192.168.1.50", (1000 + i).ToString(), Sunday.AddMilliseconds(i));

        Assert.NotNull(limiter.RetryAfter("192.168.1.50", Sunday.AddSeconds(1)));
    }

    [Fact]
    public void Changing_address_does_not_give_endless_guesses()
    {
        var limiter = new PinAttemptLimiter(maxAttempts: 5, maxAcrossClients: 30);
        limiter.RecordSuccess("192.168.1.20", "7315");

        for (var device = 0; device < 8; device++)
            Miss(limiter, $"192.168.1.{100 + device}", 4, first: 1000 + device * 10);

        // A new address is turned away; the phone that was already in is not,
        // as long as it sends the PIN it got right.
        Assert.NotNull(limiter.RetryAfter("192.168.1.200", Sunday, "7315"));
        Assert.Null(limiter.RetryAfter("192.168.1.20", Sunday, "7315"));
        Assert.NotNull(limiter.RetryAfter("192.168.1.20", Sunday, "1234"));
        Assert.Null(limiter.RetryAfter("192.168.1.200", Sunday.AddMinutes(6), "7315"));
    }

    [Fact]
    public void One_phone_locking_itself_out_leaves_the_rest_alone()
    {
        var limiter = new PinAttemptLimiter(maxAttempts: 5);

        Miss(limiter, "192.168.1.50", 5);

        Assert.NotNull(limiter.RetryAfter("192.168.1.50", Sunday.AddSeconds(12)));
        Assert.Null(limiter.RetryAfter("192.168.1.51", Sunday.AddSeconds(12)));
    }

    [Fact]
    public void Restarting_the_remote_lets_a_locked_out_volunteer_back_in()
    {
        var limiter = new PinAttemptLimiter(maxAttempts: 5);

        Miss(limiter, "192.168.1.50", 5);
        Assert.NotNull(limiter.RetryAfter("192.168.1.50", Sunday.AddSeconds(12)));

        limiter.Clear();

        Assert.Null(limiter.RetryAfter("192.168.1.50", Sunday.AddSeconds(12)));
    }

    [Fact]
    public void Forged_addresses_cannot_grow_the_table_without_bound()
    {
        var limiter = new PinAttemptLimiter(maxAttempts: 5, window: TimeSpan.FromMinutes(5), maxAcrossClients: 5000);

        // A thousand addresses, each with a single miss, an hour ago.
        for (var i = 0; i < 1000; i++)
            limiter.RecordFailure($"10.0.{i / 256}.{i % 256}", "1000", Sunday);

        limiter.RecordFailure("192.168.1.50", "1000", Sunday.AddHours(1));

        Assert.True(limiter.TrackedClients < 1000, $"quedaron {limiter.TrackedClients} clientes en la tabla");
        Assert.Null(limiter.RetryAfter("10.0.0.1", Sunday.AddHours(1)));
    }
}
