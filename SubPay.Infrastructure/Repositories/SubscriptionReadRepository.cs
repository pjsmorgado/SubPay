using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SubPay.Core.Common;
using SubPay.Core.Features.Subscriptions;
using SubPay.Core.Interfaces;

namespace SubPay.Infrastructure.Repositories;

public class SubscriptionReadRepository : ISubscriptionReadRepository
{
    private readonly string _connectionString;

    public SubscriptionReadRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("A ConnectionString 'DefaultConnection' não foi configurada.");
    }
    public async Task<PagedResult<SubscriptionSummaryDto>> GetAllAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);

        var skip = (pageNumber - 1) * pageSize;

        const string sql = """
            -- Query 1: Contar o total
            SELECT COUNT(1) FROM Subscriptions;

            -- Query 2: Buscar o lote paginado
            SELECT Id, CustomerName, PlanType, Status, Amount, Currency, EndDate
            FROM Subscriptions
            ORDER BY CreatedAt DESC
            OFFSET @Skip ROWS FETCH NEXT @Take ROWS ONLY;
            """;

        await using var multi = await connection.QueryMultipleAsync(sql, new { Skip = skip, Take = pageSize });

        var totalCount = await multi.ReadSingleAsync<int>();

        var items = (await multi.ReadAsync<SubscriptionSummaryDto>()).ToList();

        return new PagedResult<SubscriptionSummaryDto>(items, pageNumber, pageSize, totalCount);
    }

    public async Task<SubscriptionSummaryDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {

        await using var connection = new SqlConnection(_connectionString);

        const string sql = """
            SELECT Id, CustomerName, PlanType, Status, Amount, Currency, EndDate
            FROM Subscriptions
            WHERE Id = @Id
            """;

        return await connection.QueryFirstOrDefaultAsync<SubscriptionSummaryDto>(sql, new { Id = id });
    }

    public async Task<SubscriptionMetricsDto> GetMetricsAsync(CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);

        const string sql = """
            SELECT 
                COUNT(CASE WHEN Status = 1 THEN 1 END) AS ActiveCount,
                COUNT(CASE WHEN Status = 3 THEN 1 END) AS CancelledCount,
                ISNULL(SUM(CASE WHEN Status = 1 THEN Amount ELSE 0 END), 0) AS TotalActiveRevenue
            FROM Subscriptions;
            """;

        return await connection.QuerySingleAsync<SubscriptionMetricsDto>(sql);
        //const string sql = """
        //    --Query 1: Subs Ativas
        //    SELECT COUNT(*) FROM Subscriptions WHERE Status = 1;

        //    --Query 1: Subs Canceladas
        //    SELECT COUNT(*) FROM Subscriptions WHERE Status = 3;

        //    --Query 1: Subs Ativas
        //    SELECT ISNULL(SUM(AMOUNT), 0) FROM Subscriptions WHERE Status = 1;
        //    """;

        //await using var multi = await connection.QueryMultipleAsync(sql);

        //var activeCount = await multi.ReadSingleAsync<int>();
        //var cancelledCount = await multi.ReadSingleAsync<int>();
        //var totalActiveRevenue = await multi.ReadSingleAsync<decimal>();

        //return new SubscriptionMetricsDto(activeCount, cancelledCount, totalActiveRevenue);
    }
}
