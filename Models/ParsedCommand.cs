// ParsedCommand.cs placeholder
namespace ShopBot.Models;

public class ParsedCommand
{
    public CommandType Type       { get; set; }
    public string      Product    { get; set; } = string.Empty;
    public string?     Platform   { get; set; }      // null = auto-select
    public string?     RawInput   { get; set; }
    public Dictionary<string, string> Extra { get; set; } = new();
}

public enum CommandType
{
    Unknown,
    Buy,
    Search,
    OpenWebsite,
    Quit
}

public class TaskResult
{
    public bool   Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Url    { get; set; }
}