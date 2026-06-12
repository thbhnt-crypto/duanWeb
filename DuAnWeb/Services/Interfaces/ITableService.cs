using DuAnWeb.Models.Dtos;

namespace DuAnWeb.Services.Interfaces;

public interface ITableService
{
    Task<IReadOnlyList<TableResponseDto>> GetAllTablesAsync();
    Task<TableResponseDto?> GetTableByIdAsync(int tableId);
    Task<TableResponseDto?> GetTableByQrTokenAsync(string qrToken);
}
