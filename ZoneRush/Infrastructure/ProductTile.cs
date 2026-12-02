using ZoneRush.Data;

namespace ZoneRush.Infrastructure;

/// <summary>View model of the product card partial (_ProductTile).</summary>
public record ProductTile(Row P, bool IsFavorite, string ReturnUrl, bool CanAdd = true, bool WithNote = false);
