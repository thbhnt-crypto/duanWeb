using DuAnWeb.Data;
using DuAnWeb.Models.Dtos;
using DuAnWeb.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DuAnWeb.Services;

public class TableService(ApplicationDbContext db) : ITableService
{
    public async Task<IReadOnlyList<TableResponseDto>> GetAllTablesAsync()
        => await db.RestaurantTables.AsNoTracking().OrderBy(x => x.TableCode).Select(Map()).ToListAsync();

    public async Task<TableResponseDto?> GetTableByIdAsync(int tableId)
        => await db.RestaurantTables.AsNoTracking().Where(x => x.TableId == tableId).Select(Map()).SingleOrDefaultAsync();

    public async Task<TableResponseDto?> GetTableByQrTokenAsync(string qrToken)
    {
        if (!Guid.TryParse(qrToken, out var token))
        {
            return null;
        }

        return await db.RestaurantTables.AsNoTracking().Where(x => x.QrToken == token).Select(Map()).SingleOrDefaultAsync();
    }

    private static System.Linq.Expressions.Expression<Func<Models.Entities.RestaurantTable, TableResponseDto>> Map()
        => table => new TableResponseDto
        {
            TableId = table.TableId,
            TableCode = table.TableCode,
            TableName = table.TableName,
            Status = table.Status.ToString(),
            QrToken = table.QrToken.ToString()
        };
}
