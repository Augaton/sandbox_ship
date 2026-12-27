using SandboxShip.Sim.Net;
using Xunit;

namespace SandboxShip.Sim.Tests;

public class SeatKeysTests
{
    [Fact]
    public void Only_the_key_of_the_player_who_left_gives_its_seat_back()
    {
        var keys = new SeatKeys();
        var (bob, eve) = (keys.Issue(2), keys.Issue(3));
        Assert.Null(keys.Find(bob));
        keys.Left(2, "Bob", 7);
        Assert.True(keys.Waits("Bob"));
        Assert.Null(keys.Find(""));
        Assert.Null(keys.Find(eve));
        Assert.Null(keys.Find(new string('é', SeatKeys.Length)));
        Assert.Equal(("Bob", 7), keys.Find(bob));
        keys.Returned("Bob");
        Assert.Null(keys.Find(bob));
    }

    [Fact]
    public void Each_player_has_a_key_of_its_own()
    {
        var keys = new SeatKeys();
        var all = Enumerable.Range(2, 50).Select(keys.Issue).ToList();
        Assert.Equal(50, all.Distinct().Count());
        Assert.All(all, k => Assert.Equal(SeatKeys.Length, k.Length));
    }

    [Fact]
    public void A_new_game_forgets_the_seats_kept_but_not_who_plays()
    {
        var keys = new SeatKeys();
        var (bob, eve) = (keys.Issue(2), keys.Issue(3));
        keys.Left(2, "Bob", 7);
        keys.Clear();
        Assert.Null(keys.Find(bob));
        keys.Left(3, "Eve", 8);
        Assert.Equal(("Eve", 8), keys.Find(eve));
    }

    [Fact]
    public void The_key_goes_with_the_welcome_and_comes_back_with_the_hello()
    {
        var key = new SeatKeys().Issue(2);
        Assert.Equal(key, ((Message.Welcome)Protocol.Decode(Protocol.Encode(new Message.Welcome(2, "Partie", key)))).Key);
        Assert.Equal(key, ((Message.Hello)Protocol.Decode(Protocol.Encode(Protocol.Hello("1", "Bob", false, key)))).Key);
        Assert.Throws<InvalidDataException>(() => Protocol.Decode(Protocol.Encode(Protocol.Hello("1", "Bob", false, key + "0"))));
    }
}
