using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using static DishDrop.Data.DataConstants.OrderItem;

namespace DishDrop.Data.Entities
{
    [Table("OrderItem")]
    public class OrderItem
    {
        public int DishId { get; set; }

        [ForeignKey(nameof(DishId))]
        public Dish Dish { get; set; } = null!;

        [Key]
        public int Id { get; set; }

        public int OrderId { get; set; }

        [Required]
        [MaxLength(DishNameMaxLength)]
        public string DishName { get; set; } = null!;

        [Column(TypeName = DataConstants.Money.SqlType)]
        [Precision(DataConstants.Money.Precision, DataConstants.Money.Scale)]
        public decimal UnitPrice { get; set; }

        public int Quantity { get; set; }

        [Column(TypeName = DataConstants.Money.SqlType)]
        [Precision(DataConstants.Money.Precision, DataConstants.Money.Scale)]
        public decimal LineTotal { get; set; }

        [ForeignKey(nameof(OrderId))]
        public Order Order { get; set; } = null!;

    }
}
