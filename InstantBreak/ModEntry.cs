using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Enchantments;
using StardewValley.TerrainFeatures;
using StardewValley.Tools;
using SObject = StardewValley.Object;

namespace InstantBreak;

public class ModEntry : Mod
{
    public ModConfig Config;
    private bool enabled = true;
    public override void Entry(IModHelper helper)
    {
        Config = helper.ReadConfig<ModConfig>();
        helper.Events.GameLoop.UpdateTicked += UpdateTicked;
        helper.Events.Input.ButtonPressed += handleKeybind;
        helper.Events.GameLoop.GameLaunched += GameLaunched;
    }

    public void handleKeybind(object? sender, ButtonPressedEventArgs e)
    {
        if (Config.toggleKey.JustPressed())
        {
            enabled = !enabled;
            string suffix = enabled ? "On" : "Off";
            Game1.addHUDMessage(new HUDMessage("Instant Break " + suffix));
        }
    }

    private void GameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        var configMenu = Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (configMenu is null)
            return;
        
        configMenu.Register(ModManifest, () => Config = new ModConfig(), () => Helper.WriteConfig(Config));

        configMenu.AddBoolOption(ModManifest, name: () => "Requires Powerful Enchant", getValue: () => Config.requiresPowerfulEnchant, setValue: value => Config.requiresPowerfulEnchant = value );
        configMenu.AddKeybindList(ModManifest, name: () => "Toggle Keybind", getValue: () => Config.toggleKey, setValue: value => Config.toggleKey = value);
    }

    private void UpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        InstantBreak();
    }

    private void InstantBreak()
    {
        if (!Context.IsPlayerFree || !Game1.player.UsingTool || Game1.player.CurrentTool is not (Axe or Pickaxe) || !enabled)
            return;
        Farmer player = Game1.player;
        var tool = player.CurrentTool;
        var location = player.currentLocation;
        if (location == null)
            return;

        if (Config.requiresPowerfulEnchant && !tool.hasEnchantmentOfType<PowerfulEnchantment>())
            return;

        Vector2 tile = new((int)(player.GetToolLocation().X / Game1.tileSize),
            (int)(player.GetToolLocation().Y / Game1.tileSize));

        if (tool is Pickaxe && location.objects.TryGetValue(tile, out SObject obj) && obj?.name == "Stone")
            obj.MinutesUntilReady = 0;

        if (tool is Axe && location.terrainFeatures.TryGetValue(tile, out TerrainFeature feature))
        {
            if (feature is Tree tree && tree.health.Value > 1)
            {
                tree.health.Value = 1;
            }
            else if (feature is FruitTree fruitTree && fruitTree.health.Value > 1)
            {
                fruitTree.health.Value = 1;
            }

            foreach (ResourceClump? clump in location.resourceClumps)
            {
                if (clump != null && clump.getBoundingBox().Contains((int)player.GetToolLocation().X, (int)player.GetToolLocation().Y) && clump.health.Value > 0)
                    clump.health.Value = 0;
            }
        }
    }
}