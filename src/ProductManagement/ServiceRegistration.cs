using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProductManagement.Cli;
using ProductManagement.Data;
using ProductManagement.Services;

namespace ProductManagement;

public static class ServiceRegistration
{
    public const string ConnectionStringName = "ProductDb";

    public static IServiceCollection AddProductManagement(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        string connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Thiếu connection string '{ConnectionStringName}' trong appsettings.json.");

        // Kết nối SQL Server; tự thử lại khi gặp lỗi kết nối tạm thời
        services.AddDbContextFactory<AppDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure(maxRetryCount: 3)));

        services.AddSingleton<CategoryService>();
        services.AddSingleton<SupplierService>();
        services.AddSingleton<ProductService>();
        services.AddSingleton<ProductQueries>();
        services.AddSingleton<DatabaseSeeder>();
        services.AddSingleton(_ => new ConsoleIO(Console.In, Console.Out, Console.Error));

        services.AddTransient<MenuApp>();
        services.AddTransient<DemoRunner>();
        services.AddTransient<CliApplication>();

        return services;
    }
}
