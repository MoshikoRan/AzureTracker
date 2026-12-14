using CefSharp.Wpf;
using CefSharp;
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Reflection;
using System.IO;
using System.Windows.Threading;
using AzureTracker;
using System.Diagnostics;
using System.Linq;

namespace PRTracker
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private void Application_Startup(object sender, StartupEventArgs e)
        {
            // 1. WPF UI Thread exceptions
            this.DispatcherUnhandledException += App_DispatcherUnhandledException;

            // 2. Background / Non-UI Thread exceptions (fatal)
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;

            // 3. Unobserved async Task exceptions
            TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;

            KillZombies();

            if (!Cef.IsInitialized.HasValue || !Cef.IsInitialized.Value)
            {
                string? sExePath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

                if (!string.IsNullOrEmpty(sExePath))
                {
                    var settings = new CefSettings();
                    settings.CachePath = Path.Combine(sExePath, "cache");
                    settings.LogFile = Path.Combine(sExePath, "CefSharp.log");
                    settings.LogSeverity = LogSeverity.Verbose;

                    // Prevent Chromium from relaunching a non-elevated instance
                    settings.CefCommandLineArgs.Add("do-not-de-elevate");

                    if (!Cef.Initialize(settings))
                    {
                        var exitCode = Cef.GetExitCode();
                        Logger.Instance.Error($"Cef.Initialize failed with exit code: {exitCode}. Check log file for details.");

                        MessageBox.Show(
                            $"Cef.Initialize failed with exit code: {exitCode}. Check log file for details.",
                            "Application Error",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);

                        Application.Current.Shutdown();
                    }
                }
            }
        }

        private void KillZombies()
        {
            try
            {
                foreach (var zombie in Process.GetProcessesByName("AzureTracker.exe").Where(p => p.Id != Environment.ProcessId))
                {
                    try
                    {
                        zombie.Kill(entireProcessTree: true);
                        zombie.WaitForExit();
                    }
                    catch (Exception ex)
                    {
                        Logger.Instance.Error($"KillZombies: {ex.Message}");
                    }

                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"KillZombies: {ex.Message}");
            }

        }

        private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            Logger.Instance.Error($"WPF UI Thread: {e.Exception}");

            MessageBox.Show(
                $"An unexpected error occurred:\n{e.Exception.Message}",
                "Application Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            // Set to true to keep the app running if safe to continue
            e.Handled = true;
        }

        private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception ex)
            {
                Logger.Instance.Error($"Background Thread (Fatal): {ex.Message}");
            }
        }

        private void TaskScheduler_UnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
        {
            Logger.Instance.Error($"Unobserved Task: {e.Exception.Message}");
            e.SetObserved();
        }
    }
}
