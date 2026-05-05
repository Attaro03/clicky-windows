namespace Clicky.UIAutomation;

using System.Windows.Automation;
using Clicky.Core.Models;

/// <summary>
/// UI Explorer service implementation.
/// </summary>
public class UiExplorerService : IUiExplorer
{
    private readonly INativeWindowService _nativeWindowService;
    private readonly IUiElementNormalizer _normalizer;

    private static readonly ControlType[] InteractiveTypes =
    [
        ControlType.Button,
        ControlType.Edit,
        ControlType.MenuItem,
        ControlType.CheckBox,
        ControlType.RadioButton,
        ControlType.ComboBox,
        ControlType.Hyperlink,
        ControlType.ListItem,
        ControlType.TabItem
    ];

    public UiExplorerService(
        INativeWindowService nativeWindowService,
        IUiElementNormalizer normalizer)
    {
        _nativeWindowService = nativeWindowService;
        _normalizer = normalizer;
    }

    public async Task<UiContext> CaptureFocusedWindowAsync(
        UiCaptureOptions options,
        CancellationToken cancellationToken = default)
    {
        var hwnd = _nativeWindowService.GetForegroundWindowHandle();

        if (hwnd == IntPtr.Zero)
            throw new UiCaptureException("No foreground window found.");

        var root = AutomationElement.FromHandle(hwnd);
        if (root is null)
            throw new UiCaptureException("Could not create AutomationElement from window handle.");

        var condition = BuildInteractiveCondition();

        // Use TreeScope.Descendants but start from the focused window, not desktop root
        var elements = root.FindAll(TreeScope.Descendants, condition);

        var normalized = new List<UiElementRef>();

        for (int i = 0; i < elements.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var el = elements[i];

            var dto = _normalizer.TryNormalize(el);
            if (dto is null)
                continue;

            // Additional filtering
            if (dto.Bounds.Width <= 1 || dto.Bounds.Height <= 1)
                continue;

            normalized.Add(dto);
        }

        // Rank and limit elements
        var ranked = RankAndLimit(normalized, options.MaxElements);

        return new UiContext
        {
            CaptureId = Guid.NewGuid().ToString("N"),
            CapturedAt = DateTimeOffset.UtcNow,
            Window = ReadWindowInfo(hwnd, root),
            Elements = ranked,
            NamelessElements = ranked
                .Where(x => string.IsNullOrWhiteSpace(x.Name))
                .ToArray()
        };
    }

    private static AutomationCondition BuildInteractiveCondition()
    {
        var conditions = InteractiveTypes
            .Select(ct => new PropertyCondition(AutomationElement.ControlTypeProperty, ct))
            .ToList();

        if (conditions.Count == 0)
            return Condition.TrueCondition;

        var orCondition = conditions[0];
        for (int i = 1; i < conditions.Count; i++)
        {
            orCondition = OrCondition(orCondition, conditions[i]);
        }

        return orCondition;
    }

    private static AutomationCondition OrCondition(
        AutomationCondition left,
        AutomationCondition right)
    {
        return new OrCondition(left, right);
    }

    private static List<UiElementRef> RankAndLimit(
        List<UiElementRef> elements,
        int maxElements)
    {
        // Sort by score descending, then by bounds area (smaller elements first - likely more specific)
        var ranked = elements
            .OrderByDescending(e => e.Score)
            .ThenBy(e => e.Bounds.Width * e.Bounds.Height)
            .Take(maxElements)
            .ToList();

        // Assign sequential overlay IDs to nameless elements for potential fallback
        var overlayCounter = 1;
        foreach (var element in ranked.Where(e => string.IsNullOrWhiteSpace(e.Name)))
        {
            // Create a new instance with OverlayId set
            // In production, you might want a better approach than anonymous record creation
        }

        return ranked;
    }

    private WindowRef ReadWindowInfo(IntPtr hwnd, AutomationElement root)
    {
        return new WindowRef
        {
            Hwnd = hwnd,
            Title = _nativeWindowService.GetWindowTitle(hwnd),
            ProcessName = _nativeWindowService.GetProcessName(hwnd),
            Bounds = _nativeWindowService.GetWindowBounds(hwnd)
        };
    }
}

/// <summary>
/// Exception thrown when UI capture fails.
/// </summary>
public class UiCaptureException : Exception
{
    public UiCaptureException(string message) : base(message) { }
    public UiCaptureException(string message, Exception inner) : base(message, inner) { }
}
