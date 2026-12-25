using CommunityToolkit.Mvvm.ComponentModel;
using Nockx.ViewModels.PageViewModels;

namespace Nockx.ViewModels;

public partial class MainWindowViewModel : ViewModelBase {
	public ChatListViewModel ChatList { get; }

    [ObservableProperty]
    public partial PageViewModel? CurrentPage { get; set; }
}