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
}
