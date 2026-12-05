using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using static DishDrop.Data.DataConstants.DeliveryAssignmentHistory;
using static DishDrop.Data.DataConstants.Identity;

namespace DishDrop.Data.Entities
{
    [Table("DeliveryAssignmentHistory")]
    public class DeliveryAssignmentHistory
    {
        [MaxLength(UserIdMaxLength)]
        public string? AssignedByUserId { get; set; }

        [MaxLength(UserIdMaxLength)]
        public string? ReleasedByUserId { get; set; }

        [ForeignKey(nameof(AssignedByUserId))]
        public ApplicationUser? AssignedByUser { get; set; }

        [ForeignKey(nameof(ReleasedByUserId))]
        public ApplicationUser? ReleasedByUser { get; set; }

        [Key]
        public int Id { get; set; }

        public int DeliveryId { get; set; }

        [Required]
        [MaxLength(UserIdMaxLength)]
        public string CourierId { get; set; } = null!;

        public DateTime AssignedAtUtc { get; set; }

        public DateTime? ReleasedAtUtc { get; set; }

        [MaxLength(ReleaseReasonMaxLength)]
        public string? ReleaseReason { get; set; }

        [ForeignKey(nameof(DeliveryId))]
        public Delivery Delivery { get; set; } = null!;

        [ForeignKey(nameof(CourierId))]
        public CourierProfile Courier { get; set; } = null!;
    }
}
