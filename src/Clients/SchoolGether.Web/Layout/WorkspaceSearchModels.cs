namespace SchoolGether.Web.Layout;

public sealed record WorkspaceSearchSuggestion(string Key, string Label, string? Description = null, string? Badge = null);
public sealed record WorkspaceSearchChip(string Key, string Label);
public sealed record WorkspaceFilterOption(string Value, string Label);
