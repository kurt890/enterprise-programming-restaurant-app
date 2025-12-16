using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KurtBorgEnterpriseHome.Models
{
    public class MenuItem : IItemValidating
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        [Required]
        public int RestaurantId { get; set; }

        [Required]
        [StringLength(50)]
        public string Status { get; set; } = "Pending";

        [StringLength(500)]
        public string? ImagePath { get; set; }

        // Navigation property
        [ForeignKey("RestaurantId")]
        public virtual Restaurant? Restaurant { get; set; }

        public List<string> GetValidators()
        {
            // Restaurant owner can approve menu items
            if (Restaurant != null)
            {
                return new List<string> { Restaurant.OwnerEmailAddress };
            }
            return new List<string>();
        }

        public string GetCardPartial()
        {
            return "_MenuItemCard";
        }
    }
}

