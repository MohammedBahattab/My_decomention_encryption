using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace My_decomention.Models
{
    public class Document
    {
        [Key]
        public int Id { get; set; }

        public string? UserId { get; set; }

        [Required]
        public string? Title { get; set; }

        [Required]
        public string? Type { get; set; } 

        public string? FrontImage { get; set; }

        public string? BackImage { get; set; }

        public DateTime? ExpiryDate { get; set; }

        public DateTime? CreatedAt { get; set; } = DateTime.Now;

       
        [ForeignKey("UserId")]
        public virtual User_App? User { get; set; }
    }
}
