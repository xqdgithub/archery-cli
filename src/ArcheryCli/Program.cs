using Archery.Core.Auth;
using Archery.Core.Config;
using Archery.Core.QuickQuery;
using Archery.Core.Query;
using Archery.Core.Result;
using Archery.Core.Display;
using Archery.Core.Api;
using Archery.Core.Instance;
using Archery.Core.History;
using Archery.Core.SqlAudit;
using Archery.Core.Workflow;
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
        services.AddSingleton<QuickQueryService>();
        services.AddSingleton<ArcheryAuthService>();
        services.AddSingleton<ArcheryApiClient>();
        services.AddSingleton<ArcheryInstanceService>();
        services.AddSingleton<InstanceCatalogService>();
        services.AddSingleton<ArcheryHistoryService>();
        services.AddSingleton<ArcherySqlAuditService>();
        services.AddSingleton<ArcheryWorkflowService>();
        services.AddSingleton<ArcheryQueryService>();
        services.AddSingleton<ResultService>();
        services.AddSingleton<DisplayClient>();
        services.AddSingleton<DisplayServiceManager>();
        services.AddSingleton<QueryExecutionService>();
        services.AddSingleton<QuickQueryRunService>();
        services.AddSingleton<QuickQuerySkillGenerator>();
        services.AddSingleton<McpToolHandler>();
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
