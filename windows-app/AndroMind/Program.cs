using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using AndroMind.Services;
using AndroMind.ViewModels;

namespace AndroMind;

internal static class Program
{
    private static IHost? _host;

    /// <summary>
    /// The main entry point for the application.
    /// </summary>
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        // Build dependency injection container
        _host = Host.CreateDefaultBuilder()
            .ConfigureServices((context, services) =>
            {
                // Register services
                services.AddSingleton<IAdbService, AdbService>();
                services.AddSingleton<IDeviceManager, DeviceManager>();
                services.AddSingleton<ILLMService, LLMService>();
                
                // Register ViewModels
                services.AddTransient<MainViewModel>();
                
                // Register Forms
                services.AddTransient<MainForm>();
            })
            .Build();

        // Start the application
        var mainForm = _host.Services.GetRequiredService<MainForm>();
        Application.Run(mainForm);
    }

    public static IServiceProvider Services => _host?.Services ?? throw new InvalidOperationException("Services not initialized");
}