using System.ComponentModel.DataAnnotations;
using DishDrop.Data;

namespace DishDrop.Web.Models.Restaurants
{
    public class RestaurantInformationFormModel
    {
        public int RestaurantId { get; set; }

        [Required]
        public string RowVersion { get; set; } = "";

        [Display(Name = "Снимка (URL, незадължително)")]
        [StringLength(DataConstants.Restaurant.ImagePathMaxLength, ErrorMessage = "Адресът на снимката може да е до 500 знака.")]
        public string? ImageUrl { get; set; }

        [Required(ErrorMessage = "Въведете име на ресторанта.")]
        [StringLength(DataConstants.Restaurant.NameMaxLength, MinimumLength = 2, ErrorMessage = "Името трябва да е от 2 до 100 знака.")]
        [Display(Name = "Име на ресторанта")]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "Въведете описание.")]
        [StringLength(DataConstants.Restaurant.DescriptionMaxLength, MinimumLength = 10, ErrorMessage = "Описанието трябва да е от 10 до 1000 знака.")]
        [Display(Name = "Описание")]
        public string Description { get; set; } = "";

        [Required(ErrorMessage = "Въведете адрес.")]
        [StringLength(DataConstants.Restaurant.AddressMaxLength, ErrorMessage = "Адресът може да е до 300 знака.")]
        [Display(Name = "Адрес")]
        public string Address { get; set; } = "";

        [Required(ErrorMessage = "Въведете телефон.")]
        [StringLength(DataConstants.Restaurant.PhoneNumberMaxLength, ErrorMessage = "Телефонът може да е до 30 знака заедно с разделителите.")]
        [RegularExpression(@"^\+?(?:[ -]*[0-9]){7,15}[ -]*$", ErrorMessage = "Въведете 7–15 цифри с незадължителен начален плюс, интервали и тирета.")]
        [Display(Name = "Телефон")]
        public string PhoneNumber { get; set; } = "";

        [Range(1, int.MaxValue, ErrorMessage = "Изберете район от списъка.")]
        [Display(Name = "Физически район")]
        public int DeliveryAreaId { get; set; }

        [Required(ErrorMessage = "Въведете такса за доставка.")]
        [Range(typeof(decimal), "0", "99.99", ErrorMessage = "Таксата трябва да е от 0 до 99.99 EUR.")]
        [Display(Name = "Такса за доставка (EUR)")]
        public decimal? DeliveryFee { get; set; }
    }
}
