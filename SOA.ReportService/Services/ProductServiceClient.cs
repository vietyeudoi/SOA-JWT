using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace SOA.ReportService.Services
{
    public class ProductDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
    }

    public enum ProductLookupStatus
    {
        Found,
        NotFound,
        Unauthorized,
        Unavailable
    }

    public sealed record ProductLookupResult(
        ProductLookupStatus Status,
        ProductDto? Product,
        string? ErrorMessage);

    /// <summary>
    /// Client gọi Product Management Service (Bài thực hành 3) để lấy dữ liệu sản phẩm.
    /// </summary>
    public class ProductServiceClient
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<ProductServiceClient> _logger;

        public ProductServiceClient(HttpClient httpClient, ILogger<ProductServiceClient> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<ProductLookupResult> GetProductAsync(
            int productId,
            string? authorizationHeader,
            CancellationToken cancellationToken = default)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, $"products/{productId}");
                AddAuthorization(request, authorizationHeader);

                using var response = await _httpClient.SendAsync(request, cancellationToken);

                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    return new ProductLookupResult(
                        ProductLookupStatus.NotFound,
                        null,
                        $"Sản phẩm id = {productId} không tồn tại trong dịch vụ quản lý sản phẩm");
                }

                if (response.StatusCode == HttpStatusCode.Unauthorized ||
                    response.StatusCode == HttpStatusCode.Forbidden)
                {
                    return new ProductLookupResult(
                        ProductLookupStatus.Unauthorized,
                        null,
                        "Không được phép truy cập dịch vụ quản lý sản phẩm (JWT không hợp lệ hoặc chưa được cung cấp)");
                }

                if (!response.IsSuccessStatusCode)
                {
                    return new ProductLookupResult(
                        ProductLookupStatus.Unavailable,
                        null,
                        $"Dịch vụ quản lý sản phẩm trả về lỗi {(int)response.StatusCode}");
                }

                var product = await response.Content.ReadFromJsonAsync<ProductDto>(cancellationToken);
                if (product == null)
                {
                    return new ProductLookupResult(
                        ProductLookupStatus.Unavailable,
                        null,
                        "Không đọc được dữ liệu sản phẩm từ dịch vụ quản lý sản phẩm");
                }

                return new ProductLookupResult(ProductLookupStatus.Found, product, null);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
            {
                _logger.LogError(ex, "Không thể gọi dịch vụ quản lý sản phẩm để lấy sản phẩm id = {ProductId}", productId);
                return new ProductLookupResult(
                    ProductLookupStatus.Unavailable,
                    null,
                    "Không thể kết nối tới dịch vụ quản lý sản phẩm");
            }
        }

        private static void AddAuthorization(HttpRequestMessage request, string? authorizationHeader)
        {
            if (!string.IsNullOrWhiteSpace(authorizationHeader) &&
                AuthenticationHeaderValue.TryParse(authorizationHeader, out var authHeader))
            {
                request.Headers.Authorization = authHeader;
            }
        }
    }
}
