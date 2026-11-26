using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace AlbumsWebApp.Models;

public sealed class DiscogsEvent
{
    public int Id { get; set; }

    [Range(1, int.MaxValue)]
    public int? DiscogsId {get; set;} = null;

    [Range(1, int.MaxValue)]
    public int? DiscogsEventId {get; set;} = null;

    public JsonDocument? DiscogsData {get; set;}

}