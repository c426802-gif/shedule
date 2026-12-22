using S1API.Internal.Abstraction;
using S1API.Saveables;

namespace ExpandedProducts;

/// <summary>
/// Per-save persistence for Chemistry Set V2. S1API auto-discovers Saveable
/// subclasses and stores these fields with the active game save slot.
/// </summary>
public sealed class V2BenchSave : Saveable
{
    [SaveableField("v2_bench_staged_ingredients")]
    private Dictionary<string, int> _stagedIngredients = new();

    [SaveableField("v2_bench_ready_output_id")]
    private string? _readyOutputId;

    [SaveableField("v2_bench_ready_output_name")]
    private string? _readyOutputName;

    [SaveableField("v2_bench_ready_output_count")]
    private int _readyOutputCount;

    public static V2BenchSave? Current { get; private set; }

    public V2BenchSave()
    {
        Current = this;
    }

    public void SetStaged(IReadOnlyDictionary<string, int> staged)
    {
        _stagedIngredients = staged
            .Where(pair => pair.Value > 0)
            .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase);
    }

    public void SetReadyOutput(string? id, string? name, int count)
    {
        _readyOutputId = id;
        _readyOutputName = name;
        _readyOutputCount = Math.Max(0, count);
    }

    protected override void OnLoaded()
    {
        V2ProductionSystem.RestoreSavedState(_stagedIngredients, _readyOutputId, _readyOutputName, _readyOutputCount);
        MelonLoader.MelonLogger.Msg("[Expanded Products] Restored Chemistry Set V2 saved storage: " + _stagedIngredients.Values.Sum() + " ingredients; ready output x" + _readyOutputCount + ".");
    }
}
