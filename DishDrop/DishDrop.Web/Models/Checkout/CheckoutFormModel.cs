using System.ComponentModel.DataAnnotations;

namespace DishDrop.Web.Models.Checkout
{
    public class CheckoutFormModel
    {
        [Required(ErrorMessage = "Choose a delivery address.")]
        [Range(0, int.MaxValue)]
        public int? AddressId { get; set; }

        public int DeliveryAreaId { get; set; }
        public string? StreetAddress { get; set; }
        public string? Entrance { get; set; }
        public string? Floor { get; set; }
        public string? Apartment { get; set; }
        public bool SaveAddress { get; set; }

        [Required(ErrorMessage = "Enter a contact phone number.")]
        [MaxLength(30)]
        public string Phone { get; set; } = "";

        [MaxLength(500)]
        public string? Note { get; set; }

        [Required]
        public string Quote { get; set; } = "";
    }
}
