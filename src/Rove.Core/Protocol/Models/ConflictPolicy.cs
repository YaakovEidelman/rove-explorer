namespace Rove.Core.Protocol;

/// <summary>What a copy or move does when the name it wants is already taken at the destination.</summary>
public enum ConflictPolicy
{
    /// <summary>Fail that item with "already exists" (the default).</summary>
    Fail = 0,

    /// <summary>Overwrite a file; merge a folder into the folder already there.</summary>
    Replace = 1,

    /// <summary>Leave the existing item alone and do not transfer this one.</summary>
    Skip = 2,

    /// <summary>Transfer under a new name such as <c>name (2).ext</c>.</summary>
    KeepBoth = 3,
}
