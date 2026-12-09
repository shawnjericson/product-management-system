using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Console;
using ProductManagement;
using ProductManagement.Cli;

Console.OutputEncoding = Encoding.UTF8;

// Gõ tiếng Việt có dấu: trên Windows, khi nhập từ bàn phím, dùng UTF-16 để console đọc qua API Unicode.
// Khi nhập từ file/pipe thì đọc UTF-8.
Console.InputEncoding = OperatingSystem.IsWindows() && !Console.IsInputRedirected ? Encoding.Unicode : Encoding.UTF8;

// Đọc appsettings.json cạnh file chạy, nên chạy từ thư mục nào cũng được
HostApplicationBuilder builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    ContentRootPath = AppContext.BaseDirectory,
});

// Log chẩn đoán ghi ra stderr để không lẫn với kết quả in ra stdout
builder.Logging.AddSimpleConsole(options => options.SingleLine = true);
builder.Services.Configure<ConsoleLoggerOptions>(options => options.LogToStandardErrorThreshold = LogLevel.Trace);

builder.Services.AddProductManagement(builder.Configuration);
builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions
{
    ValidateOnBuild = true,
    ValidateScopes = true,
}));

using IHost host = builder.Build();

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cancellation.Cancel();
};

return await host.Services.GetRequiredService<CliApplication>().RunAsync(args, cancellation.Token);
