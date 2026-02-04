using CommunityToolkit.Mvvm.ComponentModel;
using SteadyPay.App.Services;
using SteadyPay.Data.Repositories;

namespace SteadyPay.App.ViewModels;

public sealed partial class MainWindowViewModel : ObservableObject
{
    public MainWindowViewModel(ProfileRepository profileRepo, Iso8583EngineService engine)
    {
        Assemble = new AssembleViewModel(profileRepo, engine);
        Decode = new DecodeViewModel(profileRepo, engine);
    }

    [ObservableProperty]
    private int selectedTabIndex;

    public AssembleViewModel Assemble { get; }
    public DecodeViewModel Decode { get; }
}

