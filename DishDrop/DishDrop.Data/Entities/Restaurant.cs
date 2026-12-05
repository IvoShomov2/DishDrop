using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using DishDrop.Data.Enums;
using static DishDrop.Data.DataConstants.Restaurant;

namespace DishDrop.Data.Entities
{
    [Table("Restaurant")]
    public class Restaurant
    {
        public int DeliveryAreaId { get; set; }

        [ForeignKey(nameof(DeliveryAreaId))]
        public DeliveryArea DeliveryArea { get; set; } = null!;

        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(DataConstants.Identity.UserIdMaxLength)]
        public string OwnerId { get; set; } = null!;

        [Required]
        [MaxLength(NameMaxLength)]
        public string Name { get; set; } = null!;

        [Required]
        [MaxLength(SlugMaxLength)]
        public string Slug { get; set; } = null!;

        [Required]
        [MaxLength(DescriptionMaxLength)]
        public string Description { get; set; } = null!;

        [Required]
        [MaxLength(AddressMaxLength)]
        public string Address { get; set; } = null!;

        [Required]
        [MaxLength(PhoneNumberMaxLength)]
        public string PhoneNumber { get; set; } = null!;

        [MaxLength(ImagePathMaxLength)]
        public string? ImagePath { get; set; }

        public ApprovalStatus ApprovalStatus { get; set; }

        public bool IsActive { get; set; } = true;

        public bool IsAcceptingOrders { get; set; }

        [Column(TypeName = DataConstants.Money.SqlType)]
        [Precision(DataConstants.Money.Precision, DataConstants.Money.Scale)]
        public decimal DeliveryFee { get; set; }

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        [Timestamp]
        public byte[] RowVersion { get; set; } = [];

        [ForeignKey(nameof(OwnerId))]
        public ApplicationUser Owner { get; set; } = null!;

        public ICollection<RestaurantWorkingPeriod> WorkingPeriods { get; set; } = new List<RestaurantWorkingPeriod>();

        public ICollection<RestaurantDeliveryArea> RestaurantDeliveryAreas { get; set; } = new List<RestaurantDeliveryArea>();

        public ICollection<RestaurantApprovalHistory> ApprovalHistory { get; set; } = new List<RestaurantApprovalHistory>();

        public ICollection<MenuCategory> Categories { get; set; } = new List<MenuCategory>();

        public ICollection<Cart> Carts { get; set; } = new List<Cart>();

        public ICollection<Order> Orders { get; set; } = new List<Order>();
    }
}
