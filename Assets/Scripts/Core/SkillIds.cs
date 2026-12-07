namespace IdleEras.Core
{
    /// <summary>
    /// Skill ids match the names in Design/skills.md. Gearsets are keyed by these ids.
    /// </summary>
    public static class SkillIds
    {
        public const string Woodcutting = "Woodcutting";
        public const string Mining = "Mining";
        public const string Fishing = "Fishing";
        public const string Farming = "Farming";
        public const string Beastmastery = "Beastmastery";
        public const string Foraging = "Foraging";
        public const string Husbandry = "Husbandry";

        public const string Fletching = "Fletching";
        public const string Blacksmithing = "Blacksmithing";
        public const string Woodworking = "Woodworking";
        public const string Cooking = "Cooking";
        public const string Tailoring = "Tailoring";
        public const string Construction = "Construction";
        public const string Runecrafting = "Runecrafting";
        public const string Herblore = "Herblore";
        public const string Jewelrycraft = "Jewelrycraft";
        public const string Enchanting = "Enchanting";
        public const string Thieving = "Thieving";

        public const string Melee = "Melee";
        public const string Magic = "Magic";
        public const string Ranged = "Ranged";
        public const string Defence = "Defence";
        public const string Hitpoints = "Hitpoints";
        public const string Slayer = "Slayer";
        public const string Prayer = "Prayer";

        public const string Agility = "Agility";
        public const string Survival = "Survival";
        public const string Sailing = "Sailing";
        public const string Expedition = "Expedition";
        public const string Astrology = "Astrology";

        public static readonly string[] All =
        {
            Woodcutting, Mining, Fishing, Farming, Beastmastery, Foraging, Husbandry,
            Fletching, Blacksmithing, Woodworking, Cooking, Tailoring, Construction,
            Runecrafting, Herblore, Jewelrycraft, Enchanting, Thieving,
            Melee, Magic, Ranged, Defence, Hitpoints, Slayer, Prayer,
            Agility, Survival, Sailing, Expedition, Astrology
        };
    }
}
