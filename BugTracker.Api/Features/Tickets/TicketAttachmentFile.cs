using System.Xml;
using System.Xml.Linq;

namespace BugTracker.Api.Features.Tickets;

internal static class TicketAttachmentFile
{
    public const int MaxBytes = 5 * 1024 * 1024;
    private const string SvgContentType = "image/svg+xml";
    private static readonly byte[] PngSignature = [137, 80, 78, 71, 13, 10, 26, 10];
    private static readonly byte[] JpegSignature = [255, 216, 255];

    public static string? GetContentType(string name) => Path.GetExtension(name).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".svg" => SvgContentType,
        _ => null
    };

    public static bool MatchesContentType(string contentType, byte[] content) => contentType switch
    {
        "image/png" => content.AsSpan().StartsWith(PngSignature),
        "image/jpeg" => content.AsSpan().StartsWith(JpegSignature),
        SvgContentType => IsSvg(content),
        _ => false
    };

    private static bool IsSvg(byte[] content)
    {
        try
        {
            using var stream = new MemoryStream(content);
            using var reader = XmlReader.Create(stream, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null
            });
            return XDocument.Load(reader).Root?.Name == XName.Get("svg", "http://www.w3.org/2000/svg");
        }
        catch (XmlException)
        {
            return false;
        }
    }
}