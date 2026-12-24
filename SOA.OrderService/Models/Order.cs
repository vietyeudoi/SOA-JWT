using System.ComponentModel.DataAnnotations;

namespace SOA.OrderService.Models
{
    public class Order
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(255)]
        public string CustomerName { get; set; } = "";

        [Required]
        [MaxLength(255)]
        [EmailAddress]
        public string CustomerEmail { get; set; } = "";

        public decimal TotalAmount { get; set; }

        [Required]
        [MaxLength(50)]
        public string Status { get; set; } = "pending";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public List<OrderItem> OrderItems { get; set; } = new();
    }
}
