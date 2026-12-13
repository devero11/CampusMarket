
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusMarket.Models
{
    public class OrderItem
    {

        public int Id { get; set; }

        public int OrderId { get; set; }
        public Order? Order { get; set; }

        public int? AdId { get; set; }
        public Ad? Ad { get; set; }


        [Required]
        public string SellerId { get; set; } = string.Empty;

        [Required]
        public string AdTitle { get; set; } = string.Empty;

        public int Quantity { get; set;}

        [Column (TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }

    }
}
