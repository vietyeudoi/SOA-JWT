using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SOA.OrderService.Data;
using SOA.OrderService.Models;
using SOA.OrderService.Services;

namespace SOA.OrderService.Controllers
{
    [ApiController]
    [Route("orders")]
    [Authorize]
    public class OrdersController : ControllerBase
    {
        private static readonly string[] AllowedStatuses = { "pending", "completed", "cancelled" };

        private readonly OrderDbContext _context;
        private readonly ProductServiceClient _productService;

        public OrdersController(OrderDbContext context, ProductServiceClient productService)
        {
            _context = context;
            _productService = productService;
        }

        // GET /orders - Lấy danh sách tất cả các đơn hàng
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var orders = await _context.Orders
                .Include(o => o.OrderItems)
                .OrderBy(o => o.Id)
                .ToListAsync();

            return Ok(orders);
        }

        // GET /orders/{id} - Lấy thông tin chi tiết một đơn hàng
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
                return NotFound(new { message = $"Không tìm thấy đơn hàng với id = {id}" });

            return Ok(order);
        }

        // POST /orders - Tạo đơn hàng mới (kiểm tra tồn kho qua dịch vụ sản phẩm)
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateOrderRequest request)
        {
            var authorization = Request.Headers.Authorization.ToString();
            var lineItems = request.Items ?? new List<CreateOrderLineRequest>();

            // Nhóm theo product_id để kiểm tra tổng số lượng yêu cầu của từng sản phẩm
            var products = new Dictionary<int, ProductDto>();

            foreach (var group in lineItems.GroupBy(i => i.ProductId))
            {
                var lookup = await _productService.GetProductAsync(
                    group.Key,
                    authorization,
                    HttpContext.RequestAborted);

                if (lookup.Status != ProductLookupStatus.Found || lookup.Product == null)
                    return ProductLookupError(lookup);

                var requestedQuantity = group.Sum(i => i.Quantity);
                if (lookup.Product.Quantity < requestedQuantity)
                {
                    return BadRequest(new
                    {
                        message = $"Sản phẩm '{lookup.Product.Name}' (id = {lookup.Product.Id}) không đủ tồn kho. " +
                                  $"Tồn kho hiện tại: {lookup.Product.Quantity}, yêu cầu: {requestedQuantity}"
                    });
                }

                products[group.Key] = lookup.Product;
            }

            var now = DateTime.UtcNow;

            var order = new Order
            {
                CustomerName = request.CustomerName.Trim(),
                CustomerEmail = request.CustomerEmail.Trim(),
                Status = "pending",
                CreatedAt = now,
                UpdatedAt = now,
                OrderItems = lineItems.Select(item =>
                {
                    var product = products[item.ProductId];

                    return new OrderItem
                    {
                        ProductId = product.Id,
                        ProductName = product.Name,
                        Quantity = item.Quantity,
                        UnitPrice = product.Price,
                        TotalPrice = product.Price * item.Quantity
                    };
                }).ToList()
            };

            order.TotalAmount = order.OrderItems.Sum(i => i.TotalPrice);

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
        }

        // PUT /orders/{id} - Cập nhật trạng thái đơn hàng
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateOrderStatusRequest request)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
                return NotFound(new { message = $"Không tìm thấy đơn hàng với id = {id}" });

            var status = request.Status.Trim().ToLowerInvariant();
            if (!AllowedStatuses.Contains(status))
            {
                return BadRequest(new
                {
                    message = "Trạng thái không hợp lệ. Chỉ chấp nhận: pending, completed, cancelled"
                });
            }

            order.Status = status;
            order.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(order);
        }

        // DELETE /orders/{id} - Xóa một đơn hàng (cascade order_items)
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
                return NotFound(new { message = $"Không tìm thấy đơn hàng với id = {id}" });

            _context.Orders.Remove(order);
            await _context.SaveChangesAsync();

            return Ok(new { message = $"Đã xóa đơn hàng id = {id} thành công" });
        }

        private IActionResult ProductLookupError(ProductLookupResult lookup)
        {
            return lookup.Status switch
            {
                ProductLookupStatus.NotFound => BadRequest(new { message = lookup.ErrorMessage }),
                ProductLookupStatus.Unauthorized => StatusCode(
                    StatusCodes.Status502BadGateway,
                    new { message = lookup.ErrorMessage }),
                _ => StatusCode(
                    StatusCodes.Status503ServiceUnavailable,
                    new { message = lookup.ErrorMessage })
            };
        }
    }

    public class CreateOrderRequest
    {
        [Required(ErrorMessage = "Tên khách hàng là bắt buộc")]
        [MaxLength(255)]
        public string CustomerName { get; set; } = "";

        [Required(ErrorMessage = "Email khách hàng là bắt buộc")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [MaxLength(255)]
        public string CustomerEmail { get; set; } = "";

        // items có thể rỗng: tạo đơn trước, sau đó thêm sản phẩm bằng POST /order_items
        public List<CreateOrderLineRequest> Items { get; set; } = new();
    }

    public class CreateOrderLineRequest
    {
        [Range(1, int.MaxValue, ErrorMessage = "product_id phải lớn hơn 0")]
        public int ProductId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Số lượng sản phẩm phải lớn hơn 0")]
        public int Quantity { get; set; }
    }

    public class UpdateOrderStatusRequest
    {
        [Required(ErrorMessage = "Trạng thái đơn hàng là bắt buộc")]
        public string Status { get; set; } = "";
    }
}
