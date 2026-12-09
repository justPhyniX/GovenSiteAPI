using System.ComponentModel.DataAnnotations;

namespace GovenSiteAPI.Models;

public class GuestbookCommentRequest
{
    [Required, StringLength(50, ErrorMessage = "Name cannot exceed 50 characters")]
    public required string Name { get; set; }

    [Required, StringLength(500, ErrorMessage = "Comment cannot exceed 500 characters")]
    public required string Comment { get; set; }
}
