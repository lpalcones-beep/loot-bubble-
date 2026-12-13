using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PredictorPatchFramework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace LootBubble;

internal interface IGenericModConfigMenuApi
{
    void Register(IManifest mod, Action reset, Action save, bool titleScreenOnly = false);
    void AddBoolOption(IManifest mod, Func<bool> getValue, Action<bool> setValue, Func<string> name, Func<string>? tooltip = null, string? fieldId = null);
    void AddNumberOption(IManifest mod, Func<int> getValue, Action<int> setValue, Func<string> name, Func<string>? tooltip = null, int? min = null, int? max = null, int? interval = null, Func<int, string>? formatValue = null, string? fieldId = null);
    void AddNumberOption(IManifest mod, Func<float> getValue, Action<float> setValue, Func<string> name, Func<string>? tooltip = null, float? min = null, float? max = null, float? interval = null, Func<float, string>? formatValue = null, string? fieldId = null);
}

internal sealed class ModEntry : Mod
{
    private ModConfig Config = new();
    private IModAPI? PredictorApi;
    private Texture2D? Pixel;
    private const int TileSize = 64;

    public override void Entry(IModHelper helper)
    {
        Config = helper.ReadConfig<ModConfig>();
        helper.Events.GameLoop.GameLaunched += OnGameLaunched;
        helper.Events.Display.RenderedWorld += OnRenderedWorld;
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => PredictorApi = null;
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        PredictorApi = Helper.ModRegistry.GetApi<IModAPI>("JoXW.Predictor");
        if (PredictorApi is null)
            Monitor.Log("Predictor API unavailable. Install and enable JoXW.Predictor and its patch mods.", LogLevel.Warn);

        Pixel = new Texture2D(Game1.graphics.GraphicsDevice, 1, 1);
        Pixel.SetData(new[] { Color.White });
        RegisterConfigMenu();
    }

    private void RegisterConfigMenu()
    {
        var gmcm = Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (gmcm is null) return;
        gmcm.Register(ModManifest, () => Config = new ModConfig(), () => Helper.WriteConfig(Config));
        gmcm.AddBoolOption(ModManifest, () => Config.Enabled, v => Config.Enabled = v, () => "Enable Loot Bubble");
        gmcm.AddNumberOption(ModManifest, () => Config.MaxItemsPerBubble, v => Config.MaxItemsPerBubble = Math.Clamp(v, 1, 4), () => "Maximum items per bubble", min: 1, max: 4);
        gmcm.AddNumberOption(ModManifest, () => Config.BubbleScale, v => Config.BubbleScale = Math.Clamp(v, 0.65f, 2f), () => "Bubble scale", min: 0.65f, max: 2f, interval: 0.05f);
        gmcm.AddNumberOption(ModManifest, () => Config.VerticalOffset, v => Config.VerticalOffset = Math.Clamp(v, 0f, 96f), () => "Vertical offset", min: 0, max: 96);
        gmcm.AddBoolOption(ModManifest, () => Config.ShowStackCount, v => Config.ShowStackCount = v, () => "Show stack count");
        AddCategory(gmcm, "Mineable objects", () => Config.Mineables, v => Config.Mineables = v);
        AddCategory(gmcm, "Breakable containers", () => Config.BreakableContainers, v => Config.BreakableContainers = v);
        AddCategory(gmcm, "Bushes", () => Config.Bushes, v => Config.Bushes = v);
        AddCategory(gmcm, "Crab pots", () => Config.CrabPots, v => Config.CrabPots = v);
        AddCategory(gmcm, "Crops", () => Config.Crops, v => Config.Crops = v);
        AddCategory(gmcm, "Dig spots", () => Config.DigSpots, v => Config.DigSpots = v);
        AddCategory(gmcm, "Garbage cans", () => Config.GarbageCans, v => Config.GarbageCans = v);
        AddCategory(gmcm, "Panning", () => Config.Panning, v => Config.Panning = v);
        AddCategory(gmcm, "Seed Maker", () => Config.SeedMaker, v => Config.SeedMaker = v);
        AddCategory(gmcm, "Seed predictions", () => Config.Seeds, v => Config.Seeds = v);
        AddCategory(gmcm, "Spawned items", () => Config.SpawnedItems, v => Config.SpawnedItems = v);
        AddCategory(gmcm, "Tillable tiles", () => Config.TillableTiles, v => Config.TillableTiles = v);
        AddCategory(gmcm, "Trees", () => Config.Trees, v => Config.Trees = v);
    }

    private void AddCategory(IGenericModConfigMenuApi gmcm, string name, Func<bool> get, Action<bool> set)
        => gmcm.AddBoolOption(ModManifest, get, set, () => $"Show {name}");

    private bool IsCategoryEnabled(string id)
    {
        if (id.Contains("Mineable", StringComparison.OrdinalIgnoreCase)) return Config.Mineables;
        if (id.Contains("BreakableContainer", StringComparison.OrdinalIgnoreCase)) return Config.BreakableContainers;
        if (id.Contains("Bush", StringComparison.OrdinalIgnoreCase)) return Config.Bushes;
        if (id.Contains("CrabPot", StringComparison.OrdinalIgnoreCase)) return Config.CrabPots;
        if (id.Contains("Crop", StringComparison.OrdinalIgnoreCase)) return Config.Crops;
        if (id.Contains("DigSpot", StringComparison.OrdinalIgnoreCase)) return Config.DigSpots;
        if (id.Contains("GarbageCan", StringComparison.OrdinalIgnoreCase)) return Config.GarbageCans;
        if (id.Contains("Panning", StringComparison.OrdinalIgnoreCase)) return Config.Panning;
        if (id.Contains("SeedMaker", StringComparison.OrdinalIgnoreCase)) return Config.SeedMaker;
        if (id.Contains("SeedPatch", StringComparison.OrdinalIgnoreCase)) return Config.Seeds;
        if (id.Contains("Spawned", StringComparison.OrdinalIgnoreCase)) return Config.SpawnedItems;
        if (id.Contains("Tillable", StringComparison.OrdinalIgnoreCase)) return Config.TillableTiles;
        if (id.Contains("Tree", StringComparison.OrdinalIgnoreCase)) return Config.Trees;
        return false;
    }

    private void OnRenderedWorld(object? sender, RenderedWorldEventArgs e)
    {
        if (!Config.Enabled || !Context.IsWorldReady || PredictorApi is null || Pixel is null || !PredictorApi.IsEnabled)
            return;

        foreach (var provider in PredictorApi.GetRegisteredPatches<IPredictionContextProvider>())
        {
            if (!IsCategoryEnabled(provider.PredictionCategory)) continue;
            IReadOnlyDictionary<Vector2, PredictionContext> contexts;
            try { contexts = provider.GetPredictionContexts(); }
            catch (Exception ex)
            {
                Monitor.Log($"Could not read {provider.PredictionCategory} predictions: {ex.Message}", LogLevel.Trace);
                continue;
            }

            foreach (var (tile, context) in contexts)
            {
                var world = tile * TileSize;
                if (!Game1.viewport.Contains(world.ToPoint()) || context.Items.Count == 0) continue;
                DrawBubble(e.SpriteBatch, tile, context.Items);
            }
        }
    }

    private void DrawBubble(SpriteBatch batch, Vector2 tile, IReadOnlyList<PredictionItem> items)
    {
        float ratio = FrameworkUtils.Ratio;
        float scale = Math.Clamp(Config.BubbleScale, 0.65f, 2f) * ratio;
        int count = Math.Min(Math.Clamp(Config.MaxItemsPerBubble, 1, 4), items.Count);
        int icon = Math.Max(12, (int)(16 * scale));
        int gap = Math.Max(1, (int)(2 * scale));
        int padding = Math.Max(3, (int)(4 * scale));
        int width = padding * 2 + count * icon + (count - 1) * gap;
        int height = icon + padding * 2;
        Vector2 local = Game1.GlobalToLocal(Game1.viewport, tile * TileSize) * ratio;
        float centerX = local.X + 32f * ratio;
        float topY = local.Y - Config.VerticalOffset * ratio - height;
        var box = new Rectangle((int)(centerX - width / 2f), (int)topY, width, height);

        DrawRect(batch, new Rectangle(box.X - 1, box.Y - 1, box.Width + 2, box.Height + 2), Color.Black * 0.85f);
        DrawRect(batch, box, Color.White);
        int pointerW = Math.Max(4, (int)(6 * ratio));
        int pointerH = Math.Max(3, (int)(4 * ratio));
        DrawRect(batch, new Rectangle((int)centerX - pointerW / 2 - 1, box.Bottom - 1, pointerW + 2, pointerH + 1), Color.Black * 0.85f);
        DrawRect(batch, new Rectangle((int)centerX - pointerW / 2, box.Bottom - 1, pointerW, pointerH), Color.White);

        for (int i = 0; i < count; i++)
        {
            float x = box.X + padding + icon / 2f + i * (icon + gap);
            float y = box.Y + padding + icon / 2f;
            items[i].Draw(batch, new Vector2(x, y), Vector2.One * scale, 0.999f);
        }
    }

    private void DrawRect(SpriteBatch batch, Rectangle rect, Color color)
    {
        if (Pixel is not null && rect.Width > 0 && rect.Height > 0)
            batch.Draw(Pixel, rect, color);
    }
}
