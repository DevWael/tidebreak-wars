using System.Net;
using System.Net.Sockets;
using System.Text;
using TidebreakWars.Together;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What routers answer, in all the ways that they write it. The libraries of .NET for this are not shipped with the game.</summary>
public class PlainWebTests
{
    private const string Page = "<?xml version=\"1.0\"?><root><device><service><serviceType>urn:a:1</serviceType><controlURL>/no</controlURL></service><s:service a=\"b\">\n<serviceType> urn:b:1 </serviceType><controlURL>/c?a=1&amp;b=2</controlURL></s:service></device></root>";

    [Theory]
    [InlineData("HTTP/1.1 200 OK\r\nContent-Length: {0}\r\n\r\n{1}", false)]
    [InlineData("HTTP/1.0 200 OK\r\nServer: x\r\n\r\n{1}", true)]
    [InlineData("HTTP/1.1 200 OK\r\ntransfer-encoding: chunked\r\n\r\n{2}", false)]
    [InlineData("HTTP/1.1 100 Continue\r\n\r\nHTTP/1.1 200 OK\r\ncontent-length:{0}\r\n\r\n{1}", false)]
    public async Task Every_way_of_writing_an_answer_is_read(string answer, bool hangsUp)
    {
        string pieces = $"{10:x}\r\n{Page[..10]}\r\n{Page.Length - 10:X};x=1\r\n{Page[10..]}\r\n0\r\n\r\n";
        Assert.Equal(Page, await Asked(string.Format(answer, Page.Length, Page, pieces), hangsUp));
    }

    [Theory]
    [InlineData("HTTP/1.1 500 No\r\nContent-Length: 2\r\n\r\nno")]
    [InlineData("HTTP/1.1 302 Found\r\nLocation: http://1.2.3.4/\r\nContent-Length: 2\r\n\r\nno")]
    [InlineData("HTTP/1.1 200 OK\r\nContent-Length: 999999999\r\n\r\nno")]
    [InlineData("HTTP/1.1 200 OK\r\nContent-Length: 50\r\n\r\nno")]
    [InlineData("nonsense\r\n\r\n")]
    [InlineData("")]
    public async Task A_bad_answer_is_none(string answer) => Assert.Null(await Asked(answer, true));

    [Fact]
    public async Task Who_sends_without_an_end_is_not_heard_for_long()
    {
        string? said = await Asked("HTTP/1.1 200 OK\r\n\r\n" + new string('x', 1 << 19), false);
        Assert.Null(said);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Asked("HTTP/1.1 200 OK\r\n\r\nand then nothing", false, 300));
    }

    [Fact]
    public async Task Only_a_number_address_by_plain_http()
    {
        Assert.Null(await PlainWeb.Ask(new Uri("http://somewhere.example/a"), CancellationToken.None));
        Assert.Null(await PlainWeb.Ask(new Uri("https://127.0.0.1/a"), CancellationToken.None));
    }

    [Fact]
    public void The_words_between_the_signs()
    {
        string[] services = [.. PlainWeb.Inside(Page, "service")];
        Assert.Equal(2, services.Length);
        Assert.Equal(("urn:b:1", "/c?a=1&b=2"), (PlainWeb.Word(services[1], "serviceType"), PlainWeb.Word(services[1], "controlURL")));
        Assert.Null(PlainWeb.Word(Page, "serviceTyp"));
        foreach (string broken in new[] { "", "<", "<a", "<a>", "</a>", "<a/>", "<a></b>", "<a></a", ">a<" }) Assert.Null(PlainWeb.Word(broken, "a"));
        Assert.Empty(PlainWeb.Inside(string.Concat(Enumerable.Repeat("<a>", 80_000)), "a"));
    }

    private static async Task<string?> Asked(string answer, bool hangsUp, int within = 4000)
    {
        using var router = new TcpListener(IPAddress.Loopback, 0);
        router.Start();
        using var end = new CancellationTokenSource();
        Task answers = Task.Run(async () =>
        {
            using TcpClient who = await router.AcceptTcpClientAsync();
            NetworkStream stream = who.GetStream();
            var question = new StringBuilder();
            var some = new byte[4096];
            while (!question.ToString().EndsWith("<q/>")) question.Append(Encoding.ASCII.GetString(some, 0, await stream.ReadAsync(some)));
            Assert.StartsWith("POST /c?a=1 HTTP/1.1\r\n", question.ToString());
            Assert.Contains("\r\nContent-Length: 4\r\nSOAPAction: \"x\"\r\n\r\n<q/>", question.ToString());
            try
            {
                byte[] all = Encoding.ASCII.GetBytes(answer);
                for (int at = 0; at < all.Length; at += 700) await stream.WriteAsync(all.AsMemory(at, Math.Min(700, all.Length - at)));
                if (!hangsUp) await Task.Delay(Timeout.Infinite, end.Token);
            }
            catch (Exception gone) when (gone is IOException or OperationCanceledException) { }
        });
        try { return await PlainWeb.Ask(new Uri($"http://127.0.0.1:{((IPEndPoint)router.LocalEndpoint).Port}/c?a=1"), CancellationToken.None, "<q/>", "SOAPAction: \"x\"\r\n", within); }
        finally { end.Cancel(); await answers; }
    }
}
