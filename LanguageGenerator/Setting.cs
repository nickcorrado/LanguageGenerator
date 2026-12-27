using System.Text.Json;

namespace LanguageGenerator;

/// <summary>
/// Something a spec can fix about a language: one property of what a stage of Generate draws.
/// </summary>
//everything about a spec is built from these: reading it from JSON, checking it, drawing a stage
//to match it, and reading it back off a finished language
public interface ISetting
{
    /// <summary>The name a spec gives it, as in "constituent-order".</summary>
    string Name { get; }
    /// <summary>What it's grouped with, for showing settings together, as in "Word order".</summary>
    string Group { get; }
    /// <summary>The values a spec can choose from, by name, or null for a list or a number.</summary>
    IReadOnlyList<string>? ValueNames { get; }
    /// <summary>The values a spec can choose from, or null for a list or a number.</summary>
    IReadOnlyList<object>? AllValues { get; }

    /// <summary>The values a spec allows, from JSON: one, several, or for a list, the list itself.</summary>
    IReadOnlyList<object> Parse(JsonElement json);
    /// <summary>The allowed values as JSON, the way Parse reads them.</summary>
    object? Format(IReadOnlyList<object> allowed);
    /// <summary>What's wrong with a value, or null if nothing is.</summary>
    string? Problem(object value);
    /// <summary>This setting's value in a finished language.</summary>
    object Read(Language language);
}

/// <summary>A setting of a stage whose result is a T.</summary>
public interface ISetting<T> : ISetting
{
    /// <summary>
    /// Whether drawing the stage again can find a value: false for a list or a number, which a
    /// draw would hardly ever match, and which is only ever set directly.
    /// </summary>
    bool Redrawable { get; }
    /// <summary>
    /// The part of the stage's result its value is taken with from another draw that has it, or null
    /// for a value written straight in.
    /// </summary>
    Part<T>? Part { get; }
    bool Matches(T drawn, IReadOnlyList<object> allowed);
    /// <summary>
    /// The stage's result with the first allowed value that takes in place of what was drawn: a stage
    /// can refuse a value that would contradict what it was drawn from, as a plan for configurations
    /// refuses a spatial case in a language that can't have one. A value taken from another draw
    /// can't be written in alone.
    /// </summary>
    T Write(T drawn, IReadOnlyList<object> allowed);
}

/// <summary>
/// A part of what a stage draws, which the values of some of its settings are read from alone and
/// which is coined along with them, as the polite 'you' of politeness is. Where a draw lacks one
/// of those values, the part is taken whole, with its forms, from another draw that has every value
/// fixed for it, so a value needs only to be drawn now and then itself, not together with every
/// other the spec fixes. A part's settings read nothing outside it, so taking it changes no other.
/// </summary>
public sealed class Part<T>(string name, Func<T, T, T> take)
{
    /// <summary>What the part is, as a draw that can't be given it is told.</summary>
    public string Name { get; } = name;

    /// <summary>What was drawn, with this part as another draw has it.</summary>
    public T Take(T drawn, T from) => take(drawn, from);
}

/// <summary>How a setting's value gets into a draw that lacks it: set straight in, or taken with its part from another draw.</summary>
public union Writing<TStage, TValue>(Setter<TStage, TValue>, Part<TStage>);

/// <summary>A value set straight into what was drawn, which may throw NoFormException where that needs a form the draw has none for.</summary>
public sealed record Setter<TStage, TValue>(Func<TStage, TValue, TStage> Set);

/// <summary>
/// A setting whose value, a TValue, is part of what a stage draws, a TStage: read from it, and
/// written into it when no draw gives it.
/// </summary>
public sealed class Setting<TStage, TValue> : ISetting<TStage> where TValue : notnull
{
    public required string Name { get; init; }
    public required string Group { get; init; }
    public required Func<Language, TStage> From { get; init; }
    public required Func<TStage, TValue> Get { get; init; }
    public required Writing<TStage, TValue> Writing { get; init; }
    public required ISettingValues<TValue> Values { get; init; }

    public IReadOnlyList<string>? ValueNames => Values.Names;
    public IReadOnlyList<object>? AllValues => Values.All is { } all ? [.. all.Select(v => (object)v)] : null;
    public bool Redrawable => Values.All is not null;
    public Part<TStage>? Part => Writing switch
    {
        Setter<TStage, TValue> => null,
        Part<TStage> part => part,
    };

    public IReadOnlyList<object> Parse(JsonElement json) => [.. Values.Parse(json, Name).Select(v => (object)v)];
    public object? Format(IReadOnlyList<object> allowed) => Values.Format([.. allowed.Cast<TValue>()]);
    public string? Problem(object value) => Values.Problem((TValue)value);
    public object Read(Language language) => Get(From(language));

    public bool Matches(TStage drawn, IReadOnlyList<object> allowed) => allowed.Any(a => Values.Same(Get(drawn), (TValue)a));
    public TStage Write(TStage drawn, IReadOnlyList<object> allowed)
    {
        var set = Writing switch
        {
            Setter<TStage, TValue> setter => setter.Set,
            Part<TStage> part => throw new NoFormException($"{part.Name} is taken from a draw that has it, so {Name} can't be written in alone."),
        };
        foreach (var value in allowed)
        {
            if (set(drawn, (TValue)value) is var written && Matches(written, allowed))
            {
                return written;
            }
        }
        return set(drawn, (TValue)allowed[0]);
    }
}

/// <summary>What values a setting can take, and how a spec writes them.</summary>
public interface ISettingValues<T>
{
    /// <summary>The names of the values to choose from, or null where they're open, as for a list.</summary>
    IReadOnlyList<string>? Names { get; }
    /// <summary>The values to choose from, in the order of their names, or null where they're open.</summary>
    IReadOnlyList<T>? All { get; }
    IReadOnlyList<T> Parse(JsonElement json, string setting);
    object? Format(IReadOnlyList<T> allowed);
    string? Problem(T value);
    bool Same(T a, T b);
}

/// <summary>
/// A choice among named values, as an enum's. A spec gives one name, or an array of the names it
/// allows any of.
/// </summary>
public sealed class Choice<T>(IReadOnlyList<(string Name, T Value)> values) : ISettingValues<T> where T : notnull
{
    public IReadOnlyList<string> Names { get; } = [.. values.Select(v => v.Name)];
    public IReadOnlyList<T> All { get; } = [.. values.Select(v => v.Value)];

    public static Choice<T> Of(params T[] values) => new([.. values.Select(v => (v.ToString()!, v))]);

    public IReadOnlyList<T> Parse(JsonElement json, string setting)
    {
        T One(JsonElement element)
        {
            var name = element.ValueKind switch
            {
                JsonValueKind.String => element.GetString()!,
                JsonValueKind.True or JsonValueKind.False => element.GetBoolean().ToString(),
                _ => throw new SpecException($"{setting} takes one of {string.Join(", ", Names)}, not {element}."),
            };
            var found = values.Where(v => v.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).ToList();
            return found.Count == 1 ? found[0].Value : throw new SpecException($"{setting} takes one of {string.Join(", ", Names)}, not {name}.");
        }
        if (json.ValueKind != JsonValueKind.Array)
        {
            return [One(json)];
        }
        List<T> allowed = [.. json.EnumerateArray().Select(One).Distinct()];
        return allowed.Count > 0 ? allowed : throw new SpecException($"{setting} allows nothing: leave it out to leave it free.");
    }

    //a yes or no is written as JSON's true or false, as Parse also reads it
    public object? Format(IReadOnlyList<T> allowed)
    {
        List<object> names = [.. allowed.Select(a => a is bool b ? (object)b : values.First(v => Same(v.Value, a)).Name)];
        return names.Count == 1 ? names[0] : names;
    }

    public string? Problem(T value) => values.Any(v => Same(v.Value, value)) ? null : $"{value} isn't one of {string.Join(", ", Names)}.";

    public bool Same(T a, T b) => EqualityComparer<T>.Default.Equals(a, b);
}

/// <summary>
/// An ordered list of phonemes, written as their IPA symbols, commonest first, as a list is used:
/// earlier phonemes are drawn more often. An inventory needs a sound, but a list of allophones may
/// be empty.
/// </summary>
public sealed class PhonemeList<T>(IReadOnlyList<T> all, bool mayBeEmpty) : ISettingValues<IReadOnlyList<T>> where T : Phoneme
{
    private readonly Dictionary<string, T> bySymbol = all.ToDictionary(p => p.IpaSymbol);

    public IReadOnlyList<string>? Names => null;
    public IReadOnlyList<IReadOnlyList<T>>? All => null;

    public IReadOnlyList<IReadOnlyList<T>> Parse(JsonElement json, string setting)
    {
        if (json.ValueKind != JsonValueKind.Array)
        {
            throw new SpecException($"{setting} is an array of IPA symbols, commonest first, as in [\"{all[0].IpaSymbol}\", \"{all[1].IpaSymbol}\"], or the sounds it requires and forbids, as in {{ \"require\": [\"{all[0].IpaSymbol}\"], \"forbid\": [\"{all[1].IpaSymbol}\"] }}.");
        }
        List<T> phonemes = [];
        foreach (var element in json.EnumerateArray())
        {
            var symbol = element.ValueKind == JsonValueKind.String ? element.GetString()! : element.ToString();
            phonemes.Add(bySymbol.TryGetValue(symbol, out var phoneme) ? phoneme
                : throw new SpecException($"{setting} can't have '{symbol}'. The symbols are {string.Join(" ", bySymbol.Keys)}."));
        }
        return [phonemes];
    }

    public object? Format(IReadOnlyList<IReadOnlyList<T>> allowed) => allowed[0].Select(p => p.IpaSymbol).ToList();

    public string? Problem(IReadOnlyList<T> value) =>
        value.Count == 0 && !mayBeEmpty ? "An inventory needs at least one sound."
        : value.Distinct().Count() < value.Count ? $"{string.Join(", ", value.GroupBy(p => p).Where(g => g.Count() > 1).Select(g => g.Key.IpaSymbol))} is in the list more than once."
        : null;

    public bool Same(IReadOnlyList<T> a, IReadOnlyList<T> b) => a.SequenceEqual(b);
}

/// <summary>
/// A whole number from a least up to a most, as how many sounds an inventory has. A spec gives one, an
/// array of those it allows, or a range, as { "min": 5, "max": 7 }.
/// </summary>
public sealed class Count(int least, int most) : ISettingValues<int>
{
    public IReadOnlyList<string> Names { get; } = [.. Enumerable.Range(least, most - least + 1).Select(n => n.ToString())];
    public IReadOnlyList<int> All { get; } = [.. Enumerable.Range(least, most - least + 1)];

    public IReadOnlyList<int> Parse(JsonElement json, string setting)
    {
        int One(JsonElement element) => element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out var n) ? n
            : throw new SpecException($"{setting} is a whole number, an array of them, or {{ \"min\": ..., \"max\": ... }}, not {element}.");
        List<int> allowed = json.ValueKind switch
        {
            JsonValueKind.Array => [.. json.EnumerateArray().Select(One).Distinct()],
            JsonValueKind.Object => Range(json, setting, One),
            _ => [One(json)],
        };
        return allowed.Count > 0 ? allowed : throw new SpecException($"{setting} allows nothing: leave it out to leave it free.");
    }

    //a range keeps to the numbers there are, so a max past the most just means any number from the min
    private List<int> Range(JsonElement json, string setting, Func<JsonElement, int> one)
    {
        var (min, max) = (least, most);
        foreach (var bound in json.EnumerateObject())
        {
            _ = bound.Name switch
            {
                "min" => min = Math.Max(least, one(bound.Value)),
                "max" => max = Math.Min(most, one(bound.Value)),
                _ => throw new SpecException($"{setting} takes \"min\" and \"max\", not \"{bound.Name}\"."),
            };
        }
        return [.. Enumerable.Range(min, Math.Max(0, max - min + 1))];
    }

    //written as a range where the numbers run on without a gap
    public object? Format(IReadOnlyList<int> allowed) =>
        allowed.Count == 1 ? allowed[0]
        : allowed.Count > 2 && allowed.Order().SequenceEqual(Enumerable.Range(allowed.Min(), allowed.Count)) ? new Dictionary<string, int> { ["min"] = allowed.Min(), ["max"] = allowed.Max() }
        : allowed.ToList();

    public string? Problem(int value) => value >= least && value <= most ? null : $"{value} isn't from {least} to {most}.";

    public bool Same(int a, int b) => a == b;
}

/// <summary>A number between two bounds, which it can't be.</summary>
public sealed class Between(double above, double below) : ISettingValues<double>
{
    public IReadOnlyList<string>? Names => null;
    public IReadOnlyList<double>? All => null;

    public IReadOnlyList<double> Parse(JsonElement json, string setting) => json.ValueKind == JsonValueKind.Number
        ? [json.GetDouble()]
        : throw new SpecException($"{setting} is a number between {above} and {below}, not {json}.");

    public object? Format(IReadOnlyList<double> allowed) => allowed[0];

    public string? Problem(double value) => value > above && value < below ? null : $"{value} isn't between {above} and {below}.";

    public bool Same(double a, double b) => a == b;
}

/// <summary>
/// Something a stage's result has to be for a spec to be met, as a rule implies it from the
/// spec's other settings: a dative case needs the recipient to head its region.
/// </summary>
public interface ICondition
{
    IStage Stage { get; }
    /// <summary>What the condition is and why, as a spec that can't meet it is told.</summary>
    string Says { get; }
    /// <summary>Whether a finished language meets it.</summary>
    bool HoldsIn(Language language);
}

/// <summary>
/// A condition on what a stage whose result is a T draws, given what the stages before it drew.
/// Repair makes a result meet it, where that can be done directly; a stage whose settings make up
/// its whole result needs none, since the values of its settings are searched for a result that
/// meets it instead.
/// </summary>
public sealed record Condition<T>(Stage<T> Stage, string Says, Func<T, Earlier, bool> Holds, Func<T, Earlier, T>? Repair) : ICondition
{
    IStage ICondition.Stage => Stage;

    public bool HoldsIn(Language language) => Holds(Stage.From(language), Earlier.In(language));
}

/// <summary>What was drawn misses a condition that nothing mends, so another draw has to meet it.</summary>
public sealed class UnmendedException(string message) : InvalidOperationException(message);

/// <summary>
/// What the stages before one drew, for a condition that depends on them, as how a configuration
/// can be marked depends on whether the language can have spatial cases. It has nothing when a spec
/// is checked before anything is drawn, so such a condition then assumes the best.
/// </summary>
public sealed class Earlier
{
    private readonly Dictionary<IStage, object> drawn = [];

    public static Earlier None => new();

    /// <summary>What every stage with settings drew for a finished language.</summary>
    public static Earlier In(Language language)
    {
        var earlier = new Earlier();
        foreach (var stage in Settings.Stages)
        {
            earlier.drawn[stage] = stage.Read(language);
        }
        return earlier;
    }

    /// <summary>What a stage drew, or null if it hasn't been drawn yet.</summary>
    public T? Of<T>(Stage<T> stage) where T : class => drawn.TryGetValue(stage, out var result) ? (T)result : null;

    public void Record<T>(Stage<T> stage, T result) => drawn[stage] = result!;
}

/// <summary>A spec that can't be read or can't be met, with what's wrong.</summary>
public class SpecException(string message) : Exception(message);
