using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace SOA.ReportService.Models
{
    public class OrderReport
    {
        [Key]
        public int Id { get; set; }

        public int OrderId { get; set; }

        public decimal TotalRevenue { get; set; }

        public decimal TotalCost { get; set; }

        public decimal TotalProfit { get; set; }

        [JsonIgnore]
        public List<ProductReport> ProductReports { get; set; } = new();
    }
}
