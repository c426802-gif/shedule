using System.Collections;
using System.Reflection;
using Il2CppInterop.Runtime.Injection;
using S1API.Interaction;
using S1API.Items;
using UnityEngine;

namespace ExpandedProducts;

/// <summary>
/// Runs on the instantiated furniture copy, not on FurnitureCreator's temporary
/// source model. This keeps the S1API callback delegate attached to the live object.
/// </summary>
public sealed class V2InteractionRelay : MonoBehaviour
{
    public V2InteractionRelay(IntPtr ptr) : base(ptr) { }

    private void Start()
    {
        try
        {
            V2ProductionSystem.AttachRuntimePrompt(gameObject);
        }
        catch (Exception ex)
        {
            MelonLoader.MelonLogger.Error("[Expanded Products] V2 runtime prompt attachment failed: " + ex);
        }
    }
}

/// <summary>
/// Standalone local production loop for Chemistry Set V2. It owns its own prompt,
/// recipe list, ingredient checks, consumption, timer and output. It never calls
/// ChemistryStationRecipeBuilder or any vanilla Chemistry Station component.
/// </summary>
internal static class V2ProductionSystem
{
    private sealed class Recipe
    {
        public string Name = "";
        public string OutputId = "";
        public string OutputName = "";
        public (string Id, string Name, int Amount)[] Inputs = Array.Empty<(string, string, int)>();
        public float DurationSeconds = 15f;
    }

    private static readonly Recipe[] Recipes =
    {
        new Recipe
        {
            Name = "LSD — Blotter Batch", OutputId = "community.expandedproducts:lsd-product", OutputName = "LSD",
            Inputs = new[] { ("community.expandedproducts:pressed-substrate", "Pressed Substrate", 2), ("community.expandedproducts:lab-solvent", "Lab Solvent", 1), ("community.expandedproducts:catalyst-pack", "Catalyst Pack", 1) }
        },
        new Recipe
        {
            Name = "Ketamine — Powder Batch", OutputId = "community.expandedproducts:ketamine-product", OutputName = "Ketamine",
            Inputs = new[] { ("community.expandedproducts:lab-solvent", "Lab Solvent", 2), ("community.expandedproducts:pressed-substrate", "Pressed Substrate", 1), ("community.expandedproducts:catalyst-pack", "Catalyst Pack", 1) }
        },
        new Recipe
        {
            Name = "Heroin — Powder Batch", OutputId = "community.expandedproducts:heroin-product", OutputName = "Heroin",
            Inputs = new[] { ("community.expandedproducts:pressed-substrate", "Pressed Substrate", 2), ("community.expandedproducts:catalyst-pack", "Catalyst Pack", 2) }
        },
        new Recipe
        {
            Name = "Fentanyl — Powder Batch", OutputId = "community.expandedproducts:fentanyl-product", OutputName = "Fentanyl",
            Inputs = new[] { ("community.expandedproducts:lab-solvent", "Lab Solvent", 1), ("community.expandedproducts:pressed-substrate", "Pressed Substrate", 1), ("community.expandedproducts:catalyst-pack", "Catalyst Pack", 2) }
        }
    };

    private static bool _open;
    private static int _selected;
    private static bool _processing;
    private static float _finishAt;
    private static string _status = "Select a batch to view its requirements.";
    private const int BatchOutputQuantity = 10;
    private static string? _readyOutputId;
    private static string? _readyOutputName;
    private static int _readyOutputCount;
    private static bool _cursorWasVisible;
    private static CursorLockMode _previousLock;

    private static readonly Dictionary<string, int> InventorySnapshot = new(StringComparer.OrdinalIgnoreCase);
    // Supplies transferred into the V2 bench remain stored there when the GUI closes.
    private static readonly Dictionary<string, int> Staged = new(StringComparer.OrdinalIgnoreCase);
    private static string? _draggingItemId;
    private static string? _draggingItemName;
    private static int _dragControlId;
    private static int _draggingQuantity;
    private static float _nextInventoryRefresh;
    private static object? _playerInventoryCache;
    private static bool _inventoryWarningLogged;
    private static bool _relayRegistered;
    private static bool _stylesReady;
    private static bool _drawFaulted;
    private static GUIStyle? _surfaceStyle;
    private static GUIStyle? _titleStyle, _subtitleStyle, _sectionStyle, _cardTitleStyle, _bodyStyle, _mutedStyle;
    private static GUIStyle? _tabStyle, _tabSelectedStyle, _primaryStyle, _secondaryStyle, _statusStyle, _slotValueStyle;

    public static void AttachInteractionRelay(GameObject model)
    {
        if (model == null) throw new ArgumentNullException(nameof(model));

        // Do not bind an InteractionPrompt delegate to FurnitureCreator's source
        // model: FurnitureCreator clones that model into its runtime furniture,
        // and managed callback delegates are not reliably preserved by cloning.
        // Instead, clone this tiny IL2CPP behaviour with the model and create the
        // prompt in Start() on the actual placed instance.
        if (!_relayRegistered)
        {
            ClassInjector.RegisterTypeInIl2Cpp<V2InteractionRelay>();
            _relayRegistered = true;
        }

        model.AddComponent<V2InteractionRelay>();
        MelonLoader.MelonLogger.Msg("[Expanded Products] V2 runtime interaction relay added to furniture model.");
    }

    internal static void AttachRuntimePrompt(GameObject placedModel)
    {
        if (placedModel == null) return;

        // Use a dedicated child target so FurnitureCreator's own buildable/move
        // interaction on the parent cannot conflict with this production prompt.
        var target = new GameObject("ExpandedProducts_V2_InteractionTarget");
        target.layer = placedModel.layer;
        target.transform.SetParent(placedModel.transform, false);
        target.transform.localPosition = new Vector3(0f, 0.68f, 0f);
        var collider = target.AddComponent<BoxCollider>();
        collider.size = new Vector3(1.95f, 1.45f, 1.05f);

        InteractionPrompt.CreateBuilder(target)
            .WithMessage("Use Chemistry Set V2")
            .WithDisplayLocation(collider)
            .WithRange(3.5f)
            .WithPriority(20)
            .OnHovered(() => { })
            .OnInteractionStarted(Open)
            .Build();
        MelonLoader.MelonLogger.Msg("[Expanded Products] V2 interaction prompt attached to placed furniture instance.");
    }

    private static void Open()
    {
        if (_open) return;
        _open = true;
        _drawFaulted = false;
        _status = _processing ? "A batch is already running." : "Drag supplies from your inventory panel into the matching bench slots.";
        RefreshInventorySnapshot();
        _cursorWasVisible = Cursor.visible;
        _previousLock = Cursor.lockState;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SetTyping(true);
        MelonLoader.MelonLogger.Msg("[Expanded Products] V2 interface opened from interaction prompt.");
    }

    public static void Shutdown() => Close();

    private static void Close()
    {
        _open = false;
        _draggingItemId = null;
        _draggingItemName = null;
        _dragControlId = 0;
        _draggingQuantity = 0;
        Cursor.lockState = _previousLock;
        Cursor.visible = _cursorWasVisible;
        SetTyping(false);
    }

    public static void Tick()
    {
        if (_open)
        {
            // The game can re-lock the pointer during its own input update.
            if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
            if (!Cursor.visible) Cursor.visible = true;
            SetTyping(true);
            if (Time.realtimeSinceStartup >= _nextInventoryRefresh) RefreshInventorySnapshot();
        }
        if (!_processing || Time.realtimeSinceStartup < _finishAt) return;
        _processing = false;
        try
        {
            var recipe = Recipes[_selected];
            if (ItemManager.GetDefinition(recipe.OutputId) == null)
                throw new InvalidOperationException("The output item is not registered: " + recipe.OutputId);
            _readyOutputId = recipe.OutputId;
            _readyOutputName = recipe.OutputName;
            _readyOutputCount = BatchOutputQuantity;
            _status = "Batch complete. Collect your " + BatchOutputQuantity + " " + recipe.OutputName + " from this screen.";
            V2BenchSave.Current?.SetReadyOutput(_readyOutputId, _readyOutputName, _readyOutputCount);
            MelonLoader.MelonLogger.Msg("[Expanded Products] V2 completed its independent batch: " + recipe.OutputName + " x" + BatchOutputQuantity);
        }
        catch (Exception ex)
        {
            _status = "Batch finished, but output failed: " + ex.Message;
            MelonLoader.MelonLogger.Error("[Expanded Products] V2 output failed: " + ex);
        }
    }

    public static void DrawInterface()
    {
        if (!_open || _drawFaulted) return;

        EnsureStyles();
        float scale = Mathf.Clamp(Mathf.Min(Screen.width / 1160f, Screen.height / 760f), 0.68f, 1.0f);
        float width = 900f * scale;
        float height = 560f * scale;
        float x = (Screen.width - width) * 0.5f;
        float y = (Screen.height - height) * 0.5f;
        float u = scale;
        int previousDepth = GUI.depth;
        GUI.depth = -100;
        // Reserve one stable IMGUI control ID across Layout/Repaint/input events.
        _dragControlId = GUIUtility.GetControlID(FocusType.Passive);

        try
        {
            DrawSurface(new Rect(0, 0, Screen.width, Screen.height), new Color(0.015f, 0.018f, 0.02f, 0.48f));
            DrawPanel(new Rect(x, y, width, height), new Color(0.075f, 0.082f, 0.086f, 0.99f));
            DrawSurface(new Rect(x, y, width, 66f * u), new Color(0.105f, 0.115f, 0.12f, 0.99f));
            DrawSurface(new Rect(x + 22f*u, y + 65f*u, width - 44f*u, 2f*u), new Color(0.88f, 0.57f, 0.22f, 1f));

            GUI.Label(new Rect(x + 28f*u, y + 13f*u, 420f*u, 29f*u), "CHEMISTRY SET", _titleStyle!);
            GUI.Label(new Rect(x + 29f*u, y + 41f*u, 520f*u, 18f*u), "EXPANDED PRODUCTS  /  PRODUCTION CONTROL", _subtitleStyle!);

            Rect statusPill = new Rect(x + width - 174f*u, y + 20f*u, 144f*u, 27f*u);
            DrawSurface(statusPill, new Color(0.13f, 0.145f, 0.15f, 0.98f));
            GUI.Label(new Rect(statusPill.x + 5f*u, statusPill.y + 3f*u, statusPill.width - 10f*u, 20f*u),
                _processing ? "●  PROCESSING" : "●  STANDBY", _statusStyle!);

            GUI.Label(new Rect(x + 28f*u, y + 82f*u, 300f*u, 22f*u), "SELECT RECIPE", _sectionStyle!);
            float tabY = y + 109f*u;
            float tabGap = 8f*u;
            float tabWidth = (width - 56f*u - tabGap*3f) / 4f;
            for (int i = 0; i < Recipes.Length; i++)
            {
                Rect tab = new Rect(x + 28f*u + i*(tabWidth + tabGap), tabY, tabWidth, 42f*u);
                GUIStyle style = _selected == i ? _tabSelectedStyle! : _tabStyle!;
                bool wasEnabled = GUI.enabled;
                GUI.enabled = !_processing && _readyOutputCount == 0;
                if (GUI.Button(tab, Recipes[i].OutputName.ToUpperInvariant(), style)) _selected = i;
                GUI.enabled = wasEnabled;
            }

            var selected = Recipes[_selected];
            Rect outputCard = new Rect(x + 28f*u, y + 165f*u, width - 56f*u, 68f*u);
            DrawPanel(outputCard, new Color(0.13f, 0.145f, 0.15f, 0.98f));
            GUI.Label(new Rect(outputCard.x + 16f*u, outputCard.y + 8f*u, 130f*u, 18f*u), "BATCH OUTPUT", _mutedStyle!);
            GUI.Label(new Rect(outputCard.x + 16f*u, outputCard.y + 28f*u, 350f*u, 30f*u), selected.OutputName, _cardTitleStyle!);
            GUI.Label(new Rect(outputCard.x + outputCard.width - 170f*u, outputCard.y + 14f*u, 150f*u, 18f*u), "BATCH SIZE", _mutedStyle!);
            GUI.Label(new Rect(outputCard.x + outputCard.width - 170f*u, outputCard.y + 33f*u, 150f*u, 24f*u), BatchOutputQuantity + " UNITS", _cardTitleStyle!);

            GUI.Label(new Rect(x + 28f*u, y + 246f*u, 280f*u, 22f*u), "YOUR INVENTORY", _sectionStyle!);
            GUI.Label(new Rect(x + 305f*u, y + 246f*u, 500f*u, 22f*u), "BENCH STORAGE  /  DRAG TO LOAD", _sectionStyle!);

            Rect inventoryPanel = new Rect(x + 28f*u, y + 273f*u, 252f*u, 184f*u);
            DrawPanel(inventoryPanel, new Color(0.095f, 0.105f, 0.11f, 1f));
            string[] supplyIds =
            {
                "community.expandedproducts:lab-solvent",
                "community.expandedproducts:pressed-substrate",
                "community.expandedproducts:catalyst-pack"
            };
            string[] supplyNames = { "Lab Solvent", "Pressed Substrate", "Catalyst Pack" };
            for (int i = 0; i < supplyIds.Length; i++)
            {
                Rect row = new Rect(inventoryPanel.x + 9f*u, inventoryPanel.y + (10f + i*54f)*u, inventoryPanel.width - 18f*u, 46f*u);
                DrawPanel(row, new Color(0.13f, 0.145f, 0.15f, 1f));
                int count = InventorySnapshot.TryGetValue(supplyIds[i], out int found) ? found : 0;
                GUI.Label(new Rect(row.x + 10f*u, row.y + 5f*u, row.width - 74f*u, 20f*u), supplyNames[i], _cardTitleStyle!);
                GUI.Label(new Rect(row.x + 10f*u, row.y + 26f*u, row.width - 74f*u, 15f*u), count > 0 ? "DRAG STACK INTO A BENCH SLOT" : "NONE IN INVENTORY", _mutedStyle!);
                GUI.Label(new Rect(row.x + row.width - 62f*u, row.y + 10f*u, 52f*u, 24f*u), "x" + count, _statusStyle!);
                HandleInventoryDrag(row, supplyIds[i], supplyNames[i]);
            }

            float slotY = y + 273f*u;
            for (int i = 0; i < 3; i++)
            {
                Rect slot = new Rect(x + 305f*u, slotY + i*61f*u, width - 333f*u, 53f*u);
                DrawPanel(slot, new Color(0.095f, 0.105f, 0.11f, 1f));
                if (i < selected.Inputs.Length)
                {
                    var input = selected.Inputs[i];
                    int have = GetStagedQuantity(input.Id);
                    GUI.Label(new Rect(slot.x + 13f*u, slot.y + 5f*u, 290f*u, 22f*u), input.Name, _cardTitleStyle!);
                    GUI.Label(new Rect(slot.x + 13f*u, slot.y + 29f*u, 310f*u, 17f*u), $"REQUIRED  {input.Amount}     LOADED  {have}", _mutedStyle!);
                    GUI.Label(new Rect(slot.x + slot.width - 156f*u, slot.y + 13f*u, 95f*u, 25f*u), have >= input.Amount ? "READY" : "DROP HERE", _statusStyle!);
                    if (have > 0 && !_processing && GUI.Button(new Rect(slot.x + slot.width - 56f*u, slot.y + 12f*u, 47f*u, 28f*u), "↶", _secondaryStyle!))
                        ReturnStagedIngredient(input.Id);
                    HandleDropTarget(slot, input.Id);
                }
                else
                {
                    GUI.Label(new Rect(slot.x + 13f*u, slot.y + 16f*u, slot.width - 26f*u, 22f*u), "NOT REQUIRED FOR THIS RECIPE", _mutedStyle!);
                }
            }

            if (Event.current.type == EventType.MouseUp && !string.IsNullOrEmpty(_draggingItemId))
            {
                _draggingItemId = null;
                _draggingItemName = null;
                _draggingQuantity = 0;
                if (GUIUtility.hotControl == _dragControlId) GUIUtility.hotControl = 0;
            }

            if (!string.IsNullOrEmpty(_draggingItemId))
            {
                Rect ghost = new Rect(Event.current.mousePosition.x + 14f*u, Event.current.mousePosition.y + 12f*u, 190f*u, 34f*u);
                DrawPanel(ghost, new Color(0.20f, 0.22f, 0.23f, 0.98f));
                GUI.Label(new Rect(ghost.x + 8f*u, ghost.y + 4f*u, ghost.width - 16f*u, 22f*u), "↳ " + _draggingItemName + " x" + _draggingQuantity, _bodyStyle!);
            }

            DrawSurface(new Rect(x + 28f*u, y + 466f*u, width - 56f*u, 2f*u), new Color(0.25f, 0.27f, 0.27f, 1f));
            if (_processing)
            {
                float remaining = Mathf.Max(0f, _finishAt - Time.realtimeSinceStartup);
                GUI.Label(new Rect(x + 30f*u, y + 478f*u, 300f*u, 22f*u), "BATCH IN PROGRESS", _sectionStyle!);
                GUI.Label(new Rect(x + width - 220f*u, y + 478f*u, 190f*u, 22f*u), $"{remaining:0.0}s REMAINING", _statusStyle!);
                Rect track = new Rect(x + 30f*u, y + 508f*u, width - 60f*u, 7f*u);
                DrawSurface(track, new Color(0.25f, 0.27f, 0.27f, 1f));
                float progress = Mathf.Clamp01(1f - remaining / selected.DurationSeconds);
                DrawSurface(new Rect(track.x, track.y, track.width*progress, track.height), new Color(0.88f, 0.57f, 0.22f, 1f));
                if (GUI.Button(new Rect(x + width - 102f*u, y + 525f*u, 74f*u, 26f*u), "CLOSE", _secondaryStyle!)) Close();
            }
            else if (_readyOutputCount > 0 && !string.IsNullOrEmpty(_readyOutputId))
            {
                GUI.Label(new Rect(x + 30f*u, y + 477f*u, width - 390f*u, 43f*u), "READY: " + _readyOutputName + " x" + _readyOutputCount + ". Collect to finish this batch.", _bodyStyle!);
                if (GUI.Button(new Rect(x + width - 365f*u, y + 482f*u, 253f*u, 43f*u), "COLLECT BATCH  x" + _readyOutputCount, _primaryStyle!)) CollectOutput();
                if (GUI.Button(new Rect(x + width - 102f*u, y + 482f*u, 74f*u, 43f*u), "CLOSE", _secondaryStyle!)) Close();
            }
            else
            {
                GUI.Label(new Rect(x + 30f*u, y + 477f*u, width - 300f*u, 43f*u), _status, _bodyStyle!);
                bool canStart = selected.Inputs.All(input => GetStagedQuantity(input.Id) >= input.Amount);
                bool wasEnabled = GUI.enabled;
                GUI.enabled = canStart;
                if (GUI.Button(new Rect(x + width - 244f*u, y + 482f*u, 132f*u, 43f*u), "START BATCH", _primaryStyle!)) StartSelected();
                GUI.enabled = wasEnabled;
                if (GUI.Button(new Rect(x + width - 102f*u, y + 482f*u, 74f*u, 43f*u), "CLOSE", _secondaryStyle!)) Close();
            }
        }
        catch (Exception ex)
        {
            _drawFaulted = true;
            MelonLoader.MelonLogger.Error("[Expanded Products] V2 interface drawing stopped after one error: " + ex);
        }
        finally
        {
            GUI.depth = previousDepth;
        }
    }

    private static void HandleInventoryDrag(Rect row, string itemId, string itemName)
    {
        Event e = Event.current;
        if (_processing || !InventorySnapshot.TryGetValue(itemId, out int available) || available <= 0) return;
        if (e.type == EventType.MouseDown && e.button == 0 && row.Contains(e.mousePosition))
        {
            _draggingItemId = itemId;
            _draggingItemName = itemName;
            _draggingQuantity = available;
            GUIUtility.hotControl = _dragControlId;
            e.Use();
        }
        else if (e.type == EventType.MouseDrag && !string.IsNullOrEmpty(_draggingItemId))
        {
            e.Use();
            GUI.changed = true;
        }
    }

    private static void HandleDropTarget(Rect slot, string requiredItemId)
    {
        Event e = Event.current;
        if (e.type != EventType.MouseUp || e.button != 0 || string.IsNullOrEmpty(_draggingItemId) || !slot.Contains(e.mousePosition)) return;
        string dragged = _draggingItemId;
        int quantity = Math.Max(1, _draggingQuantity);
        _draggingItemId = null;
        _draggingItemName = null;
        _draggingQuantity = 0;
        if (_dragControlId != 0 && GUIUtility.hotControl == _dragControlId) GUIUtility.hotControl = 0;
        if (string.Equals(dragged, requiredItemId, StringComparison.OrdinalIgnoreCase))
            MoveFromInventoryToTable(dragged, quantity);
        else
            _status = "That supply does not belong in this recipe slot.";
        e.Use();
    }

    private static void EnsureStyles()
    {
        if (_stylesReady) return;

        _surfaceStyle = new GUIStyle(GUI.skin.box)
        {
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0),
            border = new RectOffset(4, 4, 4, 4)
        };

        _titleStyle = MakeStyle(22, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
        _subtitleStyle = MakeStyle(10, FontStyle.Bold, new Color(0.68f, 0.70f, 0.70f), TextAnchor.MiddleLeft);
        _sectionStyle = MakeStyle(12, FontStyle.Bold, new Color(0.88f, 0.89f, 0.88f), TextAnchor.MiddleLeft);
        _cardTitleStyle = MakeStyle(17, FontStyle.Bold, new Color(0.96f, 0.96f, 0.93f), TextAnchor.MiddleLeft);
        _bodyStyle = MakeStyle(12, FontStyle.Normal, new Color(0.78f, 0.80f, 0.80f), TextAnchor.MiddleLeft);
        _mutedStyle = MakeStyle(10, FontStyle.Bold, new Color(0.62f, 0.66f, 0.66f), TextAnchor.MiddleLeft);
        _statusStyle = MakeStyle(11, FontStyle.Bold, new Color(0.93f, 0.68f, 0.34f), TextAnchor.MiddleCenter);
        _slotValueStyle = MakeStyle(11, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
        _tabStyle = MakeButtonStyle(new Color(0.88f, 0.89f, 0.88f));
        _tabSelectedStyle = MakeButtonStyle(new Color(1f, 0.82f, 0.58f));
        _primaryStyle = MakeButtonStyle(Color.white);
        _secondaryStyle = MakeButtonStyle(new Color(0.82f, 0.84f, 0.84f));
        _stylesReady = true;
    }

    private static GUIStyle MakeStyle(int size, FontStyle font, Color color, TextAnchor anchor)
    {
        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = size,
            fontStyle = font,
            alignment = anchor,
            clipping = TextClipping.Clip,
            wordWrap = true
        };
        style.normal.textColor = color;
        return style;
    }

    private static GUIStyle MakeButtonStyle(Color textColor)
    {
        var style = new GUIStyle(GUI.skin.button)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            clipping = TextClipping.Clip,
            padding = new RectOffset(8, 8, 5, 5)
        };
        style.normal.textColor = textColor;
        style.hover.textColor = Color.white;
        style.active.textColor = Color.white;
        return style;
    }

    private static void DrawSurface(Rect rect, Color tint)
    {
        Color previous = GUI.backgroundColor;
        GUI.backgroundColor = tint;
        GUI.Box(rect, GUIContent.none, _surfaceStyle ?? GUI.skin.box);
        GUI.backgroundColor = previous;
    }

    private static void DrawPanel(Rect rect, Color tint)
    {
        DrawSurface(rect, tint);
    }

    private static void StartSelected()
    {
        var recipe = Recipes[_selected];
        foreach (var input in recipe.Inputs)
        {
            int have = GetStagedQuantity(input.Id);
            if (have < input.Amount)
            {
                _status = $"Load {input.Amount - have} more {input.Name} into its bench slot.";
                return;
            }
        }
        foreach (var input in recipe.Inputs)
        {
            int left = GetStagedQuantity(input.Id) - input.Amount;
            if (left > 0) Staged[input.Id] = left;
            else Staged.Remove(input.Id);
        }
        PersistBenchStorage();
        _processing = true;
        _finishAt = Time.realtimeSinceStartup + recipe.DurationSeconds;
        _status = "Bench supplies consumed. V2 is processing the batch.";
    }

    private static int GetStagedQuantity(string id)
        => Staged.TryGetValue(id, out int count) ? count : 0;

    private static void PersistBenchStorage()
        => V2BenchSave.Current?.SetStaged(Staged);

    internal static void RestoreSavedState(Dictionary<string, int>? staged, string? outputId, string? outputName, int outputCount)
    {
        Staged.Clear();
        if (staged != null)
            foreach (var pair in staged)
                if (pair.Value > 0 && (pair.Key == "community.expandedproducts:lab-solvent" || pair.Key == "community.expandedproducts:pressed-substrate" || pair.Key == "community.expandedproducts:catalyst-pack"))
                    Staged[pair.Key] = pair.Value;
        _readyOutputId = outputId;
        _readyOutputName = outputName;
        _readyOutputCount = Math.Max(0, outputCount);
        _status = _readyOutputCount > 0
            ? "A completed batch is waiting to be collected."
            : "Saved bench ingredients restored.";
    }

    private static void CollectOutput()
    {
        if (_readyOutputCount <= 0 || string.IsNullOrEmpty(_readyOutputId)) return;
        try
        {
            if (ItemManager.GetDefinition(_readyOutputId) == null)
                throw new InvalidOperationException("The output item is not registered: " + _readyOutputId);
            S1API.Console.ConsoleHelper.AddItemToInventory(_readyOutputId, _readyOutputCount);
            MelonLoader.MelonLogger.Msg("[Expanded Products] Collected V2 batch: " + _readyOutputName + " x" + _readyOutputCount);
            _status = "Collected " + _readyOutputCount + " " + _readyOutputName + ".";
            _readyOutputId = null;
            _readyOutputName = null;
            _readyOutputCount = 0;
            V2BenchSave.Current?.SetReadyOutput(null, null, 0);
            RefreshInventorySnapshot();
        }
        catch (Exception ex)
        {
            _status = "Could not collect batch: " + ex.Message;
            MelonLoader.MelonLogger.Error("[Expanded Products] V2 collection failed: " + ex);
        }
    }

    private static void MoveFromInventoryToTable(string itemId, int requestedAmount)
    {
        if (!InventorySnapshot.TryGetValue(itemId, out int available) || available <= 0)
        {
            _status = "You do not have that supply in your inventory.";
            RefreshInventorySnapshot();
            return;
        }
        int amount = Math.Min(available, Math.Max(1, requestedAmount));
        if (!TryRemoveFromPlayerInventory(itemId, amount))
        {
            _status = "Could not move that stack from inventory. Check the log.";
            RefreshInventorySnapshot();
            return;
        }
        Staged[itemId] = GetStagedQuantity(itemId) + amount;
        PersistBenchStorage();
        _status = "Loaded " + amount + " " + SupplyName(itemId) + " into the bench.";
        RefreshInventorySnapshot();
    }

    private static void ReturnStagedIngredient(string itemId)
    {
        int count = GetStagedQuantity(itemId);
        if (count <= 0) return;
        try
        {
            S1API.Console.ConsoleHelper.AddItemToInventory(itemId, count);
            Staged.Remove(itemId);
            PersistBenchStorage();
            _status = "Returned " + SupplyName(itemId) + " to your inventory.";
            RefreshInventorySnapshot();
        }
        catch (Exception ex) { _status = "Could not return supplies: " + ex.Message; }
    }

    private static string SupplyName(string id)
        => id.EndsWith("lab-solvent", StringComparison.OrdinalIgnoreCase) ? "Lab Solvent" :
           id.EndsWith("pressed-substrate", StringComparison.OrdinalIgnoreCase) ? "Pressed Substrate" : "Catalyst Pack";

    private static void RefreshInventorySnapshot()
    {
        _nextInventoryRefresh = Time.realtimeSinceStartup + 0.35f;
        InventorySnapshot.Clear();
        foreach (string id in new[]
        {
            "community.expandedproducts:lab-solvent",
            "community.expandedproducts:pressed-substrate",
            "community.expandedproducts:catalyst-pack"
        }) InventorySnapshot[id] = 0;

        try
        {
            object? inventory = FindPlayerInventory();
            if (inventory == null)
            {
                _nextInventoryRefresh = Time.realtimeSinceStartup + 2f;
                if (!_inventoryWarningLogged)
                {
                    _inventoryWarningLogged = true;
                    MelonLoader.MelonLogger.Warning("[Expanded Products] Could not locate PlayerSingleton<PlayerInventory>; V2 inventory panel will retry.");
                }
                return;
            }
            MethodInfo? getSlots = inventory.GetType().GetMethods(InstanceFlags)
                .FirstOrDefault(method => method.Name == "GetAllInventorySlots" && method.GetParameters().Length == 0);
            if (getSlots == null)
            {
                if (!_inventoryWarningLogged)
                {
                    _inventoryWarningLogged = true;
                    MelonLoader.MelonLogger.Warning("[Expanded Products] PlayerInventory.GetAllInventorySlots() was not found; V2 inventory panel cannot list supplies.");
                }
                return;
            }
            object? slots = getSlots.Invoke(inventory, null);
            foreach (object slot in EnumerateObjects(slots))
            {
                object? instance = ReadMember(slot, "ItemInstance");
                object? definition = ReadMember(instance, "Definition");
                string? id = (ReadMember(definition, "ID") ?? ReadMember(definition, "ItemID") ?? ReadMember(definition, "GUID")) as string;
                if (id == null || !InventorySnapshot.ContainsKey(id)) continue;
                int quantity = ReadInt(instance, "Quantity", ReadInt(slot, "Quantity", 0));
                InventorySnapshot[id] += Math.Max(0, quantity);
            }
        }
        catch (Exception ex)
        {
            MelonLoader.MelonLogger.Warning("[Expanded Products] Could not refresh V2 inventory list: " + ex.Message);
        }
    }

    private static bool TryRemoveFromPlayerInventory(string itemId, int amount)
    {
        try
        {
            object? inventory = FindPlayerInventory();
            if (inventory == null || amount <= 0) return false;

            // Resolve the native definition from an actual inventory slot. The
            // IL2CPP proxy's runtime Type can fail IsInstanceOfType checks even
            // though it is accepted by PlayerInventory.RemoveAmountOfItem.
            object? nativeDefinition = null;
            object? slots = inventory.GetType().GetMethods(InstanceFlags)
                .FirstOrDefault(method => method.Name == "GetAllInventorySlots" && method.GetParameters().Length == 0)
                ?.Invoke(inventory, null);

            foreach (object slot in EnumerateObjects(slots))
            {
                object? instance = ReadMember(slot, "ItemInstance");
                object? definition = ReadMember(instance, "Definition");
                string? id = (ReadMember(definition, "ID") ?? ReadMember(definition, "ItemID") ?? ReadMember(definition, "GUID")) as string;
                if (string.Equals(id, itemId, StringComparison.OrdinalIgnoreCase))
                {
                    nativeDefinition = definition;
                    break;
                }
            }
            if (nativeDefinition == null)
            {
                MelonLoader.MelonLogger.Warning("[Expanded Products] Inventory removal: matching native item definition was not found for " + itemId);
                return false;
            }

            // Game builds expose different overloads: some accept an item ID
            // string, while others accept an ItemDefinition. Select by the
            // actual reflected parameter type instead of guessing.
            MethodInfo? remove = inventory.GetType().GetMethods(InstanceFlags)
                .Where(method => method.Name == "RemoveAmountOfItem" && method.GetParameters().Length == 2)
                .FirstOrDefault(method =>
                {
                    Type first = method.GetParameters()[0].ParameterType;
                    return first == typeof(string) || first.IsInstanceOfType(nativeDefinition) ||
                           first.Name.Contains("StorableItemDefinition") || first.Name.Contains("ItemDefinition");
                });
            if (remove == null)
            {
                MelonLoader.MelonLogger.Warning("[Expanded Products] No compatible PlayerInventory.RemoveAmountOfItem overload was found.");
                return false;
            }

            ParameterInfo[] parameters = remove.GetParameters();
            object firstArgument = parameters[0].ParameterType == typeof(string)
                ? itemId
                : nativeDefinition;
            object quantity = Convert.ChangeType(amount, parameters[1].ParameterType);

            int before = GetInventoryAmount(inventory, nativeDefinition, itemId);
            remove.Invoke(inventory, new[] { firstArgument, quantity });
            int after = GetInventoryAmount(inventory, nativeDefinition, itemId);
            if (before >= 0 && after >= 0)
            {
                int removed = before - after;
                if (removed >= amount) return true;
                MelonLoader.MelonLogger.Warning($"[Expanded Products] RemoveAmountOfItem ran for {itemId}, but inventory only decreased by {removed} (wanted {amount}).");
                return false;
            }

            // Some game builds expose no readable amount accessor. The method
            // invocation itself succeeded, so treat it as a successful transfer.
            return true;
        }
        catch (Exception ex)
        {
            MelonLoader.MelonLogger.Warning("[Expanded Products] Inventory removal failed for " + itemId + ": " + ex);
        }
        return false;
    }

    private static int GetInventoryAmount(object inventory, object definition, string itemId)
    {
        try
        {
            foreach (MethodInfo method in inventory.GetType().GetMethods(InstanceFlags)
                .Where(method => method.Name == "GetAmountOfItem" && method.GetParameters().Length == 1))
            {
                Type parameterType = method.GetParameters()[0].ParameterType;
                object argument;
                if (parameterType == typeof(string)) argument = itemId;
                else if (parameterType.IsInstanceOfType(definition) || parameterType.Name.Contains("ItemDefinition")) argument = definition;
                else continue;
                object? result = method.Invoke(inventory, new[] { argument });
                if (result != null) return Convert.ToInt32(result);
            }
        }
        catch { }
        return -1;
    }

    private static object? FindPlayerInventory()
    {
        if (_playerInventoryCache != null) return _playerInventoryCache;
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type? inventoryType = SafeGetTypes(assembly).FirstOrDefault(type => type.Name == "PlayerInventory");
            if (inventoryType == null) continue;
            foreach (Assembly candidateAssembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type? singletonGeneric = SafeGetTypes(candidateAssembly).FirstOrDefault(type => type.IsGenericTypeDefinition && type.Name == "PlayerSingleton`1");
                if (singletonGeneric == null) continue;
                try
                {
                    Type closed = singletonGeneric.MakeGenericType(inventoryType);
                    PropertyInfo? instanceProperty = closed.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    object? instance = instanceProperty?.GetValue(null);
                    if (instance != null) return _playerInventoryCache = instance;
                }
                catch { }
            }
            try
            {
                PropertyInfo? direct = inventoryType.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                object? instance = direct?.GetValue(null);
                if (instance != null) return _playerInventoryCache = instance;
            }
            catch { }
        }
        return null;
    }

    private static IEnumerable<Type> SafeGetTypes(Assembly assembly)
    {
        try { return assembly.GetTypes(); }
        catch (ReflectionTypeLoadException ex) { return ex.Types.OfType<Type>(); }
        catch { return Array.Empty<Type>(); }
    }

    private static IEnumerable<object> EnumerateObjects(object? collection)
    {
        if (collection == null) yield break;
        if (collection is IEnumerable enumerable)
        {
            foreach (object? value in enumerable) if (value != null) yield return value;
            yield break;
        }
        int count = ReadInt(collection, "Count", 0);
        PropertyInfo? indexer = collection.GetType().GetProperty("Item", InstanceFlags);
        for (int i = 0; i < count && indexer != null; i++)
        {
            object? value = null;
            try { value = indexer.GetValue(collection, new object[] { i }); } catch { }
            if (value != null) yield return value;
        }
    }

    // Reflection helpers used to read the IL2CPP inventory without binding this mod
    // to a version-specific PlayerInventory implementation.
    private static object? ReadMember(object? target, string name)
    {
        if (target == null) return null;
        try
        {
            Type type = target.GetType();
            PropertyInfo? property = type.GetProperty(name, InstanceFlags);
            if (property != null && property.GetIndexParameters().Length == 0)
                return property.GetValue(target);
            FieldInfo? field = type.GetField(name, InstanceFlags);
            return field?.GetValue(target);
        }
        catch { return null; }
    }

    private static int ReadInt(object? target, string name, int fallback)
    {
        object? value = ReadMember(target, name);
        if (value == null) return fallback;
        try { return Convert.ToInt32(value); }
        catch { return fallback; }
    }

    private static void SetTyping(bool value)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            try
            {
                var controls = assembly.GetType("S1API.Input.Controls", false);
                var property = controls?.GetProperty("IsTyping", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (property?.CanWrite == true) { property.SetValue(null, value); return; }
                var field = controls?.GetField("IsTyping", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (field != null) { field.SetValue(null, value); return; }
            }
            catch { }
        }
    }

    private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
}
