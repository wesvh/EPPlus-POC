using ExcelRunner.Application.Contracts;
using ExcelRunner.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ExcelRunner.Application.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationLayer(this IServiceCollection services)
    {
        services.AddScoped<ITemplateRunner, TemplateRunner>();
        return services;
    }
}
