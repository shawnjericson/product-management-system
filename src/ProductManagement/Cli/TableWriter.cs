using System.Text;

namespace ProductManagement.Cli;

/// <summary>Cột của bảng: tiêu đề và căn lề (số căn phải, chữ căn trái).</summary>
public sealed record Column(string Header, bool AlignRight = false);

/// <summary>Vẽ bảng dạng text với độ rộng cột tự tính theo nội dung.</summary>
public static class TableWriter
{
    public static void Write(ConsoleIO io, IReadOnlyList<Column> columns, IEnumerable<IReadOnlyList<string>> rows)
    {
        ArgumentNullException.ThrowIfNull(io);
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(rows);

        List<IReadOnlyList<string>> data = [.. rows];
        int[] widths = columns
            .Select((column, index) => Math.Max(column.Header.Length, data.Count == 0 ? 0 : data.Max(row => row[index].Length)))
            .ToArray();

        string border = "+" + string.Join("+", widths.Select(width => new string('-', width + 2))) + "+";

        io.WriteLine(border);
        io.WriteLine(Row(columns.Select(column => column.Header).ToList(), columns, widths));
        io.WriteLine(border);
        foreach (IReadOnlyList<string> row in data)
        {
            io.WriteLine(Row(row, columns, widths));
        }

        io.WriteLine(border);
        io.WriteLine($"({data.Count} dòng)");
    }

    private static string Row(IReadOnlyList<string> cells, IReadOnlyList<Column> columns, int[] widths)
    {
        var line = new StringBuilder("|");
        for (int i = 0; i < columns.Count; i++)
        {
            string cell = columns[i].AlignRight ? cells[i].PadLeft(widths[i]) : cells[i].PadRight(widths[i]);
            line.Append(' ').Append(cell).Append(" |");
        }

        return line.ToString();
    }
}
