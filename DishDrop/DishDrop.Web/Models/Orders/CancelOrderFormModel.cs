using System.ComponentModel.DataAnnotations;

namespace DishDrop.Web.Models.Orders
{
    public class CancelOrderFormModel
    {
        private string reason = "";

        [Range(1, int.MaxValue)]
        public int Id { get; set; }

        [Required(ErrorMessage = "Enter a cancellation reason.")]
        [StringLength(500, MinimumLength = 3, ErrorMessage = "Enter a cancellation reason between 3 and 500 characters.")]
        public string Reason
        {
            get => reason;
            set => reason = value?.Trim() ?? "";
        }

        [Required]
        public string RowVersion { get; set; } = "";
    }
}
