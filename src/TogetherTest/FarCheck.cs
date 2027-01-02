using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using TidebreakWars.Together;

namespace TidebreakWars.TogetherTest;

/// <summary>For the evening before the first match with a friend far away: does this network find him? It writes a code of its own into the public phone book and looks it up again from a second socket. tools/far_check.sh, docs/far-friends.md</summary>
public static class FarCheck
{
    public static int Run(string[] roots, int seconds, string file)
    {
        var clock = Stopwatch.StartNew();
        long Now() => clock.ElapsedMilliseconds;
        TableCode code = TableCode.Draw();
        var settings = new FarSettings { Roots = roots.Length > 0 ? roots : FarSettings.Public, AsksRouter = true };
        Console.WriteLine($"Asking the public phone book, at most {seconds} seconds.");
        var box = new byte[2048];
        bool written = false, found = false;
        string[] notes = [];
        bool? each;
        bool door, answers;
        if (!NetworkInterface.GetIsNetworkAvailable()) return Say("BLOCKED. This computer has no network.");
        using (var host = new FarCarrier(new UdpCarrier(), code, Now, settings) { Leads = true, Seeks = true })
        {
            long writtenAt = -1;
            FarCarrier? guest = null;
            // The second one looks it up when the first one stands there, and for the router's answer a moment is left.
            while (Now() < seconds * 1000L && !(found && Now() > 12_000))
            {
                host.Receive(box, out _);
                if (!written && host.IsWritten) (written, writtenAt) = (true, Now());
                if (written && guest == null && Now() - writtenAt > 2000) guest = new FarCarrier(new UdpCarrier(), code, Now, settings with { AsksRouter = false }) { Seeks = true };
                guest?.Receive(box, out _);
                found |= guest?.IsNamed == true;
                if (!host.BookAnswers && Now() > 20_000) break;
                Thread.Sleep(2);
            }
            (each, door, answers) = (host.EachAnotherDoor, host.HasDoor, host.BookAnswers);
            notes = [.. host.Notes.Select(n => $"first: {n}"), .. host.Report().Select(n => $"first: {n}"), .. guest?.Notes.Select(n => $"second: {n}") ?? [], .. guest?.Report().Select(n => $"second: {n}") ?? []];
            guest?.Dispose();
        }
        FarCarrier.LastWords(3000);
        string router = door ? "The router opens a door when the game asks for it (UPnP or NAT-PMP is on)." : each == true ? "The router gives everybody another door, and opens none when the game asks." : each == false ? "The router keeps one door for all, as most do." : "The router could not be judged.";
        Console.WriteLine($"Router: {router}");
        return Say(!answers ? "BLOCKED. The public phone book does not answer. Either there is no internet, or this network or a firewall lets no UDP out. Try a phone as the network, and allow the game in the firewall."
            : !written || !found ? "BLOCKED. The phone book answers, but an entry of this computer is not found again. Try once more; if it stays so, try a phone as the network."
            : each == true && !door ? "WORKS WITH MOST FRIENDS. Not with a friend whose router is strict too. Turn on UPnP in the router, or use another network then."
            : "WORKS.");

        int Say(string result)
        {
            Console.WriteLine($"Result: {result}");
            File.WriteAllLines(file, [$"{DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC, {Environment.OSVersion}", $"Result: {result}", .. notes]);
            Console.WriteLine($"The details are in {file}");
            return result.StartsWith('W') ? 0 : 1;
        }
    }
}
