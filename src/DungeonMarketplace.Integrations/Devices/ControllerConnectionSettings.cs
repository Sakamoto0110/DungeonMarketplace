using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using NekoLib.Devices.Core.Transport;

namespace DungeonMarketplace.Integrations;

public enum ControllerConnectionKind { Serial, Tcp, NamedPipe }

public sealed record ControllerConnection(string BoardId, ControllerConnectionKind Kind, string Address, int Port = 0)
{
    [JsonIgnore]
    public string Endpoint => Kind switch
    {
        ControllerConnectionKind.Serial => Address.Trim().ToUpperInvariant(),
        ControllerConnectionKind.Tcp => new UriBuilder("tcp", Address.Trim(), Port).Uri.GetLeftPart(UriPartial.Authority),
        ControllerConnectionKind.NamedPipe => @"\\.\pipe\" + Address.Trim(),
        _ => throw new ArgumentException("Unsupported controller transport.")
    };

    [JsonIgnore]
    public string? ValidationError => Kind switch
    {
        _ when BoardId is not ("PCB-A" or "PCB-B") => "BoardInvalid",
        _ when string.IsNullOrWhiteSpace(Address) => "AddressRequired",
        ControllerConnectionKind.Serial when !Regex.IsMatch(Address.Trim(), "^COM[1-9][0-9]*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant) => "SerialPortInvalid",
        ControllerConnectionKind.Tcp when Port is < 1 or > 65535 => "TcpPortInvalid",
        ControllerConnectionKind.Tcp when Uri.CheckHostName(Address.Trim()) == UriHostNameType.Unknown => "TcpHostInvalid",
        ControllerConnectionKind.NamedPipe when !Regex.IsMatch(Address.Trim(), @"^[\w.-]{1,128}$", RegexOptions.CultureInvariant) => "PipeNameInvalid",
        _ when !Enum.IsDefined(Kind) => "TransportInvalid",
        _ => null
    };

    public string JournalPath(string directory)
    {
        // Preserve the existing serial journal and retain separate journals for other endpoints.
        var prefix = BoardId == "PCB-A" ? "pcb-a" : "pcb-b";
        if (Kind == ControllerConnectionKind.Serial && Endpoint == (BoardId == "PCB-A" ? "COM6" : "COM3"))
            return Path.Combine(directory, prefix + "-journal.json");
        var digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Endpoint)))[..16];
        return Path.Combine(directory, prefix + "-" + digest + "-journal.json");
    }
}

public sealed record ControllerConnectionSettings(int Version, ControllerConnection Spring, ControllerConnection Locker)
{
    public const string FileName = "controller-connections.json";
    public static ControllerConnectionSettings Default => new(1,
        new("PCB-A", ControllerConnectionKind.Serial, "COM6"),
        new("PCB-B", ControllerConnectionKind.Serial, "COM3"));

    public void Validate()
    {
        if (Version != 1 || Spring is null || Locker is null || Spring.BoardId != "PCB-A" || Locker.BoardId != "PCB-B"
            || Spring.ValidationError is not null || Locker.ValidationError is not null
            || string.Equals(Spring.Endpoint, Locker.Endpoint, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Two distinct valid controller endpoints are required.");
    }

    public static async Task<ControllerConnectionSettings> LoadAsync(string directory, CancellationToken token = default)
    {
        var path = Path.Combine(directory, FileName);
        if (!File.Exists(path)) return Default;
        var settings = JsonSerializer.Deserialize<ControllerConnectionSettings>(await File.ReadAllTextAsync(path, token))
            ?? throw new InvalidDataException("Controller configuration is empty.");
        settings.Validate();
        return settings;
    }

    public async Task SaveAsync(string directory, CancellationToken token = default)
    {
        Validate();
        var path = Path.Combine(directory, FileName);
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }), token);
            token.ThrowIfCancellationRequested();
            File.Move(temporary, path, true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    public IReadOnlyList<SerialBoardConfiguration> Boards(string directory) => new[] { Spring, Locker }
        .Select(connection => new SerialBoardConfiguration(connection.BoardId, connection.Endpoint, connection.JournalPath(directory))).ToArray();

    public static bool IsEndpoint(string endpoint) => Regex.IsMatch(endpoint, "^COM[1-9][0-9]*$", RegexOptions.CultureInvariant)
        || Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) && uri.Scheme == "tcp" && uri.Port is >= 1 and <= 65535 && string.IsNullOrEmpty(uri.UserInfo)
        || endpoint.StartsWith(@"\\.\pipe\", StringComparison.Ordinal) && Regex.IsMatch(endpoint[9..], @"^[\w.-]{1,128}$", RegexOptions.CultureInvariant);

    public static ICommTransport CreateTransport(string endpoint) => endpoint.StartsWith("tcp://", StringComparison.OrdinalIgnoreCase)
        ? new TcpCommTransport(endpoint) { ConnectTimeout = 1200 }
        : endpoint.StartsWith(@"\\.\pipe\", StringComparison.Ordinal)
            ? new NamedPipeCommTransport(endpoint) { ConnectTimeout = 1200 }
            : new SerialCommTransport(endpoint);
}
