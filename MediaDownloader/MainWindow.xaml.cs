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
}
