namespace DishDrop.Core.DTOs.Accounts
{
    public class CustomerAddressDto
    {
        public int Id { get; set; }

        public string DistrictName { get; set; } = "";

        public bool IsDistrictActive { get; set; }

        public int DeliveryAreaId { get; set; }

        public string StreetAddress { get; set; } = "";

        public string? Entrance { get; set; }

        public string? Floor { get; set; }

        public string? Apartment { get; set; }

        public string? DeliveryInstructions { get; set; }
    }
}
