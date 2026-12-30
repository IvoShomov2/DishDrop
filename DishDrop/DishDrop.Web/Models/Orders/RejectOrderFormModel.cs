using System.ComponentModel.DataAnnotations;

namespace DishDrop.Web.Models.Orders
{
    public class RejectOrderFormModel
    {
        private string reason = "";

        [Required(ErrorMessage = "Enter a rejection reason.")]
        [StringLength(500, MinimumLength = 3, ErrorMessage = "Enter a rejection reason between 3 and 500 characters.")]
        public string Reason
        {
            get => reason;
            set => reason = value?.Trim() ?? "";
        }

        [Required]
        public string RowVersion { get; set; } = "";
    }
}
