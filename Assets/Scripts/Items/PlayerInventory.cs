using System;
using System.Collections.Generic;
using EinabMan.Player;
using UnityEngine;

namespace EinabMan.Items
{
    public static class PlayerInventory
    {
        public const string WarehouseAddress = "Fares Warehouse Address";
        public const string RooftopSlip = "Rooftop Delivery Slip";
        public const string ResearchCase = "Sealed Research Case";

        public sealed class Entry
        {
            public string Name { get; }
            public string Description { get; }
            public Sprite Icon { get; }
            public Sprite Preview { get; }
            public int Count { get; internal set; }

            internal Entry(string name, string description, Sprite icon, Sprite preview)
            {
                Name = name;
                Description = description;
                Icon = icon;
                Preview = preview;
                Count = 1;
            }
        }

        private static readonly Queue<int> healingFruit = new Queue<int>();
        private static readonly List<Entry> entries = new List<Entry>();

        public static int HealingCount => healingFruit.Count;
        public static int JujubeBunches { get; private set; }
        public static Sprite HealingIcon { get; private set; }
        public static Sprite BunchIcon { get; private set; }
        public static IReadOnlyList<Entry> Entries => entries;

        public static event Action Changed;

        public static void StoreHealingFruit(int health, Sprite icon)
        {
            if (health <= 0) return;
            healingFruit.Enqueue(health);
            if (icon) HealingIcon = icon;
            Changed?.Invoke();
        }

        public static bool TryUseHealingFruit(PlayerHealth player)
        {
            if (!player || healingFruit.Count == 0 || !player.TryHeal(healingFruit.Peek())) return false;
            healingFruit.Dequeue();
            Changed?.Invoke();
            return true;
        }

        public static void CollectBunch(Sprite icon)
        {
            JujubeBunches++;
            if (icon) BunchIcon = icon;
            Changed?.Invoke();
        }

        public static void CollectStoryItem(string name, Sprite icon = null, Sprite preview = null, string description = null)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            name = name.Trim();
            if (entries.Exists(entry => string.Equals(entry.Name, name, StringComparison.OrdinalIgnoreCase))) return;

            entries.Add(new Entry(name, string.IsNullOrWhiteSpace(description) ? Describe(name) : description, icon, preview));
            Changed?.Invoke();
        }

        public static void RecordInstantPickup(string name, string description, Sprite icon)
        {
            Entry entry = entries.Find(item => item.Name == name);
            if (entry == null) entries.Add(new Entry(name, description, icon, null));
            else entry.Count++;
            Changed?.Invoke();
        }

        private static string Describe(string name) => name switch
        {
            WarehouseAddress => "Salma's lead points to Fares's food warehouse. Follow the market street east to the loading dock.",
            RooftopSlip => "The delivery slip points to the rooftop storage tower. Start at the freight exit and follow the relay stations to the tower shutter.",
            ResearchCase => "The research case recovered from Tamer's storage tower.",
            "Marked Parcel" => "A marked parcel recovered from the rooftops.",
            "Shipping Dossier" => "Shipping records collected during the pursuit.",
            "Market Delivery Record" => "A delivery record linking the shipments to the market.",
            _ => "Collected during the investigation."
        };

        public static void Reset()
        {
            healingFruit.Clear();
            entries.Clear();
            JujubeBunches = 0;
            HealingIcon = null;
            BunchIcon = null;
            Changed?.Invoke();
        }
    }
}
