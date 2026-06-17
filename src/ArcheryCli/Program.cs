using Archery.Core.Auth;
using Archery.Core.Config;
using Archery.Core.FastQuery;
using Archery.Core.Query;
using Archery.Core.Result;
using Archery.Core.Display;
using ArcheryCli.Services;
using CliFx;
using Microsoft.Extensions.DependencyInjection;

namespace ArcheryCli;

public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        // 手动构建 DI 容器
        var services = new ServiceCollection();
        services.AddSingleton<CookieCache>();
        services.AddSingleton<ConfigService>();
        services.AddSingleton<FastQueryService>();
        services.AddSingleton<ArcheryAuthService>();
        services.AddSingleton<ArcheryQueryService>();
        services.AddSingleton<ResultService>();
        services.AddSingleton<DisplayClient>();
        services.AddSingleton<DisplayServiceManager>();
        services.AddSingleton<QueryExecutionService>();
        services.AddSingleton<FastQueryRunService>();
        services.AddSingleton<FastQuerySkillGenerator>();
        var serviceProvider = services.BuildServiceProvider();

        foreach (var descriptor in services)
        {
            var instance = serviceProvider.GetService(descriptor.ServiceType);
            if (instance != null)
                InjectRequiredProperties(serviceProvider, instance);
        }

        return await new CommandLineApplicationBuilder()
            .AddCommandsFromThisAssembly()
            .UseTypeInstantiator(type =>
            {
                var instance = ActivatorUtilities.CreateInstance(serviceProvider, type);
                InjectRequiredProperties(serviceProvider, instance);
                return instance;
            })
            .Build()
            .RunAsync(args);
    }

    private static void InjectRequiredProperties(ServiceProvider serviceProvider, object instance)
    {
        var type = instance.GetType();
        foreach (var property in type.GetProperties().Where(p => p.CanWrite))
        {
            var service = serviceProvider.GetService(property.PropertyType);
            if (service != null)
                property.SetValue(instance, service);
        }
    }
}
