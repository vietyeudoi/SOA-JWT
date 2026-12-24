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
    [Route("order_items")]
    [Authorize]
    public class OrderItemsController : ControllerBase
    {
        private readonly OrderDbContext _context;
        private readonly ProductServiceClient _productService;

        public OrderItemsController(OrderDbContext context, ProductServiceClient productService)
        {
            _context = context;
            _productService = productService;
        }

        // GET /order_items - Lấy danh sách tất cả mặt hàng trong đơn hàng
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var items = await _context.OrderItems
                .OrderBy(i => i.Id)
                .ToListAsync();

            return Ok(items);
        }

        // GET /order_items/{id} - Lấy thông tin chi tiết một mặt hàng
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var item = await _context.OrderItems.FindAsync(id);
            if (item == null)
                return NotFound(new { message = $"Không tìm thấy mặt hàng với id = {id}" });

            return Ok(item);
        }

        // POST /order_items - Tạo mặt hàng mới trong đơn hàng
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateOrderItemRequest request)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == request.OrderId);

            if (order == null)
                return NotFound(new { message = $"Không tìm thấy đơn hàng với id = {request.OrderId}" });

            var authorization = Request.Headers.Authorization.ToString();
            var lookup = await _productService.GetProductAsync(
                request.ProductId,
                authorization,
                HttpContext.RequestAborted);

            if (lookup.Status != ProductLookupStatus.Found || lookup.Product == null)
                return ProductLookupError(lookup);

            var product = lookup.Product;
            var existingQuantity = order.OrderItems
                .Where(i => i.ProductId == request.ProductId)
                .Sum(i => i.Quantity);
            var requestedQuantity = existingQuantity + request.Quantity;

            if (product.Quantity < requestedQuantity)
            {
                return BadRequest(new
                {
                    message = $"Sản phẩm '{product.Name}' (id = {product.Id}) không đủ tồn kho. " +
                              $"Tồn kho hiện tại: {product.Quantity}, yêu cầu: {requestedQuantity}"
                });
            }

            var item = new OrderItem
            {
                OrderId = order.Id,
                ProductId = product.Id,
                ProductName = product.Name,
                Quantity = request.Quantity,
                UnitPrice = product.Price,
                TotalPrice = product.Price * request.Quantity
            };

            order.OrderItems.Add(item);
            order.TotalAmount = order.OrderItems.Sum(i => i.TotalPrice);
            order.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = item.Id }, item);
        }

        // PUT /order_items/{id} - Cập nhật mặt hàng trong đơn hàng
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateOrderItemRequest request)
        {
            var item = await _context.OrderItems.FindAsync(id);
            if (item == null)
                return NotFound(new { message = $"Không tìm thấy mặt hàng với id = {id}" });

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == item.OrderId);

            if (order == null)
                return NotFound(new { message = $"Không tìm thấy đơn hàng với id = {item.OrderId}" });

            var authorization = Request.Headers.Authorization.ToString();
            var lookup = await _productService.GetProductAsync(
                item.ProductId,
                authorization,
                HttpContext.RequestAborted);

            if (lookup.Status != ProductLookupStatus.Found || lookup.Product == null)
                return ProductLookupError(lookup);

            var product = lookup.Product;
            var otherQuantity = order.OrderItems
                .Where(i => i.Id != item.Id && i.ProductId == item.ProductId)
                .Sum(i => i.Quantity);
            var requestedQuantity = otherQuantity + request.Quantity;

            if (product.Quantity < requestedQuantity)
            {
                return BadRequest(new
                {
                    message = $"Sản phẩm '{product.Name}' (id = {product.Id}) không đủ tồn kho. " +
                              $"Tồn kho hiện tại: {product.Quantity}, yêu cầu: {requestedQuantity}"
                });
            }

            item.Quantity = request.Quantity;
            item.TotalPrice = item.UnitPrice * item.Quantity;

            order.TotalAmount = order.OrderItems.Sum(i => i.TotalPrice);
            order.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(item);
        }

        // DELETE /order_items/{id} - Xóa một mặt hàng trong đơn hàng
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.OrderItems.FindAsync(id);
            if (item == null)
                return NotFound(new { message = $"Không tìm thấy mặt hàng với id = {id}" });

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == item.OrderId);

            if (order != null)
            {
                order.OrderItems.Remove(item);
                order.TotalAmount = order.OrderItems.Sum(i => i.TotalPrice);
                order.UpdatedAt = DateTime.UtcNow;
            }

            _context.OrderItems.Remove(item);
            await _context.SaveChangesAsync();

            return Ok(new { message = $"Đã xóa mặt hàng id = {id} khỏi đơn hàng thành công" });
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

    public class CreateOrderItemRequest
    {
        [Range(1, int.MaxValue, ErrorMessage = "order_id phải lớn hơn 0")]
        public int OrderId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "product_id phải lớn hơn 0")]
        public int ProductId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Số lượng sản phẩm phải lớn hơn 0")]
        public int Quantity { get; set; }
    }

    public class UpdateOrderItemRequest
    {
        [Range(1, int.MaxValue, ErrorMessage = "Số lượng sản phẩm phải lớn hơn 0")]
        public int Quantity { get; set; }
    }
}
