namespace ProductManagement.Cli;

/// <summary>Đầu vào đã hết (Ctrl+Z / Ctrl+D hoặc hết file khi chạy bằng pipe).</summary>
public sealed class InputEndedException : Exception
{
    public InputEndedException()
        : base("Đầu vào đã kết thúc.")
    {
    }

    public InputEndedException(string message)
        : base(message)
    {
    }

    public InputEndedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
