using Xunit;

namespace Launcher.Tests.EndToEnd;

[AttributeUsage(AttributeTargets.Method)]
internal sealed class RequiresPublishedSyneFactAttribute : FactAttribute
{
    public RequiresPublishedSyneFactAttribute()
    {
        string? publishedRoot = Environment.GetEnvironmentVariable("LIVEX_SYNE_PUBLISHED_ROOT");
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsWindows())
        {
            Skip = "The SYNE component manifest declares linux and windows executables only.";
        }
        else if (string.IsNullOrWhiteSpace(publishedRoot) || !Directory.Exists(publishedRoot))
        {
            Skip = "Requires LIVEX_SYNE_PUBLISHED_ROOT pointing to the published SYNE component.";
        }
    }
}

[AttributeUsage(AttributeTargets.Method)]
internal sealed class RequiresJ3ComponentsFactAttribute : FactAttribute
{
    public RequiresJ3ComponentsFactAttribute()
    {
        Skip = J3RealComponentsEndToEndTests.MissingPrerequisite();
    }
}
