using System.Diagnostics;
using System.IO;
using System.Windows;
using MediaDownloader.ViewModels;

namespace MediaDownloader;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    private void ShowHome_Click(object sender, RoutedEventArgs e) => MainContentTabs.SelectedIndex = 0;
    private void ShowDownloads_Click(object sender, RoutedEventArgs e) => MainContentTabs.SelectedIndex = 1;
    private void ShowHistory_Click(object sender, RoutedEventArgs e) => MainContentTabs.SelectedIndex = 2;
    private void ShowSettings_Click(object sender, RoutedEventArgs e) => MainContentTabs.SelectedIndex = 3;

    private void OpenSavedFileLocation_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string filePath } ||
            string.IsNullOrWhiteSpace(filePath))
            return;

        try
        {
            var fullPath = Path.GetFullPath(filePath);
            var directory = Path.GetDirectoryName(fullPath);

            if (File.Exists(fullPath))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{fullPath}\"")
                {
                    UseShellExecute = true
                });
            }
            else if (!string.IsNullOrWhiteSpace(directory) && Directory.Exists(directory))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{directory}\"")
                {
                    UseShellExecute = true
                });
            }
            else if (Directory.Exists(fullPath))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{fullPath}\"")
                {
                    UseShellExecute = true
                });
            }
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                this,
                $"Could not open the saved file location.\n\n{exception.Message}",
                "MediaDownloader",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }
}
