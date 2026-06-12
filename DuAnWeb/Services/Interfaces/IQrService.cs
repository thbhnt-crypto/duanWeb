namespace DuAnWeb.Services.Interfaces;

public interface IQrService
{
    string GenerateQrUrl(string baseUrl, string qrToken);
    byte[] GeneratePng(string content);
}
