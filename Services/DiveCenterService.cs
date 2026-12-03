using Dapper;
using DiveMarketplace.Data;
using DiveMarketplace.Models;
using DiveMarketplace.ViewModels;

namespace DiveMarketplace.Services;

public class DiveCenterService
{
    private readonly SqlConnectionFactory _connectionFactory;

    public DiveCenterService(SqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<DiveCenter?> GetByIdAsync(int id)
    {
        const string sql = """
            SELECT
                Id,
                Name,
                Description,
                Country,
                City,
                Address,
                MapLocation,
                Phone,
                Email,
                Website,
                LogoUrl,
                IsActive,
                CreatedAt,
                (SELECT TOP(1) p.ImageUrl FROM Photos p WHERE p.DiveCenterId=DiveCenters.Id AND p.ImageData IS NOT NULL ORDER BY p.IsCover DESC,p.Id) CoverPhotoUrl
            FROM DiveCenters
            WHERE Id = @Id AND IsActive = 1
            """;

        using var connection = _connectionFactory.CreateConnection();

        return await connection.QuerySingleOrDefaultAsync<DiveCenter>(sql, new { Id = id });
    }

    public async Task<IEnumerable<DiveCenter>> GetAllAsync(int limit = 100)
    {
        const string sql = """
            SELECT TOP (@Limit)
                Id,
                Name,
                Description,
                Country,
                City,
                Address,
                MapLocation,
                Phone,
                Email,
                Website,
                LogoUrl,
                IsActive,
                CreatedAt,
                (SELECT TOP(1) p.ImageUrl FROM Photos p WHERE p.DiveCenterId=DiveCenters.Id AND p.ImageData IS NOT NULL ORDER BY p.IsCover DESC,p.Id) CoverPhotoUrl
            FROM DiveCenters
            WHERE IsActive = 1
            ORDER BY Name
            """;

        using var connection = _connectionFactory.CreateConnection();

        return await connection.QueryAsync<DiveCenter>(sql, new { Limit = Math.Clamp(limit, 1, 100) });
    }

    public async Task<DiveCenterIndexViewModel> GetPageAsync(int page, int pageSize = 12)
    {
        page = Math.Clamp(page, 1, 10000);
        pageSize = Math.Clamp(pageSize, 1, 100);
        const string sql = """
            SELECT COUNT(*) FROM dbo.DiveCenters WHERE IsActive=1;
            SELECT Id,Name,Description,Country,City,Address,MapLocation,Phone,Email,Website,LogoUrl,IsActive,CreatedAt,
                (SELECT TOP(1) p.ImageUrl FROM dbo.Photos p WHERE p.DiveCenterId=d.Id AND p.ImageData IS NOT NULL ORDER BY p.IsCover DESC,p.Id) CoverPhotoUrl
            FROM dbo.DiveCenters d WHERE IsActive=1 ORDER BY Name,Id
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;
        using var connection = _connectionFactory.CreateConnection();
        using var result = await connection.QueryMultipleAsync(sql, new { Offset = (page - 1) * pageSize, PageSize = pageSize });
        var count = await result.ReadSingleAsync<int>();
        return new DiveCenterIndexViewModel
        {
            Centers = (await result.ReadAsync<DiveCenter>()).ToList(),
            Page = page,
            TotalCount = count,
            TotalPages = Math.Max(1, (int)Math.Ceiling(count / (double)pageSize))
        };
    }
}
