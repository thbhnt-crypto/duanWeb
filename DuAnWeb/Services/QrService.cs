using DuAnWeb.Services.Interfaces;
using QRCoder;

namespace DuAnWeb.Services;

public class QrService : IQrService
{
    public string GenerateQrUrl(string baseUrl, string qrToken)
        => $"{baseUrl.TrimEnd('/')}/Customer?qrToken={Uri.EscapeDataString(qrToken)}&scan=true";

    public byte[] GeneratePng(string content)
        => PngByteQRCodeHelper.GetQRCode(content, QRCodeGenerator.ECCLevel.Q, 12);
}
