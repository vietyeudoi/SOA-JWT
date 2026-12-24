using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace SOA.ReportService.Models
{
    public class ProductReport
    {
        [Key]
        public int Id { get; set; }

        public int OrderReportId { get; set; }

        [JsonIgnore]
        public OrderReport? OrderReport { get; set; }

        public int ProductId { get; set; }

        public int TotalSold { get; set; }

        public decimal Revenue { get; set; }

        public decimal Cost { get; set; }

        public decimal Profit { get; set; }
    }
}
