using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KurtBorgEnterpriseHome.Models
{
    public class Restaurant : IItemValidating
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(100)]
        public string OwnerEmailAddress { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Status { get; set; } = "Pending";

        [StringLength(500)]
        public string? ImagePath { get; set; }

        // Navigation property
        public virtual ICollection<MenuItem> MenuItems { get; set; } = new List<MenuItem>();

        public List<string> GetValidators()
        {
            // Site admin can approve restaurants - read from configuration
            return new List<string> { "admin@site.com" }; // This will be replaced from appsettings
        }

        public string GetCardPartial()
        {
            return "_RestaurantCard";
        }
    }
}

