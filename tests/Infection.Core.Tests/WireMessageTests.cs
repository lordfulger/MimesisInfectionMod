using System;
using System.Linq;
using Infection.Core;
using Xunit;

public class WireMessageTests
{
    [Fact]
    public void Every_type_survives_a_round_trip()
    {
        foreach (MessageType t in Enum.GetValues(typeof(MessageType)))
        {
            var m = new WireMessage(t, 7, ulong.MaxValue, 42);
            Assert.True(WireMessage.TryDecode(m.Encode(), out var back));
            Assert.Equal(m, back);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("hello everyone")]
    [InlineData("\u0001INFECT2|1|7|1|2")]
    [InlineData("\u0001INFECT1|1|7|1")]
    [InlineData("\u0001INFECT1|1|7|1|2|3")]
    [InlineData("\u0001INFECT1|999|7|1|2")]
    [InlineData("\u0001INFECT1|1|x|1|2")]
    [InlineData("\u0001INFECT1|1|7|-1|2")]
    public void Garbage_is_refused(string? text) => Assert.False(WireMessage.TryDecode(text, out _));

    [Fact]
    public void Oversized_is_refused()
        => Assert.False(WireMessage.TryDecode("\u0001INFECT1|1|7|1|" + new string('0', 300) + "2", out _));

    [Fact]
    public void Only_the_host_may_send_results_and_only_clients_need_requests()
    {
        var anyone = new[] { MessageType.Hello, MessageType.AskDisguise, MessageType.AskUndisguise, MessageType.AskVoice };
        foreach (MessageType t in Enum.GetValues(typeof(MessageType)))
        {
            var m = new WireMessage(t, 1, 0, 0);
            Assert.True(m.IsAllowedFrom(true));
            Assert.Equal(anyone.Contains(t), m.IsAllowedFrom(false));
        }
    }
}
