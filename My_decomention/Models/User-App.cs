using Microsoft.AspNetCore.Identity;

namespace My_decomention.Models
{
    public class User_App :IdentityUser
    {
        public string fullname {  get; set; }

        public virtual ICollection<Document> Documents { get; set; } = new HashSet<Document>();

    }
}
