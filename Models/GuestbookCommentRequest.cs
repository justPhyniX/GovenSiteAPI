using System.ComponentModel.DataAnnotations;

namespace GovenSiteAPI.Models;

public class GuestbookCommentRequest
{
    [Required, StringLength(50, ErrorMessage = "Name cannot exceed 50 characters")]
    [RegularExpression(@"^[\p{L}\p{M}\p{N}\s.'_$-]+$",
        ErrorMessage = "Name contains unsupported characters")]
    public required string Name { get; set; }

    [Required, StringLength(500, ErrorMessage = "Comment cannot exceed 500 characters")]
    [RegularExpression(@"^[\p{L}\p{M}\p{N}\s.,!?;:()'_$-]+$",
        ErrorMessage = "Comment contains unsupported characters")]
    public required string Comment { get; set; }
}
