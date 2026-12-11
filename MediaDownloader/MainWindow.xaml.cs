using System.Windows;

namespace MediaDownloader;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void ShowDownloads_Click(object sender, RoutedEventArgs e)
    {
        if (MainContentTabs is not null)
            MainContentTabs.SelectedIndex = 1;
    }
}
