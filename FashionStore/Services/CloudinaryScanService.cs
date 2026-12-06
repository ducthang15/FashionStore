
using Microsoft.EntityFrameworkCore.Metadata;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using System.Net.Http.Headers;
using FashionStore.Repository;
using System.Text.Json;
using System.Text;
using System.Data;

namespace FashionStore.Services;

public class CloudinaryAsset
{
    public string PublicId { get; set; } = "";
    public string Url { get; set; } = "";
    public string Format { get; set; } = "";
    public long Bytes { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsReferenced { get; set; }
    public bool NeedsReview { get; set; }
    public List<string> UsedIn { get; set; } = new();
    public bool FoundOnWeb { get; set; }
}

public class CloudinaryScanService
{
    private readonly fashionDbContext _db;
    private readonly IHttpClientFactory _httpFactory;
    private readonly IConfiguration _config;

    public CloudinaryScanService(
        fashionDbContext db,
        IHttpClientFactory httpFactory,
        IConfiguration config)
    {
        _db = db;
        _httpFactory = httpFactory;
        _config = config;
    }
    public async Task<List<CloudinaryAsset>> GetCloudinaryImagesAsync()
    {
        var cloudName = _config["Cloudinary:CloudName"];
        var apiKey = _config["Cloudinary:ApiKey"];
        var apiSecret = _config["Cloudinary:ApiSecret"];

        if (string.IsNullOrWhiteSpace(cloudName) ||
            string.IsNullOrWhiteSpace(apiKey) ||
            string.IsNullOrWhiteSpace(apiSecret))
        {
            throw new InvalidOperationException(
                "Thiếu cấu hình Cloudinary trong appsettings.json.");
        }

        var client = _httpFactory.CreateClient();
        var auth = Convert.ToBase64String(
            Encoding.UTF8.GetBytes($"{apiKey}:{apiSecret}"));

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Basic", auth);

        var assets = new List<CloudinaryAsset>();
        string? cursor = null;

        do
        {
            var url = $"https://api.cloudinary.com/v1_1/{cloudName}/resources/image/upload?max_results=500";

            if (!string.IsNullOrEmpty(cursor))
                url += $"&next_cursor={Uri.EscapeDataString(cursor)}";

            using var response = await client.GetAsync(url);
            response.EnsureSuccessStatusCode();

            using var json = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync());

            var root = json.RootElement;

            foreach (var item in root.GetProperty("resources").EnumerateArray())
            {
                assets.Add(new CloudinaryAsset
                {
                    PublicId = item.GetProperty("public_id").GetString() ?? "",
                    Url = item.GetProperty("secure_url").GetString() ?? "",
                    Format = item.TryGetProperty("format", out var format)
                        ? format.GetString() ?? "" : "",
                    Bytes = item.TryGetProperty("bytes", out var bytes)
                        ? bytes.GetInt64() : 0,
                    CreatedAt = item.TryGetProperty("created_at", out var date)
                        ? date.GetDateTime() : DateTime.MinValue
                });
            }

            cursor = root.TryGetProperty("next_cursor", out var next)
                ? next.GetString()
                : null;

        } while (!string.IsNullOrEmpty(cursor));

        return assets;
    }

    public async Task<Dictionary<string, List<string>>> GetDatabaseImageUsageAsync()
    {
        var usage = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        var connection = _db.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;

        if (shouldClose)
            await connection.OpenAsync();

        try
        {
            var scannedColumns = new HashSet<string>();

            foreach (var entity in _db.Model.GetEntityTypes())
            {
                // ĐÃ BỎ: if (entity.IsOwned()) continue;
                // Owned type tách bảng riêng cũng phải được quét.

                var table = entity.GetTableName();
                if (string.IsNullOrEmpty(table))
                    continue;

                var schema = entity.GetSchema();
                var store = StoreObjectIdentifier.Table(table, schema);
                var schemaName = schema ?? "dbo";

                foreach (var property in entity.GetProperties())
                {
                    if (property.ClrType != typeof(string))
                        continue;

                    var column = property.GetColumnName(store);
                    if (string.IsNullOrEmpty(column))
                        continue;

                    var tableKey = $"{schemaName}.{table}.{column}";
                    if (!scannedColumns.Add(tableKey))
                        continue;

                    var location = tableKey;

                    var sql = $@"
                    SELECT [{column}]
                    FROM [{schemaName}].[{table}]
                    WHERE [{column}] LIKE @pattern";

                    await using var command = connection.CreateCommand();
                    command.CommandText = sql;

                    var parameter = command.CreateParameter();
                    parameter.ParameterName = "@pattern";
                    parameter.Value = "%res.cloudinary.com%";
                    command.Parameters.Add(parameter);

                    await using var reader = await command.ExecuteReaderAsync();

                    while (await reader.ReadAsync())
                    {
                        if (reader.IsDBNull(0))
                            continue;

                        var text = reader.GetString(0);

                        foreach (Match match in Regex.Matches(
                            text,
                            @"https?://res\.cloudinary\.com/[^\s""'<>]+",
                            RegexOptions.IgnoreCase))
                        {
                            var publicId = ExtractPublicId(match.Value);
                            if (string.IsNullOrEmpty(publicId))
                                continue;

                            if (!usage.TryGetValue(publicId, out var locations))
                            {
                                locations = new List<string>();
                                usage[publicId] = locations;
                            }

                            if (!locations.Contains(location))
                                locations.Add(location);
                        }
                    }
                }
            }
        }
        finally
        {
            if (shouldClose)
                await connection.CloseAsync();
        }

        return usage;
    }

    private static string? ExtractPublicId(string imageUrl)
    {
        if (!Uri.TryCreate(imageUrl, UriKind.Absolute, out var uri))
            return null;

        var segments = uri.AbsolutePath
            .Split('/', StringSplitOptions.RemoveEmptyEntries);

        var uploadIndex = Array.IndexOf(segments, "upload");
        if (uploadIndex < 0 || uploadIndex + 1 >= segments.Length)
            return null;

        var startIndex = uploadIndex + 1;

        // Bỏ các đoạn transformation (c_fill,w_400) và version (v123456) phía trước public_id
        while (startIndex < segments.Length - 1 &&
               (IsTransformation(segments[startIndex]) ||
                Regex.IsMatch(segments[startIndex], @"^v\d+$")))
        {
            startIndex++;
        }

        var publicId = Uri.UnescapeDataString(
            string.Join("/", segments.Skip(startIndex)));

        publicId = Regex.Replace(
            publicId,
            @"\.(jpg|jpeg|png|webp|gif|avif|bmp)$",
            "",
            RegexOptions.IgnoreCase);

        return string.IsNullOrWhiteSpace(publicId) ? null : publicId;
    }

    private static bool IsTransformation(string segment) =>
        Regex.IsMatch(segment,
            @"^([a-z]{1,3}_(\d|auto|fill|fit|scale|thumb|crop|pad|limit)[a-z0-9.]*,?)+$",
            RegexOptions.IgnoreCase);

    public async Task<List<CloudinaryAsset>> ScanAsync()
    {
        var assets = await GetCloudinaryImagesAsync();
        var dbUsage = await GetDatabaseImageUsageAsync();
        var webIds = await GetWebImagePublicIdsAsync(GetPageUrls());

        foreach (var asset in assets)
        {
            asset.UsedIn = dbUsage.TryGetValue(asset.PublicId, out var locations)
                ? locations
                : new List<string>();

            asset.FoundOnWeb = webIds.Contains(asset.PublicId);

            asset.IsReferenced = asset.FoundOnWeb || asset.UsedIn.Count > 0;
            asset.NeedsReview = !asset.IsReferenced;
        }

        return assets;
    }

    private List<string> GetPageUrls()
    {
        var baseUrl = _config["Site:BaseUrl"]?.TrimEnd('/') ?? "";
        var pages = new List<string> { baseUrl + "/" };

        // Thêm trang sản phẩm. Thay tên DbSet và tên cột cho đúng với project của bạn, ví dụ:
        // var ids = _db.Products.Select(p => p.ProductId).ToList();
        // foreach (var id in ids)
        //     pages.Add($"{baseUrl}/San-pham/Detail/{id}");

        return pages;
    }

    public async Task<HashSet<string>> GetWebImagePublicIdsAsync(IEnumerable<string> pageUrls)
    {
        var client = _httpFactory.CreateClient();
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var url in pageUrls)
        {
            string html;
            try
            {
                html = await client.GetStringAsync(url);
            }
            catch
            {
                // Trang lỗi thì bỏ qua. Nên ghi log để biết trang nào không quét được.
                continue;
            }

            foreach (Match m in Regex.Matches(
                html,
                @"https?://res\.cloudinary\.com/[^\s""'<>\)]+",
                RegexOptions.IgnoreCase))
            {
                var id = ExtractPublicId(m.Value);
                if (!string.IsNullOrEmpty(id))
                    ids.Add(id);
            }
        }

        return ids;
    }
}
