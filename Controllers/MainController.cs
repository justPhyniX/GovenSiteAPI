using Microsoft.AspNetCore.Mvc;
using GovenSiteAPI.Models;
using GovenSiteAPI.Persistence;

namespace GovenSiteAPI.Controllers;

[ApiController]
[Route("api")]
public class MainController(DataCache dataCache, GuestbookCommentStore commentStore) : Controller
{
    private readonly DataCache _cache = dataCache;
    private readonly GuestbookCommentStore _commentStore = commentStore;

    [HttpGet(nameof(GetWeather))]
    public IActionResult GetWeather()
    {
        var response = _cache.Get<object>("weather");
        
        if (response is ErrorDto error)
            return StatusCode(error.StatusCode, new { error.ErrorMessage });
        
        return Ok(response);
    }

    [HttpGet(nameof(GetDiscography))]
    public IActionResult GetDiscography([FromQuery] string artist)
    {
        var response = _cache.Get<object>($"discography{artist}");

        if (response is ErrorDto error)
            return StatusCode(error.StatusCode, new { error.ErrorMessage });

        return Ok(response);
    }

    [HttpPost(nameof(PostComment))]
    public async Task<IActionResult> PostComment([FromBody] GuestbookCommentRequest comment)
    {
        try
        {
            await _commentStore.AddAsync(comment);
            return Ok(new { message = "Comment added successfully" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    [HttpGet(nameof(GetComments))]
    public async Task<IActionResult> GetComments()
    {
        try
        {
            var comments = await _commentStore.GetAllAsync();
            return Ok(comments);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }
}