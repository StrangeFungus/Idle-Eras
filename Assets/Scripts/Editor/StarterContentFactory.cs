using System.Collections.Generic;
using System.IO;
using System.Text;
using IdleEras.Combat;
using IdleEras.Core;
using IdleEras.Items;
using IdleEras.Quests;
using IdleEras.Skills;
using IdleEras.World;
using UnityEditor;
using UnityEngine;

namespace IdleEras.Editor
{
    /// <summary>
    /// Creates the first-sprint items, actions, and monsters from starter_data_manifest.md.
    /// Running it again updates the same assets.
    /// </summary>
    public static class StarterContentFactory
    {
        const string ItemFolder = "Assets/Data/Items";
        const string ActionFolder = "Assets/Data/Actions";
        const string MonsterFolder = "Assets/Data/Monsters";
        const string QuestFolder = "Assets/Data/Quests";

        [MenuItem("Idle Eras/Create Starter Content")]
        public static void CreateAndValidate()
        {
            EnsureFolder("Assets/Data", "Items");
            EnsureFolder("Assets/Data", "Actions");
            EnsureFolder("Assets/Data", "Monsters");
            EnsureFolder("Assets/Data", "Quests");
            EnsureFolder("Assets/Data", "Locations");

            Dictionary<string, ItemDefinition> items = CreateItems();
            Dictionary<string, ActionDefinition> actions = CreateActions(items);
            Dictionary<string, MonsterDefinition> monsters = CreateMonsters(items);
            List<QuestDefinition> quests = CreateQuests();
            List<LocationDefinition> locations = CreateLocations();
            WriteCatalog(items.Values, actions.Values, monsters.Values, quests, locations);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string report = Validate(items, actions, monsters, quests, locations);
            string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "batch3-content-result.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, report);
            Debug.Log(report.StartsWith("PASS")
                ? "Idle Eras starter content: PASS"
                : "Idle Eras starter content: FAIL\n" + report);
        }

        public static void WriteCatalog(
            IEnumerable<ItemDefinition> items,
            IEnumerable<ActionDefinition> actions,
            IEnumerable<MonsterDefinition> monsters,
            IEnumerable<QuestDefinition> quests,
            IEnumerable<LocationDefinition> locations = null)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");

            const string path = "Assets/Resources/StarterCatalog.asset";
            ContentCatalog catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>(path);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ContentCatalog>();
                AssetDatabase.CreateAsset(catalog, path);
            }

            catalog.items = new List<ItemDefinition>(items);
            catalog.actions = new List<ActionDefinition>(actions);
            catalog.monsters = new List<MonsterDefinition>(monsters);
            catalog.quests = quests != null ? new List<QuestDefinition>(quests) : new List<QuestDefinition>();
            catalog.locations = locations != null ? new List<LocationDefinition>(locations) : new List<LocationDefinition>();
            EditorUtility.SetDirty(catalog);
        }

        static Dictionary<string, ItemDefinition> CreateItems()
        {
            var items = new Dictionary<string, ItemDefinition>();

            void Add(ItemDefinition item) { items[item.id] = item; }

            Add(Item("log_normal", "log_normal", "Logs", ItemCategory.Resource, SkillIds.Woodcutting, 2, "A stack of ordinary logs.", "Grasslands"));
            Add(Item("log_oak", "log_oak", "Oak logs", ItemCategory.Resource, SkillIds.Woodcutting, 6, "Sturdy logs from an oak tree.", "Temperate Forests"));
            Add(Item("seed_basic", "seed_basic", "Seeds", ItemCategory.Secondary, SkillIds.Woodcutting, 2, "Ordinary tree seeds."));
            Add(Item("acorn", "acorn", "Acorn", ItemCategory.Secondary, SkillIds.Woodcutting, 3, "An acorn from an oak."));
            Add(Item("nest_small", "nest_small", "Small bird nest", ItemCategory.Secondary, SkillIds.Woodcutting, 15, "A small bird nest."));
            Add(Item("nest_medium", "nest_medium", "Medium bird nest", ItemCategory.Secondary, SkillIds.Woodcutting, 40, "A medium bird nest."));

            Add(Item("copper_ore", "copper_ore", "Copper ore", ItemCategory.Resource, SkillIds.Mining, 3, "A chunk of copper ore.", "Grasslands"));
            Add(Item("tin_ore", "tin_ore", "Tin ore", ItemCategory.Resource, SkillIds.Mining, 4, "A chunk of tin ore.", "Grasslands"));
            Add(Item("iron_ore", "iron_ore", "Iron ore", ItemCategory.Resource, SkillIds.Mining, 8, "A chunk of iron ore.", "Mountains"));
            Add(Item("nugget_copper", "nugget_copper", "Copper nugget", ItemCategory.Secondary, SkillIds.Mining, 2, "A small copper nugget."));
            Add(Item("nugget_tin", "nugget_tin", "Tin nugget", ItemCategory.Secondary, SkillIds.Mining, 2, "A small tin nugget."));
            Add(Item("nugget_iron", "nugget_iron", "Iron nugget", ItemCategory.Secondary, SkillIds.Mining, 4, "A small iron nugget."));
            Add(Item("geode_small", "geode_small", "Small geode", ItemCategory.Secondary, SkillIds.Mining, 15, "A small geode."));
            Add(Item("geode_medium", "geode_medium", "Medium geode", ItemCategory.Secondary, SkillIds.Mining, 40, "A medium geode."));

            Add(Item("shrimp", "shrimp", "Shrimp", ItemCategory.Resource, SkillIds.Fishing, 2, "A raw shrimp.", "Coasts"));
            Add(Item("sardine", "sardine", "Sardine", ItemCategory.Resource, SkillIds.Fishing, 4, "A raw sardine.", "Coasts"));
            Add(Item("trout", "trout", "Trout", ItemCategory.Resource, SkillIds.Fishing, 8, "A raw trout.", "Rivers"));
            Add(Item("scale_small", "scale_small", "Small scales", ItemCategory.Secondary, SkillIds.Fishing, 1, "A handful of small scales."));
            Add(Item("bait_scraps", "bait_scraps", "Bait scraps", ItemCategory.Secondary, SkillIds.Fishing, 1, "Scraps of fishing bait."));
            Add(Item("shrimp_shell", "shrimp_shell", "Shrimp shell", ItemCategory.Secondary, SkillIds.Fishing, 3, "An empty shrimp shell."));
            Add(Item("pearl_fragment", "pearl_fragment", "Pearl fragment", ItemCategory.Secondary, SkillIds.Fishing, 20, "A fragment of pearl."));
            Add(Item("charm_small", "charm_small", "Small unique charm", ItemCategory.Secondary, SkillIds.Fishing, 50, "A small charm."));
            Add(Item("pet_tiny_aquatic", "pet_tiny_aquatic", "Tiny aquatic pet", ItemCategory.Other, SkillIds.Fishing, 100, "A tiny aquatic pet. Once obtained, pets are not lost."));
            Add(Item("scale_sardine", "scale_sardine", "Sardine scales", ItemCategory.Secondary, SkillIds.Fishing, 2, "Scales from a sardine."));
            Add(Item("scale_trout", "scale_trout", "Trout scales", ItemCategory.Secondary, SkillIds.Fishing, 2, "Scales from a trout."));
            Add(Item("bone_fish", "bone_fish", "Fish bones", ItemCategory.Secondary, SkillIds.Fishing, 1, "Bones from a fish."));
            Add(Item("scale_medium", "scale_medium", "Medium scales", ItemCategory.Secondary, SkillIds.Fishing, 3, "A handful of medium scales."));
            Add(Item("bait_fishing", "bait_fishing", "Fishing bait", ItemCategory.Secondary, SkillIds.Fishing, 3, "Usable fishing bait."));
            Add(Item("pearl", "pearl", "Pearl", ItemCategory.Secondary, SkillIds.Fishing, 40, "A whole pearl."));
            Add(Item("seed_rare", "seed_rare", "Rare seed", ItemCategory.Secondary, SkillIds.Fishing, 25, "A rare seed pulled from the water."));
            Add(Item("component_fishing", "component_fishing", "Uncommon unique component", ItemCategory.Secondary, SkillIds.Fishing, 60, "An uncommon fishing component."));
            Add(Item("pet_fishing", "pet_fishing", "Rare fishing pet", ItemCategory.Other, SkillIds.Fishing, 150, "A rare fishing pet. Once obtained, pets are not lost."));

            Add(Item("bar_bronze", "bar_bronze", "Bronze bar", ItemCategory.Resource, SkillIds.Blacksmithing, 12, "A bar of bronze.", "Grasslands"));
            Add(Item("bar_iron", "bar_iron", "Iron bar", ItemCategory.Resource, SkillIds.Blacksmithing, 24, "A bar of iron.", "Mountains"));
            Add(Tool("tool_bronze_axe", "Bronze axe", 30, "A well-used bronze axe. Provides a small boost to Woodcutting speed.", SkillIds.Woodcutting));
            Add(Tool("tool_bronze_pick", "Bronze pickaxe", 30, "A well-used bronze pickaxe. Provides a small boost to Mining speed.", SkillIds.Mining));
            Add(Tool("tool_bronze_dagger", "Bronze dagger", 20, "A simple bronze dagger.", SkillIds.Melee, 0f));

            Add(Food("food_shrimp", "Cooked shrimp", 5, 3, "Cooked shrimp. Restores a small amount of health."));
            Add(Food("food_sardine", "Cooked sardine", 8, 5, "Cooked sardine. Restores health."));
            Add(Food("food_trout", "Cooked trout", 16, 8, "Cooked trout. Restores health."));
            Add(Item("burnt_scrap", "burnt_scrap", "Burnt scrap", ItemCategory.Secondary, SkillIds.Cooking, 1, "A burnt cooking scrap."));
            Add(Item("seasoning_scrap", "seasoning_scrap", "Seasoning scrap", ItemCategory.Secondary, SkillIds.Cooking, 4, "A scrap of seasoning."));
            Add(Item("food_token", "food_token", "Minor unique food token", ItemCategory.Secondary, SkillIds.Cooking, 30, "A minor token from a rare meal."));

            Add(Item("feathers", "feathers", "Feathers", ItemCategory.Secondary, SkillIds.Melee, 1, "Feathers from a chicken."));
            Add(Item("raw_chicken", "raw_chicken", "Raw chicken", ItemCategory.Resource, SkillIds.Melee, 3, "A raw chicken."));
            Add(Item("bones", "bones", "Bones", ItemCategory.Secondary, SkillIds.Prayer, 1, "Bones."));
            Add(Item("coins", "coins", "Coins", ItemCategory.Currency, "", 1, "A handful of coins."));
            ItemDefinition relic = Item("relic_copper", "relic_copper", "Small copper relic", ItemCategory.Relic, "", 12, "A small copper relic. It fits one upgrade slot.");
            relic.isSocketItem = true;
            relic.toolSpeedBonus = 0.02f;
            EditorUtility.SetDirty(relic);
            Add(relic);
            ItemDefinition potion = Item("potion_attack", "potion_attack", "Attack potion", ItemCategory.Potion, SkillIds.Herblore, 8, "A weak attack potion. One drink adds a little melee damage for a few swings.");
            potion.drinkDamageBonus = 1;
            potion.drinkRounds = 5;
            EditorUtility.SetDirty(potion);
            Add(potion);
            Add(Item("raw_meat", "raw_meat", "Raw meat", ItemCategory.Resource, SkillIds.Melee, 3, "A piece of raw meat."));
            Add(Food("basic_food", "Basic food", 3, 3, "A basic bite of food."));
            Add(Item("goblin_mail_scrap", "goblin_mail_scrap", "Goblin mail scrap", ItemCategory.Secondary, SkillIds.Melee, 8, "A scrap of goblin mail."));
            Add(Item("iron_weapon_scrap", "iron_weapon_scrap", "Iron weapon scrap", ItemCategory.Secondary, SkillIds.Melee, 12, "A scrap of an iron weapon."));
            Add(Item("limpwort_seed", "limpwort_seed", "Limpwort seed", ItemCategory.Secondary, SkillIds.Farming, 10, "A limpwort seed."));
            ItemDefinition berries = Item("wild_berries", "wild_berries", "Wild berries", ItemCategory.Food, SkillIds.Foraging, 2, "Tart wild berries. A small bite of food, and a cooking ingredient.", "Grasslands");
            berries.healAmount = 1;
            EditorUtility.SetDirty(berries);
            Add(berries);
            Add(Item("rough_fiber", "rough_fiber", "Rough fiber", ItemCategory.Resource, SkillIds.Foraging, 1, "Coarse grass fiber for early cloth and cord.", "Grasslands"));
            Add(Item("guam_leaf", "guam_leaf", "Wild guam leaf", ItemCategory.Resource, SkillIds.Foraging, 4, "A common wild herb. Lower yield than a farmed herb.", "Grasslands"));
            Add(Item("common_mushroom", "common_mushroom", "Common mushrooms", ItemCategory.Resource, SkillIds.Foraging, 4, "Ordinary forest mushrooms.", "Temperate Forests"));
            Add(Item("potato_seed", "potato_seed", "Potato seed", ItemCategory.Secondary, SkillIds.Farming, 2, "A potato seed for the estate allotment."));
            Add(Item("potato", "potato", "Potato", ItemCategory.Resource, SkillIds.Farming, 3, "A potato from the allotment."));
            Add(Item("rabbit_meat", "rabbit_meat", "Rabbit meat", ItemCategory.Resource, SkillIds.Beastmastery, 3, "Meat from a field rabbit.", "Grasslands"));
            Add(Item("soft_hide", "soft_hide", "Soft hide", ItemCategory.Secondary, SkillIds.Beastmastery, 4, "A soft hide from a small animal."));
            Add(Item("eggs", "eggs", "Eggs", ItemCategory.Resource, SkillIds.Husbandry, 3, "Eggs from the estate chickens."));
            Add(Item("pet_goblin", "pet_goblin", "Goblin pet", ItemCategory.Other, SkillIds.Melee, 200, "A goblin pet. Once obtained, pets are not lost."));

            return items;
        }

        static Dictionary<string, ActionDefinition> CreateActions(Dictionary<string, ItemDefinition> items)
        {
            var actions = new Dictionary<string, ActionDefinition>();

            void Add(ActionDefinition action) { actions[action.id] = action; }

            Add(Action("forage_berries", "Wild berries", SkillIds.Foraging, 1, 12f,
                new[] { "Grasslands", "Temperate Forests" },
                Output(items["wild_berries"]),
                new[] { Drop(items["potato_seed"], DropTier.Uncommon, 8f, "Potato seed") }));
            Add(Action("forage_fiber", "Rough fiber", SkillIds.Foraging, 3, 10f,
                new[] { "Grasslands" },
                Output(items["rough_fiber"]),
                new SecondaryDrop[0]));
            Add(Action("forage_guam", "Wild guam", SkillIds.Foraging, 6, 16f,
                new[] { "Grasslands", "Temperate Forests" },
                Output(items["guam_leaf"]),
                new SecondaryDrop[0]));
            Add(Action("forage_mushroom", "Common mushrooms", SkillIds.Foraging, 12, 25f,
                new[] { "Temperate Forests", "Grasslands" },
                Output(items["common_mushroom"]),
                new SecondaryDrop[0]));
            Add(Action("beast_rabbit", "Field rabbit", SkillIds.Beastmastery, 1, 12f,
                new[] { "Grasslands", "Temperate Forests" },
                Output(items["rabbit_meat"]),
                new[]
                {
                    Drop(items["soft_hide"], DropTier.Uncommon, 8f, "Soft hide"),
                    Drop(items["bones"], DropTier.Common, 20f, "Bone")
                }));
            ActionDefinition harvest = Action("farm_potato", "Harvest potato", SkillIds.Farming, 1, 20f,
                new[] { "Estate" },
                Output(items["potato"]),
                new[] { Drop(items["potato_seed"], DropTier.Uncommon, 8f, "Seed return") });
            harvest.estateOnly = true;
            harvest.clearsPlot = true;
            EditorUtility.SetDirty(harvest);
            Add(harvest);
            ActionDefinition chickens = Action("tend_chickens", "Tend chickens", SkillIds.Husbandry, 1, 15f,
                new[] { "Estate" },
                Output(items["eggs"]),
                new[] { Drop(items["feathers"], DropTier.Common, 20f, "Feathers") });
            chickens.estateOnly = true;
            EditorUtility.SetDirty(chickens);
            Add(chickens);

            Add(Action("tree_normal", "Normal", SkillIds.Woodcutting, 1, 25f,
                new[] { "Grasslands", "Temperate Forests", "Coasts" },
                Output(items["log_normal"]),
                new[]
                {
                    Drop(items["seed_basic"], DropTier.Common, 20f, "Seeds"),
                    Drop(items["nest_small"], DropTier.Uncommon, 8f, "Small bird nest")
                }));

            Add(Action("tree_oak", "Oak", SkillIds.Woodcutting, 15, 40f,
                new[] { "Grasslands", "Temperate Forests" },
                Output(items["log_oak"]),
                new[]
                {
                    Drop(items["acorn"], DropTier.Uncommon, 8f, "Acorns"),
                    Drop(items["nest_small"], DropTier.Uncommon, 8f, "Small bird nest"),
                    Drop(items["nest_medium"], DropTier.Rare, 2f, "Medium bird nest")
                }));

            Add(Action("ore_copper", "Copper", SkillIds.Mining, 1, 17.5f,
                new[] { "Grasslands", "Coasts", "Mountains", "Caves" },
                Output(items["copper_ore"]),
                new[]
                {
                    Drop(items["nugget_copper"], DropTier.Common, 20f, "Copper nuggets"),
                    Drop(items["geode_small"], DropTier.Uncommon, 8f, "Small geode")
                }));

            Add(Action("ore_tin", "Tin", SkillIds.Mining, 10, 25f,
                new[] { "Grasslands", "Temperate Forests", "Mountains" },
                Output(items["tin_ore"]),
                new[]
                {
                    Drop(items["nugget_tin"], DropTier.Common, 18f, "Tin nuggets"),
                    Drop(items["geode_small"], DropTier.Uncommon, 6f, "Small geode")
                }));

            Add(Action("ore_iron", "Iron", SkillIds.Mining, 15, 35f,
                new[] { "Mountains", "Caves", "Coniferous" },
                Output(items["iron_ore"]),
                new[]
                {
                    Drop(items["nugget_iron"], DropTier.Common, 18f, "Iron nuggets"),
                    Drop(items["geode_small"], DropTier.Uncommon, 8f, "Small geode"),
                    Drop(items["geode_medium"], DropTier.Rare, 2f, "Medium geode")
                }));

            Add(Action("fish_shrimp", "Shrimp", SkillIds.Fishing, 1, 10f,
                new[] { "Coasts" },
                Output(items["shrimp"]),
                new[]
                {
                    Drop(items["scale_small"], DropTier.Common, 20f, "Small scales"),
                    Drop(items["bait_scraps"], DropTier.Common, 20f, "Bait scraps"),
                    Drop(items["shrimp_shell"], DropTier.Uncommon, 6f, "Shrimp shell"),
                    Drop(items["pearl_fragment"], DropTier.Rare, 1f, "Pearl fragment"),
                    Drop(items["charm_small"], DropTier.VeryRare, 0.1f, "Small unique charm"),
                    Drop(items["pet_tiny_aquatic"], DropTier.Legendary, 0.01f, "Tiny aquatic pet chance")
                }));

            Add(Action("fish_sardine", "Sardine", SkillIds.Fishing, 5, 15f,
                new[] { "Coasts" },
                Output(items["sardine"]),
                new[]
                {
                    Drop(items["scale_sardine"], DropTier.Common, 19f, "Filled between shrimp and trout"),
                    Drop(items["bait_scraps"], DropTier.Uncommon, 7f, "Filled between shrimp and trout"),
                    Drop(items["pearl_fragment"], DropTier.Rare, 1.5f, "Filled between shrimp and trout"),
                    Drop(items["charm_small"], DropTier.VeryRare, 0.15f, "Filled between shrimp and trout"),
                    Drop(items["pet_tiny_aquatic"], DropTier.Legendary, 0.01f, "Filled between shrimp and trout")
                }));

            Add(Action("fish_trout", "Trout", SkillIds.Fishing, 15, 25f,
                new[] { "Rivers" },
                Output(items["trout"]),
                new[]
                {
                    Drop(items["scale_trout"], DropTier.Common, 18f, "Trout scales"),
                    Drop(items["bone_fish"], DropTier.Common, 18f, "Bones"),
                    Drop(items["scale_medium"], DropTier.Uncommon, 8f, "Medium scales"),
                    Drop(items["bait_fishing"], DropTier.Uncommon, 8f, "Fishing bait"),
                    Drop(items["pearl"], DropTier.Rare, 2f, "Pearl"),
                    Drop(items["seed_rare"], DropTier.Rare, 2f, "Rare seed"),
                    Drop(items["component_fishing"], DropTier.VeryRare, 0.2f, "Uncommon unique component"),
                    Drop(items["pet_fishing"], DropTier.Legendary, 0.01f, "Rare fishing-related pet")
                }));

            Add(Action("bar_bronze", "Bronze bar", SkillIds.Blacksmithing, 1, 12.5f,
                new[] { "Grasslands" },
                Output(items["bar_bronze"]),
                new[]
                {
                    Drop(items["nugget_copper"], DropTier.Common, 18f, "Spare copper"),
                    Drop(items["nugget_tin"], DropTier.Uncommon, 6f, "Spare tin")
                },
                Inputs(items["copper_ore"], items["tin_ore"])));

            Add(Action("bar_iron", "Iron bar", SkillIds.Blacksmithing, 15, 25f,
                new[] { "Mountains" },
                Output(items["bar_iron"]),
                new[]
                {
                    Drop(items["nugget_iron"], DropTier.Common, 16f, "Spare iron"),
                    Drop(items["geode_small"], DropTier.Uncommon, 6f, "Small geode")
                },
                Inputs(items["iron_ore"])));

            Add(Action("tool_bronze_axe", "Bronze axe", SkillIds.Blacksmithing, 1, 12.5f,
                new[] { "Grasslands" },
                Output(items["tool_bronze_axe"]),
                new SecondaryDrop[0],
                Inputs(items["bar_bronze"])));

            Add(Action("tool_bronze_pick", "Bronze pickaxe", SkillIds.Blacksmithing, 1, 12.5f,
                new[] { "Grasslands" },
                Output(items["tool_bronze_pick"]),
                new SecondaryDrop[0],
                Inputs(items["bar_bronze"])));

            Add(Action("tool_bronze_dagger", "Bronze dagger", SkillIds.Blacksmithing, 1, 12.5f,
                new[] { "Grasslands" },
                Output(items["tool_bronze_dagger"]),
                new SecondaryDrop[0],
                Inputs(items["bar_bronze"])));

            Add(Cook("food_shrimp", "Cooked shrimp", 1, 10f, items["shrimp"], items["food_shrimp"],
                new[]
                {
                    Drop(items["food_shrimp"], DropTier.Common, 18f, "Extra small portion"),
                    Drop(items["burnt_scrap"], DropTier.Common, 18f, "Burnt scrap"),
                    Drop(items["food_shrimp"], DropTier.Uncommon, 6f, "Slightly better heal version"),
                    Drop(items["seasoning_scrap"], DropTier.Rare, 1f, "Seasoning scrap"),
                    Drop(items["food_token"], DropTier.VeryRare, 0.1f, "Minor unique food token"),
                    Drop(items["food_shrimp"], DropTier.Legendary, 0.01f, "Perfect-quality roll")
                }));

            Add(Cook("food_sardine", "Cooked sardine", 5, 15f, items["sardine"], items["food_sardine"],
                new[]
                {
                    Drop(items["food_sardine"], DropTier.Common, 17f, "Extra portion, filled between shrimp and trout"),
                    Drop(items["burnt_scrap"], DropTier.Common, 17f, "Burnt scrap"),
                    Drop(items["food_sardine"], DropTier.Uncommon, 7f, "Slightly better heal version"),
                    Drop(items["seasoning_scrap"], DropTier.Rare, 1.5f, "Seasoning scrap"),
                    Drop(items["food_token"], DropTier.VeryRare, 0.15f, "Minor unique food token"),
                    Drop(items["food_sardine"], DropTier.Legendary, 0.015f, "Perfect-quality roll")
                }));

            Add(Cook("food_trout", "Cooked trout", 15, 25f, items["trout"], items["food_trout"],
                new[]
                {
                    Drop(items["food_trout"], DropTier.Common, 16f, "Extra portion"),
                    Drop(items["food_trout"], DropTier.Uncommon, 8f, "Quality upgrade chance"),
                    Drop(items["seasoning_scrap"], DropTier.Rare, 2f, "Herb-infused variant"),
                    Drop(items["food_token"], DropTier.VeryRare, 0.2f, "Unique cooking component"),
                    Drop(items["food_trout"], DropTier.Legendary, 0.02f, "Perfect trout")
                }));

            return actions;
        }

        static Dictionary<string, MonsterDefinition> CreateMonsters(Dictionary<string, ItemDefinition> items)
        {
            var monsters = new Dictionary<string, MonsterDefinition>();

            monsters["mon_chicken"] = Monster("mon_chicken", "Chicken", 1, 1, 1, 3, 1, 1, 10f,
                "Grasslands, Farms, Riverlands",
                new[]
                {
                    Drop(items["feathers"], DropTier.Common, 20f, "Feathers"),
                    Drop(items["bones"], DropTier.Common, 20f, "Bones"),
                    Drop(items["raw_chicken"], DropTier.Uncommon, 8f, "Raw chicken")
                });

            monsters["mon_goblin"] = Monster("mon_goblin", "Goblin", 5, 2, 8, 12, 4, 2, 25f,
                "Grasslands, Forests, Hills edges",
                new[]
                {
                    Drop(items["coins"], DropTier.Common, 20f, "Coins (low)", 5),
                    Drop(items["bones"], DropTier.Common, 20f, "Bones"),
                    Drop(items["raw_meat"], DropTier.Common, 20f, "Raw meat"),
                    Drop(items["tool_bronze_dagger"], DropTier.Uncommon, 8f, "Bronze dagger"),
                    Drop(items["basic_food"], DropTier.Uncommon, 8f, "Basic food"),
                    Drop(items["goblin_mail_scrap"], DropTier.Uncommon, 8f, "Goblin mail scrap"),
                    Drop(items["iron_weapon_scrap"], DropTier.Rare, 1.5f, "Iron weapon scrap"),
                    Drop(items["limpwort_seed"], DropTier.Rare, 1.5f, "Limpwort seed"),
                    Drop(items["charm_small"], DropTier.VeryRare, 0.2f, "Small unique charm"),
                    Drop(items["pet_goblin"], DropTier.Legendary, 0.01f, "Goblin pet")
                });

            return monsters;
        }

        static List<QuestDefinition> CreateQuests()
        {
            var quests = new List<QuestDefinition>();
            quests.Add(WriteQuest("oakshade_timber", "Oakshade Timber",
                "Oakshade's board asks for ordinary logs. Turn it in from the Quests page.",
                "log_normal", 5, "", "", 0,
                SkillIds.Woodcutting, 100, "coins", 20, "", 0));
            quests.Add(WriteQuest("millbrook_guide", "The Millbrook Guide",
                "Open Millbrook on the map. The guide's board hands over a bronze axe and a small relic.",
                "", 0, "millbrook", "", 0,
                "", 0, "tool_bronze_axe", 1, "relic_copper", 1));
            quests.Add(WriteQuest("rivers_bounty", "River's Bounty",
                "Riverwatch wants a basket of raw shrimp. A unique lure is not in the game yet.",
                "shrimp", 8, "", "", 0,
                SkillIds.Fishing, 80, "coins", 30, "", 0));
            quests.Add(WriteQuest("highpeak_vein", "Highpeak Vein",
                "The Highpeak sample is mined at Hillfort until that range is on the map. Bring copper ore.",
                "copper_ore", 10, "", "", 0,
                SkillIds.Mining, 80, "coins", 25, "", 0));
            quests.Add(WriteQuest("bandits_of_hillfort", "Bandits of Hillfort",
                "Clear three goblins on the Hillfort road. There is no negotiation step yet.",
                "", 0, "", "mon_goblin", 3,
                SkillIds.Melee, 75, "coins", 40, "", 0));
            return quests;
        }

        static QuestDefinition WriteQuest(
            string id, string displayName, string summary,
            string itemId, int itemCount, string locationId, string monsterId, int kills,
            string rewardSkill, double rewardXp, string rewardItem, int rewardCount, string bonusItem, int bonusCount)
        {
            string path = QuestFolder + "/" + id + ".asset";
            QuestDefinition quest = AssetDatabase.LoadAssetAtPath<QuestDefinition>(path);
            if (quest == null)
            {
                quest = ScriptableObject.CreateInstance<QuestDefinition>();
                AssetDatabase.CreateAsset(quest, path);
            }

            quest.id = id;
            quest.displayName = displayName;
            quest.summary = summary;
            quest.requiredItemId = itemId;
            quest.requiredCount = itemCount;
            quest.requiredLocationId = locationId;
            quest.requiredMonsterId = monsterId;
            quest.requiredKills = kills;
            quest.rewardSkillId = rewardSkill;
            quest.rewardXp = rewardXp;
            quest.rewardItemId = rewardItem;
            quest.rewardItemCount = rewardCount;
            quest.bonusItemId = bonusItem;
            quest.bonusItemCount = bonusCount;
            EditorUtility.SetDirty(quest);
            return quest;
        }

        static List<LocationDefinition> CreateLocations()
        {
            var places = new List<LocationDefinition>();
            places.Add(WriteLocation("millbrook", "Millbrook", "Grasslands",
                "Starter town. Ordinary trees, wild forage, field rabbits, chickens, and a cook fire.",
                new[] { "tree_normal", "food_shrimp", "forage_berries", "forage_fiber", "forage_guam", "beast_rabbit" },
                new[] { "mon_chicken" }));
            places.Add(WriteLocation("oakshade", "Oakshade", "Temperate Forests",
                "Timber camp. Ordinary trees, oaks, and forest mushrooms.",
                new[] { "tree_normal", "tree_oak", "forage_berries", "forage_mushroom" },
                new string[0]));
            places.Add(WriteLocation("riverwatch", "Riverwatch", "Riverlands",
                "Fishing town on the river.",
                new[] { "fish_shrimp", "fish_sardine", "fish_trout", "food_sardine", "food_trout" },
                new string[0]));
            places.Add(WriteLocation("hillfort", "Hillfort", "Hills & Foothills",
                "Mining town. Copper, tin, iron, the forge, and goblins on the road.",
                new[] { "ore_copper", "ore_tin", "ore_iron", "bar_bronze", "bar_iron", "tool_bronze_axe", "tool_bronze_pick", "tool_bronze_dagger" },
                new[] { "mon_goblin" }));
            return places;
        }

        static LocationDefinition WriteLocation(string id, string displayName, string biome, string summary, string[] actions, string[] monsters)
        {
            string path = "Assets/Data/Locations/" + id + ".asset";
            LocationDefinition place = AssetDatabase.LoadAssetAtPath<LocationDefinition>(path);
            if (place == null)
            {
                place = ScriptableObject.CreateInstance<LocationDefinition>();
                AssetDatabase.CreateAsset(place, path);
            }

            place.id = id;
            place.displayName = displayName;
            place.biome = biome;
            place.summary = summary;
            place.actionIds = actions;
            place.monsterIds = monsters;
            place.hasBank = id == "millbrook" || id == "riverwatch" || id == "hillfort";
            EditorUtility.SetDirty(place);
            return place;
        }

        static string Validate(
            Dictionary<string, ItemDefinition> items,
            Dictionary<string, ActionDefinition> actions,
            Dictionary<string, MonsterDefinition> monsters,
            List<QuestDefinition> quests,
            List<LocationDefinition> locations)
        {
            var errors = new List<string>();

            Expect(actions, "tree_normal", "Normal", 1, 25f, "log_normal", errors);
            Expect(actions, "tree_oak", "Oak", 15, 40f, "log_oak", errors);
            Expect(actions, "ore_copper", "Copper", 1, 17.5f, "copper_ore", errors);
            Expect(actions, "ore_tin", "Tin", 10, 25f, "tin_ore", errors);
            Expect(actions, "ore_iron", "Iron", 15, 35f, "iron_ore", errors);
            Expect(actions, "fish_shrimp", "Shrimp", 1, 10f, "shrimp", errors);
            Expect(actions, "fish_sardine", "Sardine", 5, 15f, "sardine", errors);
            Expect(actions, "fish_trout", "Trout", 15, 25f, "trout", errors);
            Expect(actions, "bar_bronze", "Bronze bar", 1, 12.5f, "bar_bronze", errors, "copper_ore", "tin_ore");
            Expect(actions, "bar_iron", "Iron bar", 15, 25f, "bar_iron", errors, "iron_ore");
            Expect(actions, "tool_bronze_axe", "Bronze axe", 1, 12.5f, "tool_bronze_axe", errors, "bar_bronze");
            Expect(actions, "tool_bronze_pick", "Bronze pickaxe", 1, 12.5f, "tool_bronze_pick", errors, "bar_bronze");
            Expect(actions, "food_shrimp", "Cooked shrimp", 1, 10f, "food_shrimp", errors, "shrimp");
            Expect(actions, "food_sardine", "Cooked sardine", 5, 15f, "food_sardine", errors, "sardine");
            Expect(actions, "food_trout", "Cooked trout", 15, 25f, "food_trout", errors, "trout");
            Expect(actions, "forage_berries", "Wild berries", 1, 12f, "wild_berries", errors);
            Expect(actions, "forage_fiber", "Rough fiber", 3, 10f, "rough_fiber", errors);
            Expect(actions, "forage_guam", "Wild guam", 6, 16f, "guam_leaf", errors);
            Expect(actions, "forage_mushroom", "Common mushrooms", 12, 25f, "common_mushroom", errors);
            Expect(actions, "beast_rabbit", "Field rabbit", 1, 12f, "rabbit_meat", errors);
            Expect(actions, "farm_potato", "Harvest potato", 1, 20f, "potato", errors);
            Expect(actions, "tend_chickens", "Tend chickens", 1, 15f, "eggs", errors);
            if (!actions["farm_potato"].estateOnly || !actions["farm_potato"].clearsPlot || !actions["tend_chickens"].estateOnly)
                errors.Add("Potato harvest and chicken care should stay on the estate");

            if (!monsters.ContainsKey("mon_chicken") || monsters["mon_chicken"].displayName != "Chicken" || monsters["mon_chicken"].combatLevel != 1)
                errors.Add("mon_chicken must be Chicken at combat level 1");
            if (!monsters.ContainsKey("mon_goblin") || monsters["mon_goblin"].displayName != "Goblin"
                || monsters["mon_goblin"].combatLevelMin != 2 || monsters["mon_goblin"].combatLevelMax != 8)
                errors.Add("mon_goblin must be Goblin at combat level 2-8");

            foreach (ActionDefinition action in actions.Values)
            {
                bool penalty = action.levelRequirement > 1;
                if (action.speedPenaltyUntilMastery != penalty)
                    errors.Add(action.id + " speed penalty should be " + penalty);
                CheckDrops(action.id, action.secondaryDrops, errors);
            }

            CheckDrops("mon_chicken", monsters["mon_chicken"].drops, errors);
            CheckDrops("mon_goblin", monsters["mon_goblin"].drops, errors);

            if (items["food_shrimp"].healAmount != 3 || items["food_sardine"].healAmount != 5 || items["food_trout"].healAmount != 8)
                errors.Add("Cooked fish heal amounts drifted");
            if (items["tool_bronze_axe"].upgradeSlotCount != 1 || items["tool_bronze_axe"].defaultQuality != ItemQuality.Normal)
                errors.Add("Bronze axe should be Normal quality with 1 upgrade slot");
            if (items["log_normal"].upgradeSlotCount != 0)
                errors.Add("Logs should not have upgrade slots");
            if (!items.ContainsKey("relic_copper") || !items["relic_copper"].isSocketItem)
                errors.Add("Small copper relic should be a socket item");
            if (!items.ContainsKey("potion_attack") || items["potion_attack"].drinkDamageBonus != 1 || items["potion_attack"].drinkRounds != 5)
                errors.Add("Attack potion should add 1 damage for 5 swings");

            foreach (ItemDefinition item in items.Values)
            {
                if (item.displayName == "Cod" || item.id == "cod" || item.id == "fish_cod")
                    errors.Add("Cod must not exist");
                if (item.defaultQuality != ItemQuality.Normal)
                    errors.Add(item.id + " quality should start at Normal");
            }

            if (quests == null || quests.Count < 5 || quests[0].id != "oakshade_timber" || quests[0].requiredCount != 5)
                errors.Add("Oakshade Timber quest is missing");
            QuestDefinition bandits = quests != null ? quests.Find(quest => quest.id == "bandits_of_hillfort") : null;
            if (bandits == null || bandits.requiredKills != 3 || bandits.requiredMonsterId != "mon_goblin")
                errors.Add("Bandits of Hillfort should ask for 3 goblins");
            if (locations == null || locations.Count != 4 || locations[0].id != "millbrook" || locations[3].id != "hillfort")
                errors.Add("Starter settlements should be Millbrook, Oakshade, Riverwatch, and Hillfort");

            var builder = new StringBuilder();
            builder.AppendLine(errors.Count == 0 ? "PASS" : "FAIL");
            builder.AppendLine("items=" + items.Count);
            builder.AppendLine("actions=" + actions.Count);
            builder.AppendLine("monsters=" + monsters.Count);
            builder.AppendLine("quests=" + (quests != null ? quests.Count : 0));
            builder.AppendLine("locations=" + (locations != null ? locations.Count : 0));
            for (int i = 0; i < errors.Count; i++)
                builder.AppendLine("error=" + errors[i]);
            return builder.ToString();
        }

        static void Expect(Dictionary<string, ActionDefinition> actions, string id, string name, int level, float xp, string outputId, List<string> errors, params string[] inputIds)
        {
            if (!actions.TryGetValue(id, out ActionDefinition action))
            {
                errors.Add("Missing action " + id);
                return;
            }

            if (action.displayName != name)
                errors.Add(id + " name is " + action.displayName + ", expected " + name);
            if (action.levelRequirement != level)
                errors.Add(id + " level is " + action.levelRequirement);
            if (Mathf.Abs(action.baseXp - xp) > 0.01f)
                errors.Add(id + " xp is " + action.baseXp);
            if (action.primaryOutputs.Count != 1 || action.primaryOutputs[0].item == null || action.primaryOutputs[0].item.id != outputId)
                errors.Add(id + " output should be " + outputId);
            if (action.inputs.Count != inputIds.Length)
                errors.Add(id + " input count is " + action.inputs.Count);

            for (int i = 0; i < inputIds.Length && i < action.inputs.Count; i++)
            {
                if (action.inputs[i].item == null || action.inputs[i].item.id != inputIds[i])
                    errors.Add(id + " input " + i + " should be " + inputIds[i]);
            }
        }

        static void CheckDrops(string owner, List<SecondaryDrop> drops, List<string> errors)
        {
            if (drops == null)
                return;

            for (int i = 0; i < drops.Count; i++)
            {
                SecondaryDrop drop = drops[i];
                if (drop.item == null)
                    errors.Add(owner + " drop " + i + " has no item");
                if (!ActionDefinition.ChanceIsInsideTier(drop.tier, drop.chancePercent))
                    errors.Add(owner + " drop " + drop.tier + " at " + drop.chancePercent + "% is outside the tier");
            }
        }

        static ItemDefinition Item(string file, string id, string displayName, ItemCategory category, string skillId, int baseValue, string examine, string biome = "")
        {
            return WriteItem(file, id, displayName, category, skillId, baseValue, examine, biome, 0, 0f, 0);
        }

        static ItemDefinition Food(string id, string displayName, int baseValue, int heal, string examine)
        {
            ItemDefinition item = WriteItem(id, id, displayName, ItemCategory.Food, SkillIds.Cooking, baseValue, examine, "", heal, 0f, 0);
            return item;
        }

        static ItemDefinition Tool(string id, string displayName, int baseValue, string examine, string skillId, float speedBonus = 0.05f)
        {
            return WriteItem(id, id, displayName, id == "tool_bronze_dagger" ? ItemCategory.Equipment : ItemCategory.Tool, skillId, baseValue, examine, "", 0, speedBonus, 1);
        }

        static ItemDefinition WriteItem(string file, string id, string displayName, ItemCategory category, string skillId, int baseValue, string examine, string biome, int heal, float toolSpeed, int slots)
        {
            string path = ItemFolder + "/" + file + ".asset";
            ItemDefinition item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ItemDefinition>();
                AssetDatabase.CreateAsset(item, path);
            }

            item.id = id;
            item.displayName = displayName;
            item.examineText = examine;
            item.category = category;
            item.defaultQuality = ItemQuality.Normal;
            item.upgradeSlotCount = slots;
            item.upgradeSlotKinds = slots > 0
                ? new[] { UpgradeSlotKind.Relic, UpgradeSlotKind.Talisman }
                : new UpgradeSlotKind[0];
            item.tradeable = true;
            item.sourceSkillId = skillId;
            item.sourceBiome = biome;
            item.baseValue = baseValue;
            item.healAmount = heal;
            item.toolSpeedBonus = toolSpeed;
            item.startingRefinement = 0;
            item.canBeNamed = false;
            item.enchantmentId = "";
            EditorUtility.SetDirty(item);
            return item;
        }

        static ActionDefinition Action(string id, string displayName, string skillId, int level, float xp, string[] biomes, ItemAmount output, SecondaryDrop[] drops, List<ItemAmount> inputs = null)
        {
            string path = ActionFolder + "/" + id + ".asset";
            ActionDefinition action = AssetDatabase.LoadAssetAtPath<ActionDefinition>(path);
            if (action == null)
            {
                action = ScriptableObject.CreateInstance<ActionDefinition>();
                AssetDatabase.CreateAsset(action, path);
            }

            action.id = id;
            action.displayName = displayName;
            action.skillId = skillId;
            action.levelRequirement = level;
            action.baseTimeSeconds = BaseTime(level);
            action.baseXp = xp;
            action.masteryXp = xp;
            action.inputs = inputs ?? new List<ItemAmount>();
            action.primaryOutputs = new List<ItemAmount> { output };
            action.secondaryDrops = new List<SecondaryDrop>(drops);
            action.speedPenaltyUntilMastery = level > 1;
            action.estateOnly = false;
            action.clearsPlot = false;
            action.biomeTags = new List<string>(biomes);
            action.eraTags = new List<string> { "Present" };
            EditorUtility.SetDirty(action);
            return action;
        }

        static ActionDefinition Cook(string id, string displayName, int level, float xp, ItemDefinition input, ItemDefinition output, SecondaryDrop[] drops)
        {
            return Action(id, displayName, SkillIds.Cooking, level, xp, new[] { "Settlements" }, Output(output), drops, Inputs(input));
        }

        static MonsterDefinition Monster(string id, string displayName, int combatLevel, int combatMin, int combatMax, int hitpoints, int attack, int defence, float meleeXp, string biome, SecondaryDrop[] drops)
        {
            string path = MonsterFolder + "/" + id + ".asset";
            MonsterDefinition monster = AssetDatabase.LoadAssetAtPath<MonsterDefinition>(path);
            if (monster == null)
            {
                monster = ScriptableObject.CreateInstance<MonsterDefinition>();
                AssetDatabase.CreateAsset(monster, path);
            }

            monster.id = id;
            monster.displayName = displayName;
            monster.combatLevel = combatLevel;
            monster.combatLevelMin = combatMin;
            monster.combatLevelMax = combatMax;
            monster.hitpoints = hitpoints;
            monster.attack = attack;
            monster.defence = defence;
            monster.attackIntervalSeconds = 3f;
            monster.meleeXp = meleeXp;
            monster.biomeNote = biome;
            monster.drops = new List<SecondaryDrop>(drops);
            EditorUtility.SetDirty(monster);
            return monster;
        }

        static float BaseTime(int level)
        {
            if (level <= 1)
                return 3f;
            if (level <= 5)
                return 3.2f;
            if (level <= 10)
                return 3.5f;
            return 4f;
        }

        static ItemAmount Output(ItemDefinition item)
        {
            return new ItemAmount { item = item, quantity = 1 };
        }

        static List<ItemAmount> Inputs(params ItemDefinition[] items)
        {
            var list = new List<ItemAmount>();
            for (int i = 0; i < items.Length; i++)
                list.Add(new ItemAmount { item = items[i], quantity = 1 });
            return list;
        }

        static SecondaryDrop Drop(ItemDefinition item, DropTier tier, float chance, string note, int quantity = 1)
        {
            return new SecondaryDrop
            {
                item = item,
                quantity = quantity,
                tier = tier,
                chancePercent = chance,
                note = note
            };
        }

        static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + child))
                AssetDatabase.CreateFolder(parent, child);
        }
    }
}
