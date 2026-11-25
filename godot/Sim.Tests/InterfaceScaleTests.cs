// The interface's scale (InterfaceScale.cs): until the player chooses one, it follows the window;
// once chosen, 100 % included, it stays, and older settings files are read without losing a choice.
using Xunit;

namespace SandboxShip.Sim.Tests;

public class InterfaceScaleTests
{
    [Theory]
    [InlineData(1280, 800, 1.0)]
    [InlineData(1366, 768, 1.0)]
    [InlineData(1280, 720, 1.0)]
    [InlineData(1600, 900, 1.1)]
    [InlineData(1920, 1080, 1.25)]
    [InlineData(2560, 1080, 1.25)]
    [InlineData(1920, 1200, 1.5)]
    [InlineData(2560, 1440, 1.5)]
    [InlineData(3840, 2160, 1.5)]
    // A square screen: high enough for 125 %, too narrow for the 1280 pixels the interface needs at more than 100 %.
    [InlineData(1280, 1024, 1.0)]
    public void Until_one_is_chosen_the_scale_follows_the_window(int width, int height, double scale)
    {
        Assert.Equal(scale, InterfaceScale.Auto(width, height));
        Assert.Contains(InterfaceScale.Auto(width, height), InterfaceScale.Offered);
    }

    [Fact]
    public void A_scale_chosen_stays_even_at_100_percent()
    {
        // Written by this version: chosen or not, as the options left it.
        Assert.Equal((1.0, true), InterfaceScale.Read(1, true));
        Assert.Equal((1.0, false), InterfaceScale.Read(1, false));
        Assert.Equal((1.25, true), InterfaceScale.Read(1.25, true));
        // An older file, without the flag: a scale other than the default was chosen; the default follows the window.
        Assert.Equal((1.25, true), InterfaceScale.Read(1.25, false));
        Assert.Equal((0.9, true), InterfaceScale.Read(0.9, false));
        Assert.Equal((1.0, false), InterfaceScale.Read(1, false));
        // A damaged or edited file: within the offered range, or automatic.
        Assert.Equal((1.5, true), InterfaceScale.Read(3, false));
        Assert.Equal((0.75, true), InterfaceScale.Read(0.1, false));
        Assert.Equal((1.0, false), InterfaceScale.Read(double.NaN, true));
    }
}
