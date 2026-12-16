namespace DishDrop.Core.DTOs.Accounts
{
    public class CustomerAddressInputDto
    {
        public int DeliveryAreaId { get; set; }

        public string StreetAddress { get; set; } = "";

        public string? Entrance { get; set; }

        public string? Floor { get; set; }

        public string? Apartment { get; set; }

        public string? DeliveryInstructions { get; set; }
    }
}
