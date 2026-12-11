using Avalonia.Input;

namespace Rove.UI.Services;

/// <summary>Where a drop would land and what it would do with the items.</summary>
public readonly record struct DropPlan(string TargetDirectory, DragDropEffects Effect);
