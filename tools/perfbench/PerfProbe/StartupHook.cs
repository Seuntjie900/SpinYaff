// The startup hook of PerfProbe (DOTNET_STARTUP_HOOKS=<path of PerfProbe.dll>): the forum's deps.json does not list
// PerfProbe, so the hosting startup (ASPNETCORE_HOSTINGSTARTUPASSEMBLIES=PerfProbe) could not load it by name.
// The hook is loaded by path and resolves the name to itself. A startup hook must be in the global namespace.

using System.Runtime.Loader;

internal static class StartupHook
{
    public static void Initialize()
    {
        var self = typeof(StartupHook).Assembly;

        AssemblyLoadContext.Default.Resolving += (_, name) => name.Name == self.GetName().Name ? self : null;
    }
}
