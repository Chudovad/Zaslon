using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Zaslon.Domain.Programs;

namespace Zaslon.App.ViewModels;

/// <summary>Programs described by the user. A rule with the name of an existing program is added to it.</summary>
internal sealed partial class CustomProgramsViewModel : ObservableObject
{
    /// <summary>A shorter text would match nearly every program.</summary>
    private const int MinimumPatternLength = 4;

    private const string BundleExtension = ".app";

    public event Action? Changed;

    public ObservableCollection<CustomProgramItem> Items { get; } = [];

    public IReadOnlyList<ProtectedProgram> Programs => [.. Items.Select(item => item.Program)];

    public IReadOnlyList<MatchKindOption> Kinds => MatchKindOption.All;

    [ObservableProperty]
    public partial string NewName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial MatchKindOption NewKind { get; set; } = MatchKindOption.All[0];

    [ObservableProperty]
    public partial string NewPattern { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? Error { get; private set; }

    public void Load(IEnumerable<ProtectedProgram> programs)
    {
        Items.Clear();
        foreach (var program in programs)
        {
            Items.Add(CreateItem(program));
        }
    }

    /// <summary>
    /// Fills the form with the chosen file. An application of macOS is a folder:
    /// everything started from inside it belongs to it.
    /// </summary>
    public void SuggestFile(string fileName)
    {
        var isBundle = fileName.EndsWith(BundleExtension, StringComparison.OrdinalIgnoreCase);
        NewKind = MatchKindOption.Get(isBundle ? MatchKind.PathPart : MatchKind.ExecutableName);
        NewPattern = isBundle ? $"/{fileName}/" : fileName;
        if (string.IsNullOrWhiteSpace(NewName))
        {
            NewName = Path.GetFileNameWithoutExtension(fileName);
        }
    }

    [RelayCommand]
    private void Add()
    {
        var name = NewName.Trim();
        var matcher = new ProcessMatcher(NewKind.Kind, NewPattern.Trim());
        Error = Validate(name, matcher);
        if (Error is not null)
        {
            return;
        }

        AddRule(name, matcher);
        NewName = NewPattern = string.Empty;
        Changed?.Invoke();
    }

    private static string? Validate(string name, ProcessMatcher matcher) => matcher switch
    {
        _ when name.Length == 0 => "Укажите название программы",
        { Pattern: "" } => "Укажите, по чему искать программу",
        { Kind: MatchKind.ExecutableName } => matcher.Pattern.Contains('\\') ? "Укажите имя файла без папки" : null,
        { Pattern.Length: < MinimumPatternLength } => $"Слишком короткий текст: нужно не меньше {MinimumPatternLength} символов",
        _ => null,
    };

    private void AddRule(string name, ProcessMatcher matcher)
    {
        var existing = Items.FirstOrDefault(item => string.Equals(item.Program.Name, name, StringComparison.OrdinalIgnoreCase));
        if (existing is null)
        {
            Items.Add(CreateItem(CustomProgram.Create(name, matcher)));
        }
        else if (!existing.Program.Matchers.Contains(matcher))
        {
            var program = existing.Program with { Matchers = [.. existing.Program.Matchers, matcher] };
            Items[Items.IndexOf(existing)] = CreateItem(program);
        }
    }

    [RelayCommand]
    private void Remove(CustomProgramItem item)
    {
        Items.Remove(item);
        Changed?.Invoke();
    }

    private CustomProgramItem CreateItem(ProtectedProgram program) => new(program, RemoveCommand);
}
