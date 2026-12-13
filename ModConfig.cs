namespace LootBubble;

internal sealed class ModConfig
{
    public bool Enabled { get; set; } = true;
    public bool Mineables { get; set; } = true;
    public bool BreakableContainers { get; set; } = true;
    public bool Bushes { get; set; } = true;
    public bool CrabPots { get; set; } = true;
    public bool Crops { get; set; } = true;
    public bool DigSpots { get; set; } = true;
    public bool GarbageCans { get; set; } = true;
    public bool Panning { get; set; } = true;
    public bool SeedMaker { get; set; } = true;
    public bool Seeds { get; set; } = true;
    public bool SpawnedItems { get; set; } = true;
    public bool TillableTiles { get; set; } = true;
    public bool Trees { get; set; } = true;
    public int MaxItemsPerBubble { get; set; } = 3;
    public float BubbleScale { get; set; } = 1f;
    public float VerticalOffset { get; set; } = 22f;
    public bool ShowStackCount { get; set; } = false;
}
