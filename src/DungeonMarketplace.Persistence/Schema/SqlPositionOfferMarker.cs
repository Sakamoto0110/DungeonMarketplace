namespace DungeonMarketplace.Persistence;

public sealed class SqlPositionOfferMarker
{
    public string FeatureKey { get; set; } = "";
    public int Version { get; set; }
    public string DdlHash { get; set; } = "";
    public string AppliedUtc { get; set; } = "";
}
