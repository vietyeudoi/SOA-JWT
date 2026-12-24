using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SOA.ReportService.Data;
using SOA.ReportService.Models;
using SOA.ReportService.Services;

namespace SOA.ReportService.Controllers
{
    [ApiController]
    [Route("reports")]
    [Authorize]
    public class ReportsController : ControllerBase
    {
        private readonly ReportDbContext _context;
        private readonly OrderServiceClient _orderService;
        private readonly ProductServiceClient _productService;
        private readonly IConfiguration _configuration;

        public ReportsController(
            ReportDbContext context,
            OrderServiceClient orderService,
            ProductServiceClient productService,
            IConfiguration configuration)
        {
            _context = context;
            _orderService = orderService;
            _productService = productService;
            _configuration = configuration;
        }

        // GET /reports/products - Lấy danh sách tất cả báo cáo theo sản phẩm
        [HttpGet("products")]
        public async Task<IActionResult> GetAllProductReports()
        {
            var reports = await _context.ProductReports
                .OrderBy(r => r.Id)
                .ToListAsync();

            return Ok(reports);
        }

        // GET /reports/products/{id} - Lấy chi tiết báo cáo của một sản phẩm
        [HttpGet("products/{id:int}")]
        public async Task<IActionResult> GetProductReportById(int id)
        {
            var report = await _context.ProductReports.FindAsync(id);
            if (report == null)
                return NotFound(new { message = $"Không tìm thấy báo cáo sản phẩm với id = {id}" });

            return Ok(report);
        }

        // GET /reports/orders - Lấy danh sách tất cả báo cáo theo đơn hàng
        [HttpGet("orders")]
        public async Task<IActionResult> GetAllOrderReports()
        {
            var reports = await _context.OrderReports
                .OrderBy(r => r.Id)
                .ToListAsync();

            return Ok(reports);
        }

        // GET /reports/orders/{id} - Lấy chi tiết báo cáo của một đơn hàng
        [HttpGet("orders/{id:int}")]
        public async Task<IActionResult> GetOrderReportById(int id)
        {
            var report = await _context.OrderReports.FindAsync(id);
            if (report == null)
                return NotFound(new { message = $"Không tìm thấy báo cáo đơn hàng với id = {id}" });

            return Ok(report);
        }

        // POST /reports/orders - Tạo báo cáo đơn hàng dựa trên dữ liệu từ Order service
        [HttpPost("orders")]
        public async Task<IActionResult> CreateOrderReport([FromBody] CreateOrderReportRequest request)
        {
            if (request.ItemCosts != null &&
                request.ItemCosts.Any(i => (i.CostPrice ?? 0) < 0 || (i.Cost ?? 0) < 0))
                return BadRequest(new { message = "Giá vốn (costPrice/cost) không được âm" });

            var authorization = Request.Headers.Authorization.ToString();
            var lookup = await _orderService.GetOrderAsync(
                request.OrderId,
                authorization,
                HttpContext.RequestAborted);

            if (lookup.Status != OrderLookupStatus.Found || lookup.Order == null)
                return OrderLookupError(lookup);

            var order = lookup.Order;

            var costByProduct = new Dictionary<int, decimal>();
            if (request.ItemCosts != null)
            {
                foreach (var itemCost in request.ItemCosts)
                {
                    var costPrice = itemCost.CostPrice ?? itemCost.Cost;
                    if (costPrice.HasValue)
                        costByProduct[itemCost.ProductId] = costPrice.Value;
                }
            }

            var defaultCostRatio = _configuration.GetValue<decimal?>("Reporting:DefaultCostRatio") ?? 0.7m;
            var totalRevenue = 0m;
            var totalCost = 0m;

            if (order.OrderItems.Count > 0)
            {
                foreach (var item in order.OrderItems)
                {
                    var revenue = item.TotalPrice != 0
                        ? item.TotalPrice
                        : item.UnitPrice * item.Quantity;

                    totalRevenue += revenue;

                    if (costByProduct.TryGetValue(item.ProductId, out var costPrice))
                        totalCost += costPrice * item.Quantity;
                    else
                        totalCost += revenue * defaultCostRatio;
                }
            }
            else
            {
                totalRevenue = order.TotalAmount;
                totalCost = totalRevenue * defaultCostRatio;
            }

            totalRevenue = RoundMoney(totalRevenue);
            totalCost = RoundMoney(totalCost);
            var totalProfit = RoundMoney(totalRevenue - totalCost);

            var report = new OrderReport
            {
                OrderId = order.Id,
                TotalRevenue = totalRevenue,
                TotalCost = totalCost,
                TotalProfit = totalProfit
            };

            _context.OrderReports.Add(report);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetOrderReportById), new { id = report.Id }, report);
        }

        // POST /reports/products - Tạo báo cáo sản phẩm từ dữ liệu Product service + Order service
        [HttpPost("products")]
        public async Task<IActionResult> CreateProductReport([FromBody] CreateProductReportRequest request)
        {
            if ((request.CostPrice.HasValue && request.CostPrice.Value < 0) ||
                (request.Cost.HasValue && request.Cost.Value < 0))
                return BadRequest(new { message = "Giá vốn (costPrice/cost) không được âm" });

            var explicitCostPrice = request.CostPrice ?? request.Cost;

            var orderReport = await _context.OrderReports.FindAsync(request.OrderReportId);
            if (orderReport == null)
                return NotFound(new { message = $"Không tìm thấy báo cáo đơn hàng với id = {request.OrderReportId}" });

            var authorization = Request.Headers.Authorization.ToString();

            // Kiểm tra sản phẩm tồn tại ở Product service
            var productLookup = await _productService.GetProductAsync(
                request.ProductId,
                authorization,
                HttpContext.RequestAborted);

            if (productLookup.Status != ProductLookupStatus.Found || productLookup.Product == null)
                return ProductLookupError(productLookup);

            // Lấy dữ liệu đơn hàng liên kết từ Order service
            var orderLookup = await _orderService.GetOrderAsync(
                orderReport.OrderId,
                authorization,
                HttpContext.RequestAborted);

            if (orderLookup.Status != OrderLookupStatus.Found || orderLookup.Order == null)
                return OrderLookupError(orderLookup);

            var order = orderLookup.Order;
            var items = order.OrderItems
                .Where(i => i.ProductId == request.ProductId)
                .ToList();

            if (items.Count == 0)
            {
                return BadRequest(new
                {
                    message = $"Đơn hàng id = {order.Id} không có sản phẩm id = {request.ProductId}"
                });
            }

            var totalSold = items.Sum(i => i.Quantity);
            var revenue = RoundMoney(items.Sum(i =>
                i.TotalPrice != 0 ? i.TotalPrice : i.UnitPrice * i.Quantity));

            decimal cost;
            if (explicitCostPrice.HasValue)
            {
                // Nếu có giá vốn đầu vào: cost = costPrice * total_sold
                cost = RoundMoney(explicitCostPrice.Value * totalSold);
            }
            else if (orderReport.TotalRevenue > 0)
            {
                // Nếu không có giá vốn: phân bổ chi phí của báo cáo đơn hàng theo tỷ trọng doanh thu
                cost = RoundMoney(orderReport.TotalCost * (revenue / orderReport.TotalRevenue));
            }
            else
            {
                var defaultCostRatio = _configuration.GetValue<decimal?>("Reporting:DefaultCostRatio") ?? 0.7m;
                cost = RoundMoney(revenue * defaultCostRatio);
            }

            var profit = RoundMoney(revenue - cost);

            var report = new ProductReport
            {
                OrderReportId = orderReport.Id,
                ProductId = request.ProductId,
                TotalSold = totalSold,
                Revenue = revenue,
                Cost = cost,
                Profit = profit
            };

            _context.ProductReports.Add(report);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetProductReportById), new { id = report.Id }, report);
        }

        // DELETE /reports/products/{id} - Xóa báo cáo sản phẩm
        [HttpDelete("products/{id:int}")]
        public async Task<IActionResult> DeleteProductReport(int id)
        {
            var report = await _context.ProductReports.FindAsync(id);
            if (report == null)
                return NotFound(new { message = $"Không tìm thấy báo cáo sản phẩm với id = {id}" });

            _context.ProductReports.Remove(report);
            await _context.SaveChangesAsync();

            return Ok(new { message = $"Đã xóa báo cáo sản phẩm id = {id} thành công" });
        }

        // DELETE /reports/orders/{id} - Xóa báo cáo đơn hàng (cascade product_reports)
        [HttpDelete("orders/{id:int}")]
        public async Task<IActionResult> DeleteOrderReport(int id)
        {
            var report = await _context.OrderReports
                .Include(r => r.ProductReports)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (report == null)
                return NotFound(new { message = $"Không tìm thấy báo cáo đơn hàng với id = {id}" });

            _context.OrderReports.Remove(report);
            await _context.SaveChangesAsync();

            return Ok(new { message = $"Đã xóa báo cáo đơn hàng id = {id} thành công" });
        }

        private IActionResult OrderLookupError(OrderLookupResult lookup)
        {
            return lookup.Status switch
            {
                OrderLookupStatus.NotFound => NotFound(new { message = lookup.ErrorMessage }),
                OrderLookupStatus.Unauthorized => StatusCode(
                    StatusCodes.Status502BadGateway,
                    new { message = lookup.ErrorMessage }),
                _ => StatusCode(
                    StatusCodes.Status503ServiceUnavailable,
                    new { message = lookup.ErrorMessage })
            };
        }

        private IActionResult ProductLookupError(ProductLookupResult lookup)
        {
            return lookup.Status switch
            {
                ProductLookupStatus.NotFound => NotFound(new { message = lookup.ErrorMessage }),
                ProductLookupStatus.Unauthorized => StatusCode(
                    StatusCodes.Status502BadGateway,
                    new { message = lookup.ErrorMessage }),
                _ => StatusCode(
                    StatusCodes.Status503ServiceUnavailable,
                    new { message = lookup.ErrorMessage })
            };
        }

        private static decimal RoundMoney(decimal value)
        {
            return Math.Round(value, 2, MidpointRounding.AwayFromZero);
        }
    }

    public class CreateOrderReportRequest
    {
        [Range(1, int.MaxValue, ErrorMessage = "order_id phải lớn hơn 0")]
        public int OrderId { get; set; }

        // Tùy chọn: giá vốn theo từng sản phẩm. Nếu không truyền sẽ dùng Reporting:DefaultCostRatio
        public List<ItemCostRequest>? ItemCosts { get; set; }
    }

    public class ItemCostRequest
    {
        [Range(1, int.MaxValue, ErrorMessage = "product_id phải lớn hơn 0")]
        public int ProductId { get; set; }

        public decimal? CostPrice { get; set; }

        // Alias theo mô tả Bài thực hành 6: { product_id, cost }
        public decimal? Cost { get; set; }
    }

    public class CreateProductReportRequest
    {
        [Range(1, int.MaxValue, ErrorMessage = "order_report_id phải lớn hơn 0")]
        public int OrderReportId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "product_id phải lớn hơn 0")]
        public int ProductId { get; set; }

        // Tùy chọn: giá vốn 1 đơn vị sản phẩm. Nếu không truyền sẽ phân bổ theo báo cáo đơn hàng
        public decimal? CostPrice { get; set; }

        // Alias theo mô tả Bài thực hành 6: { product_id, cost }
        public decimal? Cost { get; set; }
    }
}
