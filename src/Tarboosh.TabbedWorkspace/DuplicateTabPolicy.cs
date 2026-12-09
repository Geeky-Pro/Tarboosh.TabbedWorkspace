namespace Tarboosh.TabbedWorkspace;

/// <summary>Controls how workspace-level tab opens handle an existing logical TabKey.</summary>
public enum DuplicateTabPolicy
{
    /// <summary>Allow multiple tab instances with the same logical key.</summary>
    AllowMultiple,
    /// <summary>Activate the existing tab instead of creating another instance.</summary>
    ActivateExisting,
    /// <summary>Reject the new open request when the key already exists.</summary>
    RejectDuplicate
}
