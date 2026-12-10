using CommunityToolkit.Mvvm.ComponentModel;

namespace MediaDownloader.ViewModels;

public partial class MainViewModel : ObservableObject
{
    [ObservableProperty]
    private string windowTitle = "MediaDownloader";

    [ObservableProperty]
    private string statusMessage = "Ready";
}
