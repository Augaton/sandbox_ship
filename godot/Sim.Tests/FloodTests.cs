using System.Text;
using SandboxShip.Sim.Net;
using Xunit;

namespace SandboxShip.Sim.Tests;

public class FloodTests
{
    static (SecureLinks Host, SecureLinks Player) Linked()
    {
        var (host, player) = (SecureLinks.Hosting(GameLock.For(null)), SecureLinks.Joining(null));
        player.Connected(1, 0);
        var answer = player.Received(1, host.Connected(2, 0)!, 0);
        var accept = host.Received(2, answer.Reply!, 0);
        player.Received(1, accept.Reply!, 0);
        Assert.True(host.Ready(2) && player.Ready(1));
        return (host, player);
    }

    [Fact]
    public void A_player_at_its_usual_pace_is_never_cut_even_after_a_long_frame()
    {
        var intake = new PeerIntake();
        for (var i = 0; i < 60 * 300; i++) Assert.True(intake.Take(200, i / 300.0));
        for (var i = 0; i < 3000; i++) Assert.True(intake.Take(200, 70));
    }

    [Fact]
    public void Too_many_packets_or_bytes_cut_the_player_for_good()
    {
        var packets = new PeerIntake();
        var taken = 0;
        while (packets.Take(1, 0)) taken++;
        Assert.Equal(PeerIntake.PacketsAtOnce, taken);
        Assert.False(packets.Take(1, 1000));

        var bytes = new PeerIntake();
        Assert.True(bytes.Take((int)PeerIntake.BytesAtOnce, 0));
        Assert.False(bytes.Take(1, 0));
    }

    [Fact]
    public void A_host_reports_a_flood_once_then_opens_nothing_more_from_it()
    {
        var (host, player) = Linked();
        var hello = Encoding.UTF8.GetBytes("salut");
        var reports = 0;
        var opened = 0;
        for (var i = 0; i < PeerIntake.PacketsAtOnce + 100; i++)
        {
            var a = host.Received(2, player.Seal(1, hello, true)!, 1);
            if (a.Flooded) reports++;
            if (a.Message is not null)
            {
                Assert.Equal(0, reports);
                opened++;
            }
        }
        Assert.Equal(1, reports);
        Assert.InRange(opened, PeerIntake.PacketsAtOnce - 2, PeerIntake.PacketsAtOnce);
        Assert.True(host.Gone(2));
    }

    [Fact]
    public void A_player_does_not_limit_its_host()
    {
        var (host, player) = Linked();
        for (var i = 0; i < PeerIntake.PacketsAtOnce + 100; i++) Assert.NotNull(player.Received(1, host.Seal(2, [1], true)!, 1).Message);
    }

    [Fact]
    public void Pauses_are_paced()
    {
        var gate = new ChatGate(ChatGate.PauseBurst, ChatGate.PauseEvery);
        Assert.Equal(ChatGate.PauseBurst, Enumerable.Range(0, 100).Count(_ => gate.Allow(2, 0)));
        Assert.True(gate.Allow(2, ChatGate.PauseEvery));
    }

    [Fact]
    public void One_ipv6_network_counts_as_one_address_on_the_online_server()
    {
        var gone = new List<int>();
        var hub = new RelayHub((_, _, _, _) => { }, gone.Add, _ => 0, _ => { });
        var most = new RelayLimits().ConnectionsPerAddress;
        for (var i = 1; i <= most; i++) hub.Connected(i, $"2001:db8:1:2::{i:x}", 0);
        Assert.Empty(gone);
        hub.Connected(100, "2001:db8:1:3::1", 0);
        Assert.Empty(gone);
        hub.Connected(101, "2001:db8:1:2:ffff::1", 0);
        Assert.Equal([101], gone);
    }

    [Theory]
    [InlineData("Ali\u200Bce", "Alice")]
    [InlineData("\u202EecilA", "ecilA")]
    [InlineData("\u200B", "Joueur")]
    [InlineData("abcdefghijklmnopqrs\U0001F680", "abcdefghijklmnopqrs")]
    public void A_name_holds_no_hidden_letters_nor_half_of_one(string name, string clean) => Assert.Equal(clean, LobbyRoom.CleanName(name));
}
