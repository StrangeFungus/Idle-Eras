using System.Collections.Generic;
using IdleEras.Combat;
using IdleEras.Items;
using IdleEras.Quests;
using IdleEras.Skills;
using IdleEras.World;
using UnityEngine;

namespace IdleEras.Core
{
    /// <summary>
    /// Lookup of items, actions, and monsters by id.
    /// </summary>
    public class ContentDatabase
    {
        readonly Dictionary<string, ItemDefinition> items = new Dictionary<string, ItemDefinition>();
        readonly Dictionary<string, ActionDefinition> actions = new Dictionary<string, ActionDefinition>();
        readonly Dictionary<string, MonsterDefinition> monsters = new Dictionary<string, MonsterDefinition>();
        readonly Dictionary<string, QuestDefinition> quests = new Dictionary<string, QuestDefinition>();
        readonly Dictionary<string, LocationDefinition> locations = new Dictionary<string, LocationDefinition>();
        readonly List<ActionDefinition> actionList = new List<ActionDefinition>();
        readonly List<MonsterDefinition> monsterList = new List<MonsterDefinition>();
        readonly List<QuestDefinition> questList = new List<QuestDefinition>();
        readonly List<LocationDefinition> locationList = new List<LocationDefinition>();

        public IReadOnlyList<ActionDefinition> Actions => actionList;
        public IReadOnlyList<MonsterDefinition> Monsters => monsterList;
        public IReadOnlyList<QuestDefinition> Quests => questList;
        public IReadOnlyList<LocationDefinition> Locations => locationList;

        public static ContentDatabase LoadRuntime()
        {
            ContentCatalog catalog = Resources.Load<ContentCatalog>("StarterCatalog");
            if (catalog == null)
                return new ContentDatabase();

            return FromCatalog(catalog);
        }

        public static ContentDatabase FromCatalog(ContentCatalog catalog)
        {
            var database = new ContentDatabase();
            if (catalog == null)
                return database;

            database.AddItems(catalog.items);
            database.AddActions(catalog.actions);
            database.AddMonsters(catalog.monsters);
            database.AddQuests(catalog.quests);
            database.AddLocations(catalog.locations);
            return database;
        }

        public void AddItems(IEnumerable<ItemDefinition> source)
        {
            if (source == null)
                return;

            foreach (ItemDefinition item in source)
            {
                if (item == null || string.IsNullOrEmpty(item.id))
                    continue;
                items[item.id] = item;
            }
        }

        public void AddActions(IEnumerable<ActionDefinition> source)
        {
            if (source == null)
                return;

            foreach (ActionDefinition action in source)
            {
                if (action == null || string.IsNullOrEmpty(action.id))
                    continue;
                if (!actions.ContainsKey(action.id))
                    actionList.Add(action);
                actions[action.id] = action;
            }
        }

        public void AddMonsters(IEnumerable<MonsterDefinition> source)
        {
            if (source == null)
                return;

            foreach (MonsterDefinition monster in source)
            {
                if (monster == null || string.IsNullOrEmpty(monster.id))
                    continue;
                if (!monsters.ContainsKey(monster.id))
                    monsterList.Add(monster);
                monsters[monster.id] = monster;
            }
        }

        public void AddQuests(IEnumerable<QuestDefinition> source)
        {
            if (source == null)
                return;

            foreach (QuestDefinition quest in source)
            {
                if (quest == null || string.IsNullOrEmpty(quest.id))
                    continue;
                if (!quests.ContainsKey(quest.id))
                    questList.Add(quest);
                quests[quest.id] = quest;
            }
        }

        public void AddLocations(IEnumerable<LocationDefinition> source)
        {
            if (source == null)
                return;

            foreach (LocationDefinition location in source)
            {
                if (location == null || string.IsNullOrEmpty(location.id))
                    continue;
                if (!locations.ContainsKey(location.id))
                    locationList.Add(location);
                locations[location.id] = location;
            }
        }

        public LocationDefinition GetLocation(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            locations.TryGetValue(id, out LocationDefinition location);
            return location;
        }

        public QuestDefinition GetQuest(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            quests.TryGetValue(id, out QuestDefinition quest);
            return quest;
        }

        public ItemDefinition GetItem(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            items.TryGetValue(id, out ItemDefinition item);
            return item;
        }

        public ActionDefinition GetAction(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            actions.TryGetValue(id, out ActionDefinition action);
            return action;
        }

        public MonsterDefinition GetMonster(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            monsters.TryGetValue(id, out MonsterDefinition monster);
            return monster;
        }

        public int ItemValue(string id)
        {
            ItemDefinition item = GetItem(id);
            return item != null ? item.baseValue : 0;
        }
    }
}
