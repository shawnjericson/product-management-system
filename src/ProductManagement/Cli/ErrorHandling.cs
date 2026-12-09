using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ProductManagement.Cli;

/// <summary>
/// Đổi lỗi nghiệp vụ và lỗi database thành thông báo cho người dùng, để một thao tác lỗi
/// không làm dừng cả chương trình. Lỗi lập trình (bug) không bị nuốt mà vẫn được ném ra.
/// </summary>
internal static class ErrorHandling
{
    public static bool IsExpected(Exception exception) =>
        exception is ArgumentException
            or KeyNotFoundException
            or InvalidOperationException
            or DbUpdateException
            or SqlException
            or RetryLimitExceededException;

    public static string Describe(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return exception switch
        {
            // DbUpdateException chỉ nói chung chung, lý do thật (vi phạm CHECK, FK...) nằm ở InnerException
            DbUpdateException { InnerException: { } inner } => $"Database từ chối thay đổi: {inner.Message}",

            // Bỏ phần "(Parameter 'x')" mà .NET tự thêm vào thông báo, người dùng không cần thấy
            ArgumentException { ParamName: { } param } argument =>
                argument.Message.Replace($" (Parameter '{param}')", string.Empty, StringComparison.Ordinal),

            _ => exception.Message,
        };
    }

    public static async Task RunAsync(ConsoleIO io, Func<Task> action)
    {
        ArgumentNullException.ThrowIfNull(io);
        ArgumentNullException.ThrowIfNull(action);

        try
        {
            await action();
        }
        catch (Exception ex) when (IsExpected(ex))
        {
            io.Error(Describe(ex));
        }
    }
}
