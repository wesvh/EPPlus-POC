using ExcelRunner.Application.Contracts;
using ExcelRunner.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ExcelRunner.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddExcelInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IExcelTemplateEngine, ExcelTemplateService>();
        return services;
    }
}
