using DishDrop.Data.Enums;

namespace DishDrop.Core.Services.Restaurants
{
    public sealed class ApplicationDetails : RestaurantApplicationData
    {
        public int Id { get; set; }

        public ApprovalStatus Status { get; set; }

        public string RowVersion { get; set; } = "";

        public string District { get; set; } = "";

        public string? RejectionReason { get; set; }

        public IReadOnlyList<ApplicationHistory> History { get; set; } = Array.Empty<ApplicationHistory>();
    }

    public sealed class ApplicationHistory
    {
        public ApprovalStatus Status { get; set; }

        public DateTime AtUtc { get; set; }

        public string Reason { get; set; } = "";
    }

    public sealed class ApplicationResult
    {
        public ApplicationResult(bool succeeded, string? error = null)
        {
            Succeeded = succeeded;
            Error = error;
        }

        public bool Succeeded { get; }

        public string? Error { get; }
    }

    public sealed class DistrictChoice
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";
    }
}
