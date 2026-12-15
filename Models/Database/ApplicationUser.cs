using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace LeafLine.Models.Database;

public class ApplicationUser: IdentityUser
{
    [Required]
    public String? Name { get; set; }
    
    public String? DisplayName { get; set; }
    
    [Required]
    public String? EmailID { get; set; }

    [Required]
    public String? FirstName { get; set; }

    [Required]
    public String? LastName { get; set; }

    //[Required, DataType(DataType.Password)]
    //public String? Password { get; set; } = String.Empty;
}

