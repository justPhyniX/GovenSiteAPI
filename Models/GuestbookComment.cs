using System.ComponentModel.DataAnnotations;

namespace GovenSiteAPI.Models;

public class GuestbookComment
{
    public int Id { get; set; }
    public string CreatedAt { get; set; } = string.Empty;
    public required string Name { get; set; }
    public required string Comment { get; set; }
}