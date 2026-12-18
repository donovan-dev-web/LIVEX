using System.Diagnostics;
using Prism.Viewer;
using Xunit.Abstractions;

namespace Prism.Viewer.Tests;

/// <summary>
/// REV-13 : cadence du viewer. La cadence de rendu est configurable et validée ; la cadence
/// des ticks est mesurée sur l'horloge réelle de l'hôte embarqué (mode embarqué du viewer), sans
/// fenêtre graphique. Limite : le rendu OpenGL n'est pas mesuré ici (aucun écran dans la session
/// de test) ; seule l'horloge de session et la validation de la cadence de rendu le sont.
/// </summary>
public sealed class ViewerCadenceTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData(1)]
    [InlineData(60)]
    [InlineData(240)]
    [InlineData(1000)]
    public void RenderFpsAcceptsTheValidRange(int framesPerSecond)
    {
        Assert.Equal(framesPerSecond, ViewerCadence.ValidateRenderFps(framesPerSecond));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1001)]
    public void RenderFpsRejectsValuesOutsideTheRange(int framesPerSecond)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ViewerCadence.ValidateRenderFps(framesPerSecond));
    }

    [Fact]
    public async Task EmbeddedHostClockHonorsTwoTicksPerSecond()
    {
        var (elapsedMs, intervalsMs, ticks, observedTicksPerSecond) =
            await MeasureEmbeddedClockAsync(ticksPerSecond: 2d, ticksToObserve: 10);

        output.WriteLine(
            $"config=2 t/s ticks={ticks} elapsed={elapsedMs:F1} ms meanInterval={intervalsMs.Average():F1} ms observed={observedTicksPerSecond:F3} t/s");
        Assert.InRange(intervalsMs.Average(), 430d, 750d);
    }

    [Fact]
    public async Task EmbeddedHostClockHonorsTheTargetCadenceOfEightTicksPerMinute()
    {
        // Cible REV-13 : 480 ticks/jour (profil courant), une journée simulée en une heure réelle
        // = 8 ticks/minute = 0,133333… tick/s (7 500 ms par tick).
        const double targetTicksPerSecond = 8d / 60d;
        var (elapsedMs, intervalsMs, ticks, observedTicksPerSecond) =
            await MeasureEmbeddedClockAsync(ticksPerSecond: targetTicksPerSecond, ticksToObserve: 3);

        output.WriteLine(
            $"config={targetTicksPerSecond:F10} t/s ticks={ticks} elapsed={elapsedMs:F1} ms meanInterval={intervalsMs.Average():F1} ms observed={observedTicksPerSecond:F5} t/s observedPerMinute={observedTicksPerSecond * 60d:F3}");
        Assert.InRange(intervalsMs.Average(), 7_000d, 8_200d);
    }

    private static async Task<(double ElapsedMs, List<double> IntervalsMs, int Ticks, double ObservedTicksPerSecond)>
        MeasureEmbeddedClockAsync(double ticksPerSecond, int ticksToObserve)
    {
        var contentDirectory = Path.Combine(FindPrismRoot(), "content", "minimal");
        await using var connection = new ViewerLiveConnection();
        await using var host = new ViewerEmbeddedHost(connection, seed: 12345, contentDirectory, ticksPerSecond);
        host.Start();
        Assert.Null(host.Error);

        var timestamps = new List<double>(ticksToObserve);
        var stopwatch = Stopwatch.StartNew();
        long lastTick = -2;
        var deadline = stopwatch.Elapsed + TimeSpan.FromSeconds(60);
        while (timestamps.Count < ticksToObserve && stopwatch.Elapsed < deadline)
        {
            var completed = host.Runtime.Status.LastCompletedTick;
            if (completed != lastTick && completed >= 0)
            {
                lastTick = completed;
                timestamps.Add(stopwatch.Elapsed.TotalMilliseconds);
            }

            await Task.Delay(10);
        }

        Assert.Equal(ticksToObserve, timestamps.Count);
        var intervals = new List<double>();
        for (var index = 1; index < timestamps.Count; index++)
        {
            intervals.Add(timestamps[index] - timestamps[index - 1]);
        }

        var elapsed = timestamps[^1] - timestamps[0];
        var observedTicksPerSecond = (ticksToObserve - 1) / (elapsed / 1000d);
        return (elapsed, intervals, ticksToObserve, observedTicksPerSecond);
    }

    private static string FindPrismRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Prism.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate Prism.sln from the viewer test output directory.");
    }
}
