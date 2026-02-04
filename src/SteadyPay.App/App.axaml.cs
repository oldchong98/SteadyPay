using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using SteadyPay.App.Services;
using SteadyPay.App.ViewModels;
using SteadyPay.Data.Repositories;
using SteadyPay.Data.Storage;

namespace SteadyPay.App;

public sealed partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var services = new ServiceCollection();

            var profilesPath = AppPaths.GetProfilesJsonPath();
            services.AddSingleton(new IsoProfileStore(profilesPath));
            services.AddSingleton<FieldDefinitionRepository>();
            services.AddSingleton<ProfileRepository>();
            services.AddSingleton<Iso8583EngineService>();
            services.AddSingleton<MainWindowViewModel>();

            ServiceLocator.Services = services.BuildServiceProvider();

            ServiceLocator.Services.GetRequiredService<IsoProfileStore>().EnsureSeeded();

            desktop.MainWindow = new MainWindow
            {
                DataContext = ServiceLocator.Services.GetRequiredService<MainWindowViewModel>()
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
