using Glisse.Demo.Shell;
using Microsoft.UI.Xaml;

namespace Glisse.Demo;

public partial class App : Application
{
    private Window? _window;

    public App()
    {
        InitializeComponent();
        UnhandledException += OnUnhandledException;
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            // The first entry is the executable itself.
            var options = LaunchOptions.Parse(Environment.GetCommandLineArgs().Skip(1).ToArray());

            AppSettings.Theme = options.Theme;
            AppSettings.Scene = options.Scene;

            _window = new MainWindow(options);
            _window.Activate();
        }
        catch (Exception exception)
        {
            Report(exception);
            throw;
        }
    }

    private void OnUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs args)
    {
        Report(args.Exception);
    }

    /// <summary>
    /// A WinUI app dies without a word when XAML fails to load, so the sample
    /// writes what happened somewhere a person can read it.
    /// </summary>
    private static void Report(Exception? exception)
    {
        if (exception is null)
        {
            return;
        }

        try
        {
            var path = Path.Combine(Path.GetTempPath(), "glisse-demo-crash.log");
            File.WriteAllText(path, exception.ToString());
        }
        catch (Exception)
        {
            // Nothing useful to do if even that fails.
        }
    }
}
