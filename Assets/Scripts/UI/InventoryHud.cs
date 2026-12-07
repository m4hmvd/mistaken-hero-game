using EinabMan.Items;
using EinabMan.Player;
using UnityEngine;
using UnityEngine.UI;

namespace EinabMan.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerHealth))]
    // The inventory (bag) screen: press I to open it, Up/Down or click to choose an item, H to eat a healing jujube, Enter to enlarge a map.
    internal sealed class InventoryHud : MonoBehaviour
    {
        // How many rows fit on screen, and the colours used.
        private const int VisibleRows = 7;
        private static readonly Color Plum = new Color32(35, 27, 46, 255);
        private static readonly Color Maroon = new Color32(106, 42, 60, 255);
        private static readonly Color Row = new Color32(57, 42, 66, 255);
        private static readonly Color Ink = new Color32(48, 33, 45, 255);
        private static readonly Color Gold = new Color32(255, 197, 110, 255);
        private static readonly Color Cream = new Color32(246, 227, 187, 255);

        // The rows and labels of the list (created in code).
        private readonly Image[] rows = new Image[VisibleRows];
        private readonly Text[] rowNames = new Text[VisibleRows];
        private readonly Text[] rowCounts = new Text[VisibleRows];
        private readonly Image[] rowIcons = new Image[VisibleRows];
        private readonly Text[] mapLabels = new Text[3];

        // The player's parts, the screen's parts and what is selected.
        private PlayerHealth player;
        private PlayerController movement;
        private PlayerAbilities abilities;
        private GameObject inventoryCanvas;
        private GameObject panel;
        private GameObject route;
        private Text badge, title, description, footer, listPosition;
        private Image preview;
        private Font font;
        private Sprite plate;
        private int selected;
        private int firstRow;
        private bool expanded;
        private bool hasMap;

        // When the player appears: build the screen (if needed) and listen for changes to the bag.
        private void OnEnable()
        {
            player = GetComponent<PlayerHealth>();
            movement = GetComponent<PlayerController>();
            abilities = GetComponent<PlayerAbilities>();

            // Unity can restore the canvas without the readonly row references after a script reload.
            if (!inventoryCanvas || !rows[0])
            {
                if (inventoryCanvas)
                {
                    inventoryCanvas.SetActive(false);
                    Destroy(inventoryCanvas);
                }

                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                var hud = FindObjectOfType<EinabHud>();
                plate = hud ? hud.InteractionPlate : null;
                BuildHud();
            }

            PlayerInventory.Changed += Refresh;
            Refresh();
        }

        // When switched off: stop listening and hide the screen.
        private void OnDisable()
        {
            PlayerInventory.Changed -= Refresh;
            if (panel) panel.SetActive(false);
            if (inventoryCanvas) inventoryCanvas.SetActive(false);
        }

        // Remove the screen when the player is removed.
        private void OnDestroy()
        {
            if (inventoryCanvas) Destroy(inventoryCanvas);
        }

        // Every frame: hide during pauses/knockouts, and handle the I, H, Enter, arrow keys and mouse clicks.
        private void Update()
        {
            // Movement is briefly switched off during an Air Dash; that should not hide or close the bag.
            bool canMove = !movement || movement.isActiveAndEnabled || (abilities && abilities.IsDashing);
            bool available = !GameMenus.BlocksGameplay && !player.IsKnockedOut && canMove;
            inventoryCanvas.SetActive(available);
            if (!available)
            {
                if (panel.activeSelf) SetOpen(false);
                return;
            }

            if (Input.GetKeyDown(KeyCode.I)) SetOpen(!panel.activeSelf);
            if (Input.GetKeyDown(KeyCode.H))
            {
                if (!PlayerInventory.TryUseHealingFruit(player) && panel.activeSelf)
                    footer.text = PlayerInventory.HealingCount == 0 ? "No healing jujubes in the bag." : "Health is already full.";
            }
            if (!panel.activeSelf) return;

            if (hasMap && Input.GetKeyDown(KeyCode.Return))
            {
                expanded = !expanded;
                Refresh();
            }
            if (Input.GetKeyDown(KeyCode.UpArrow)) Select(selected - 1);
            if (Input.GetKeyDown(KeyCode.DownArrow)) Select(selected + 1);
            for (int row = 0; row < VisibleRows; row++)
            {
                if (Input.GetMouseButtonDown(0) && rows[row].gameObject.activeSelf &&
                    RectTransformUtility.RectangleContainsScreenPoint(rows[row].rectTransform, Input.mousePosition))
                    Select(firstRow + row);
            }
        }

        // Opens or closes the bag.
        private void SetOpen(bool open)
        {
            panel.SetActive(open);
            expanded = false;
            Refresh();
        }

        // Selects an item and scrolls the list so it stays visible.
        private void Select(int index)
        {
            selected = Mathf.Clamp(index, 0, PlayerInventory.Entries.Count + 1);
            expanded = false;
            if (selected < firstRow) firstRow = selected;
            if (selected >= firstRow + VisibleRows) firstRow = selected - VisibleRows + 1;
            Refresh();
        }

        // Redraws the list and the details of the selected item.
        private void Refresh()
        {
            if (!badge) return;
            badge.text = panel.activeSelf ? "CLOSE BAG" : "INVENTORY";
            int itemCount = PlayerInventory.Entries.Count + 2;
            selected = Mathf.Min(selected, itemCount - 1);
            firstRow = Mathf.Clamp(firstRow, 0, Mathf.Max(0, itemCount - VisibleRows));
            for (int row = 0; row < VisibleRows; row++)
            {
                int index = firstRow + row;
                rows[row].gameObject.SetActive(index < itemCount);
                if (index >= itemCount) continue;

                GetItem(index, out string name, out _, out Sprite icon, out _, out int count);
                rows[row].color = index == selected ? Maroon : Row;
                rowNames[row].text = name;
                rowCounts[row].text = $"x{count}";
                SetSprite(rowIcons[row], icon);
            }
            listPosition.text = $"{selected + 1} / {itemCount}";
            GetItem(selected, out string selectedName, out string note, out Sprite selectedIcon, out Sprite artwork, out _);
            title.text = selectedName;
            description.text = note;
            bool showRoute = !artwork && ShowRoute(selectedName);
            hasMap = artwork || showRoute;
            description.enabled = !(hasMap && expanded);
            route.SetActive(showRoute);
            route.transform.localScale = expanded && showRoute ? new Vector3(1f, 1.66f, 1f) : Vector3.one;
            preview.rectTransform.sizeDelta = new Vector2(474, expanded && artwork ? 282 : 172);
            SetSprite(preview, showRoute ? null : artwork ? artwork : selectedIcon);
            string mapControl = hasMap ? (expanded ? "     Enter  Item details" : "     Enter  Enlarge map") : "";
            footer.text = "UP / DOWN or click to select     H  Heal     I  Close" + mapControl;
        }

        // Gets the details of the item at a position. The first two rows are always healing jujubes and jujube bunches.
        private static void GetItem(int index, out string name, out string note, out Sprite icon, out Sprite artwork, out int count)
        {
            artwork = null;
            if (index == 0)
            {
                name = "Healing jujube";
                note = "Heals on pickup when injured. At full health it goes in your bag. Press H to eat a stored jujube.";
                icon = PlayerInventory.HealingIcon;
                count = PlayerInventory.HealingCount;
                return;
            }
            if (index == 1)
            {
                name = "Jujube bunches";
                note = "Optional collectibles found while exploring.";
                icon = PlayerInventory.BunchIcon;
                count = PlayerInventory.JujubeBunches;
                return;
            }

            var entry = PlayerInventory.Entries[index - 2];
            name = entry.Name;
            note = entry.Description;
            icon = entry.Icon;
            artwork = entry.Preview;
            count = entry.Count;
        }

        // For the two route items, fills in the 3 stop names on the little map. Returns false for other items.
        private bool ShowRoute(string name)
        {
            switch (name)
            {
                case PlayerInventory.WarehouseAddress:
                    mapLabels[0].text = "Market\nstreet";
                    mapLabels[1].text = "Warehouse\ngate";
                    mapLabels[2].text = "Loading\ndock";
                    return true;
                case PlayerInventory.RooftopSlip:
                    mapLabels[0].text = "Freight\nexit";
                    mapLabels[1].text = "Rooftop\nrelays";
                    mapLabels[2].text = "Tower\nshutter";
                    return true;
                default:
                    return false;
            }
        }

        // Builds the whole inventory screen in code (badge, panel, list rows, preview, map and footer).
        private void BuildHud()
        {
            inventoryCanvas = new GameObject("Inventory HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            Canvas canvas = inventoryCanvas.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 9;
            CanvasScaler scaler = inventoryCanvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            Transform root = inventoryCanvas.transform;
            var tab = Box("Inventory shortcut", root, new Rect(22, 22, 180, 38), plate ? Color.white : Plum);
            tab.sprite = plate;
            var key = Box("Keycap", tab.transform, new Rect(7, 5, 23, 28), Gold);
            Label("I", key.transform, new Rect(0, 0, 23, 28), 17, Ink, TextAnchor.MiddleCenter, true);
            badge = Label("Inventory shortcut text", tab.transform, new Rect(40, 0, 129, 37), 14, Cream, bold: true);

            var frame = Box("Inventory panel", root, new Rect(-432, -254, 864, 508), Gold);
            frame.rectTransform.anchorMin = frame.rectTransform.anchorMax = new Vector2(.5f, .5f);
            frame.rectTransform.anchoredPosition = new Vector2(-432, -254);
            panel = frame.gameObject;
            Transform surface = Box("Plum backing", frame.transform, new Rect(3, 3, 858, 502), Plum).transform;
            Transform header = Box("Header", surface, new Rect(0, 442, 858, 60), Maroon).transform;
            Label("INVENTORY", header, new Rect(22, 0, 470, 60), 29, Cream, bold: true);
            Label("EINAB MAN", header, new Rect(620, 0, 214, 60), 15, Gold, TextAnchor.MiddleRight, true);
            Box("Header trim", surface, new Rect(0, 440, 858, 2), Gold);

            Label("ITEMS", surface, new Rect(20, 391, 190, 35), 14, Gold, bold: true);
            listPosition = Label("Item position", surface, new Rect(239, 391, 55, 35), 14, Cream, TextAnchor.MiddleRight);
            for (int row = 0; row < VisibleRows; row++)
            {
                rows[row] = Box("Item row", surface, new Rect(20, 350 - row * 48, 276, 43), Row);
                Transform content = rows[row].transform;
                rowIcons[row] = Box("Item icon", content, new Rect(8, 6, 31, 31), Color.white);
                rowNames[row] = Label("Item name", content, new Rect(45, 0, 185, 43), 15, Cream);
                rowCounts[row] = Label("Stack count", content, new Rect(225, 0, 40, 43), 15, Gold, TextAnchor.MiddleRight, true);
            }

            Transform paper = Box("Item docket", surface, new Rect(316, 62, 522, 361), Cream).transform;
            Transform docket = Box("Docket heading", paper, new Rect(0, 308, 522, 53), Maroon).transform;
            title = Label("Selected item name", docket, new Rect(20, 0, 480, 53), 23, Cream, bold: true);
            description = Label("Item description", paper, new Rect(21, 190, 480, 102), 18, Ink, TextAnchor.UpperLeft);
            preview = Box("Document preview", paper, new Rect(24, 12, 474, 172), Color.white);
            route = Box("Route map", paper, new Rect(20, 18, 482, 157), new Color32(231, 204, 156, 255)).gameObject;
            Label("ROUTE MAP", route.transform, new Rect(12, 112, 458, 34), 17, Ink, TextAnchor.MiddleCenter, true);
            Box("Route path", route.transform, new Rect(84, 87, 315, 3), Maroon);
            for (int stop = 0; stop < mapLabels.Length; stop++)
            {
                int x = 84 + 157 * stop;
                Box("Route marker", route.transform, new Rect(x - 6, 82, 12, 12), Maroon);
                mapLabels[stop] = Label("Landmark", route.transform, new Rect(x - 72, 16, 144, 54),
                    16, Ink, TextAnchor.UpperCenter, true);
            }

            footer = Label("Controls", surface, new Rect(20, 11, 818, 35), 15, Cream);
            panel.SetActive(false);
        }

        // Shows a picture in a box (hides the box when there is no picture).
        private static void SetSprite(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.enabled = sprite;
            image.preserveAspect = true;
        }

        // Creates one coloured box.
        private static Image Box(string name, Transform parent, Rect bounds, Color color)
        {
            var box = new GameObject(name, typeof(RectTransform), typeof(Image));
            Position(box.GetComponent<RectTransform>(), parent, bounds);
            Image image = box.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        // Creates one text label.
        private Text Label(string text, Transform parent, Rect bounds, int size, Color color,
            TextAnchor alignment = TextAnchor.MiddleLeft, bool bold = false)
        {
            var element = new GameObject(text, typeof(RectTransform), typeof(Text));
            Position(element.GetComponent<RectTransform>(), parent, bounds);
            Text label = element.GetComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.alignment = alignment;
            label.color = color;
            label.raycastTarget = false;
            label.supportRichText = false;
            label.text = text;
            return label;
        }

        // Places a UI element inside its parent using a rectangle.
        private static void Position(RectTransform element, Transform parent, Rect bounds)
        {
            element.SetParent(parent, false);
            element.anchorMin = element.anchorMax = element.pivot = Vector2.zero;
            element.anchoredPosition = bounds.position;
            element.sizeDelta = bounds.size;
        }
    }
}
