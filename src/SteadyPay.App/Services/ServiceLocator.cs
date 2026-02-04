using Microsoft.Extensions.DependencyInjection;

namespace SteadyPay.App.Services;

public static class ServiceLocator
{
    public static IServiceProvider Services { get; set; } = new DefaultServiceProviderFactory().CreateServiceProvider(new ServiceCollection());
}
