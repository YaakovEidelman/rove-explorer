using Rove.Core.Protocol;

namespace Rove.UI.Models;

/// <summary>What the user picked in the name-conflict prompt.</summary>
public readonly record struct ConflictAnswer(ConflictPolicy Policy, bool ApplyToAll);
