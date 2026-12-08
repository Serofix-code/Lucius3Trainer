using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Lucius3Trainer
{
    internal static class Items
    {
        public class Entry
        {
            public string Id;        // the name the game loads it by
            public string Name;
            public string Info = "";
            public Sprite Icon;
            public bool Loaded;
        }

        // Every prefab in the game's Resources/Items folder
        static readonly string[] Ids =
        {
            "item_ravenheart", "item_notebook", "item_bobblehead", "item_money20",
            "item_coinfirst", "item_coin2", "item_coin3", "item_coin4",
            "item_keys", "item_keys_cellardoor", "item_crowbar", "item_cutters", "item_screwdriver", "item_wrench", "item_dagger",
            "item_camera", "item_polaroids", "item_batteries", "item_processor", "item_oil_filter", "item_t12c3",
            "item_whiskey_bottle", "item_milk_bottle", "item_worm", "item_fish", "item_guts", "item_purse",
            "item_mayors_schedule", "item_freemansletter", "item_jackson_notepad", "item_jackson_dirt", "item_stampspolicestation",
        };

        static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            { "item_ravenheart", "Raven heart" }, { "item_money20", "20 dollars" },
            { "item_coinfirst", "First coin" }, { "item_coin2", "Second coin" }, { "item_coin3", "Third coin" }, { "item_coin4", "Fourth coin" },
            { "item_keys_cellardoor", "Cellar door keys" }, { "item_freemansletter", "Freeman's letter" }, { "item_mayors_schedule", "Mayor's schedule" },
            { "item_stampspolicestation", "Police station stamps" }, { "item_oil_filter", "Oil filter" },
            { "item_whiskey_bottle", "Whiskey bottle" }, { "item_milk_bottle", "Milk bottle" },
        };

        public static readonly List<Entry> All = Ids.Select(id => new Entry { Id = id, Name = NameOf(id) }).ToList();

        public static string NameOf(string id)
        {
            string name;
            return id != null && Names.TryGetValue(id.ToLowerInvariant(), out name) ? name : Util.Pretty(id);
        }

        // Hints hold names like "Item_Wrench" or only "Wrench"
        public static Entry Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            id = id.ToLowerInvariant().Split(' ')[0];
            return All.Find(e => e.Id == id) ?? All.Find(e => e.Id == "item_" + id);
        }

        // Icons and texts load one per frame, so opening the tab does not stutter
        public static void LoadNext()
        {
            var e = All.Find(x => !x.Loaded);
            if (e == null) return;
            e.Loaded = true;
            Util.Try("Load " + e.Id, () =>
            {
                e.Icon = Resources.Load<Sprite>("Icons/" + e.Id.Replace("item_", "ico_"));
                var prefab = Resources.Load<GameObject>("Items/" + e.Id);
                var item = prefab ? prefab.GetComponent<Item>() : null;
                if (item) e.Info = Util.Tr(item.InventoryDescription).Replace("*", "").Replace("+", "").Replace("\n", " ");
            });
        }

        static Inventory Bag => Util.InGame ? Player.Get.inventory : null;

        public static int Count(Entry e) => Bag ? Bag.InventoryItems.Count(i => i && i.name.ToLowerInvariant() == e.Id) : 0;

        // The game's own AddToInventory also counts towards achievements, switches the camera and sends
        // statistics. This only does the part that puts the item in the bag.
        public static bool Give(Entry e, bool quiet = false)
        {
            var bag = Bag;
            if (!bag || !InventoryHolder.Get) { TrainerBehaviour.Toast("Load a game first"); return false; }
            var prefab = Resources.Load<GameObject>("Items/" + e.Id);
            if (!prefab) { TrainerBehaviour.Toast("The game has no " + e.Name); return false; }

            var go = (GameObject)Object.Instantiate(prefab, Vector3.zero, Quaternion.identity, InventoryHolder.Get.transform);
            go.name = prefab.name;
            go.SetActive(false);
            go.transform.localPosition = Vector3.zero;
            var item = go.GetComponent<Item>();
            bag.InventoryItems.Add(item);
            string key = go.name.ToLower();
            if (!bag.InventoryDictionary.ContainsKey(key)) bag.InventoryDictionary.Add(key, item);
            if (!bag.InventoryHUD) bag.SetSelectedItem(item);

            if (!quiet)
            {
                if (bag.a_NewItemToInventory && Audio.Get) Audio.Get.audiosource.PlayOneShot(bag.a_NewItemToInventory);
                TrainerBehaviour.Toast("Got " + e.Name);
                SaveBag();
            }
            return true;
        }

        public static void GiveMissing()
        {
            int n = All.Count(e => Count(e) == 0 && Give(e, true));
            if (n > 0) SaveBag();
            TrainerBehaviour.Toast(n == 0 ? "You already have everything" : "Got " + n + " items");
        }

        public static void Take(Entry e)
        {
            var bag = Bag;
            if (!bag) return;
            var item = bag.InventoryItems.Find(i => i && i.name.ToLowerInvariant() == e.Id);
            if (!item) return;
            bag.InventoryItems.Remove(item);
            string key = item.name.ToLower();
            var other = bag.InventoryItems.Find(i => i && i.name.ToLower() == key);
            if (other) bag.InventoryDictionary[key] = other; else bag.InventoryDictionary.Remove(key);
            bool selected = bag.SelectedItem == item;
            Object.Destroy(item.gameObject);
            if (selected)
            {
                bag.SelectedItem = null;
                bag.SelectedItemName = "";
                var next = bag.InventoryItems.LastOrDefault(i => i);
                if (next && !bag.InventoryHUD) bag.SetSelectedItem(next);
            }
            TrainerBehaviour.Toast("Removed " + e.Name);
            SaveBag();
        }

        public static bool Select(Entry e)
        {
            var bag = Bag;
            var item = bag ? bag.InventoryItems.Find(i => i && i.name.ToLowerInvariant() == e.Id) : null;
            if (item) bag.SetSelectedItem(item);
            return item;
        }

        public static void SaveBag()
        {
            if (SaveManager.Get && !Util.InCutscene) SaveManager.Get.Save("");
        }
    }
}
