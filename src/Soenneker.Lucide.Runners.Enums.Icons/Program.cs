using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration.EnvironmentVariables;
using Microsoft.Extensions.Hosting;
using Serilog;
using Soenneker.Enums.DeployEnvironment;
using Soenneker.Extensions.LoggerConfiguration;
using Soenneker.Extensions.ValueTask;
using Soenneker.Runners.Hosting;

namespace Soenneker.Lucide.Runners.Enums.Icons;

/// <summary>
/// Represents the program.
/// </summary>
public sealed class Program
{
    private static string? _environment;

    /// <summary>
    /// Runs the application using the supplied command-line arguments.
    /// </summary>
    /// <param name="args">Command-line arguments passed to the application.</param>
    /// <returns>A task that completes when the application exits.</returns>
    public static async Task Main(string[] args)
    {
        _environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");

        if (string.IsNullOrWhiteSpace(_environment))
            throw new InvalidOperationException("ASPNETCORE_ENVIRONMENT is not set.");

        await RunnerHost.Run(token => CreateHostBuilder(args).RunConsoleAsync(token));
    }

    /// <summary>
    /// Used for WebApplicationFactory, cannot delete, cannot change access, cannot change number of parameters.
    /// </summary>
    /// <param name="args">Command-line arguments passed to the application.</param>
    /// <returns>A host builder configured with the application services and settings.</returns>
    public static IHostBuilder CreateHostBuilder(string[] args)
    {
        string? environment = _environment ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        if (string.IsNullOrWhiteSpace(environment))
            throw new InvalidOperationException("ASPNETCORE_ENVIRONMENT is not set.");

        DeployEnvironment envEnum = DeployEnvironment.FromName(environment);

        LoggerConfigurationExtension.BuildBootstrapLoggerAndSetGloballySync(envEnum);

        IHostBuilder host = Host.CreateDefaultBuilder(args)
            .ConfigureAppConfiguration(static (_, builder) =>
            {
                // Keep environment overrides last without loading the process environment twice.
                var sources = builder.Sources;
                for (int i = sources.Count - 1; i >= 0; i--)
                {
                    if (sources[i] is not EnvironmentVariablesConfigurationSource { Prefix: null or "" } environment)
                        continue;

                    if (i != sources.Count - 1)
                    {
                        sources.RemoveAt(i);
                        sources.Add(environment);
                    }

                    break;
                }
            })
            .UseSerilog()
            .ConfigureServices((_, services) => { Startup.ConfigureServices(services); });

        return host;
    }
}
