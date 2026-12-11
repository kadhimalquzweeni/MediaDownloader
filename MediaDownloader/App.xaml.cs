using System.Windows;
using MediaDownloader.Services;
using MediaDownloader.ViewModels;

namespace MediaDownloader;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var ytDlpService = new YtDlpService();
        var downloadService = new YtDlpDownloadService(ytDlpService);
        var viewModel = new MainViewModel(
            ytDlpService,
            downloadService,
            new AppSettingsService(),
            new DownloadHistoryService(),
            new AppLogService());

        var mainWindow = new MainWindow(viewModel);
        MainWindow = mainWindow;
        mainWindow.Show();
    }
}
