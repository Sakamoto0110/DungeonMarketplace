namespace DungeonMarketplace.Persistence;

public sealed class SlotOfferRow
{
    public string SlotId { get; set; } = "";
    public string ProductId { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public decimal Revision { get; set; }
}

public sealed class CurrentFreshFeatureRow
{
    public string FeatureKey { get; set; } = "";
    public int Version { get; set; }
    public string DdlHash { get; set; } = "";
    public string RemoteDigest { get; set; } = "";
    public string BindingHash { get; set; } = "";
    public string AppliedUtc { get; set; } = "";
}
