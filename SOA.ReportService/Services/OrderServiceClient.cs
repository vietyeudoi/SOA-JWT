using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace SOA.ReportService.Services
{
    public class OrderItemDto
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = "";
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalPrice { get; set; }
    }

    public class OrderDto
    {
        public int Id { get; set; }
        public string CustomerName { get; set; } = "";
        public string CustomerEmail { get; set; } = "";
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public List<OrderItemDto> OrderItems { get; set; } = new();
    }

    public enum OrderLookupStatus
    {
        Found,
        NotFound,
        Unauthorized,
        Unavailable
    }

    public sealed record OrderLookupResult(
        OrderLookupStatus Status,
        OrderDto? Order,
        string? ErrorMessage);

    /// <summary>
    /// Client gọi Order Management Service (Bài thực hành 4) để lấy dữ liệu đơn hàng.
    /// </summary>
    public class OrderServiceClient
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<OrderServiceClient> _logger;

        public OrderServiceClient(HttpClient httpClient, ILogger<OrderServiceClient> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<OrderLookupResult> GetOrderAsync(
            int orderId,
            string? authorizationHeader,
            CancellationToken cancellationToken = default)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, $"orders/{orderId}");
                AddAuthorization(request, authorizationHeader);

                using var response = await _httpClient.SendAsync(request, cancellationToken);

                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    return new OrderLookupResult(
                        OrderLookupStatus.NotFound,
                        null,
                        $"Đơn hàng id = {orderId} không tồn tại trong dịch vụ quản lý đơn hàng");
                }

                if (response.StatusCode == HttpStatusCode.Unauthorized ||
                    response.StatusCode == HttpStatusCode.Forbidden)
                {
                    return new OrderLookupResult(
                        OrderLookupStatus.Unauthorized,
                        null,
                        "Không được phép truy cập dịch vụ quản lý đơn hàng (JWT không hợp lệ hoặc chưa được cung cấp)");
                }

                if (!response.IsSuccessStatusCode)
                {
                    return new OrderLookupResult(
                        OrderLookupStatus.Unavailable,
                        null,
                        $"Dịch vụ quản lý đơn hàng trả về lỗi {(int)response.StatusCode}");
                }

                var order = await response.Content.ReadFromJsonAsync<OrderDto>(cancellationToken);
                if (order == null)
                {
                    return new OrderLookupResult(
                        OrderLookupStatus.Unavailable,
                        null,
                        "Không đọc được dữ liệu đơn hàng từ dịch vụ quản lý đơn hàng");
                }

                return new OrderLookupResult(OrderLookupStatus.Found, order, null);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
            {
                _logger.LogError(ex, "Không thể gọi dịch vụ quản lý đơn hàng để lấy đơn hàng id = {OrderId}", orderId);
                return new OrderLookupResult(
                    OrderLookupStatus.Unavailable,
                    null,
                    "Không thể kết nối tới dịch vụ quản lý đơn hàng");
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
