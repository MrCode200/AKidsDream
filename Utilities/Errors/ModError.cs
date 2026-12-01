namespace AKidsDream.Utilities.Errors;

public abstract record ModError(string Code, string Message) : GameError(Code, Message)
{
    public sealed record InvalidId(string Id, string Reason) : ModError(
        "MOD.INVALID_ID",
        $"Invalid mod ID '{Id}': {Reason}"
    );

    public sealed record InvalidVersion(string Version) : ModError(
        "MOD.INVALID_VERSION",
        $"Invalid version '{Version}'. Must follow semantic versioning (e.g., 1.0.0)."
    );

    public sealed record ManifestNotFound(string ModPath) : ModError(
        "MOD.MANIFEST_NOT_FOUND",
        $"Manifest not found in: {ModPath}"
    );

    public sealed record EntryPointNotFound(string EntryPoint) : ModError(
        "MOD.ENTRY_POINT_NOT_FOUND",
        $"Entry point file not found: {EntryPoint}"
    );
    
    public sealed record InvalidEntryPointExtension(string EntryPoint) : ModError(
        "MOD.INVALID_ENTRY_POINT_EXTENSION",
        $"Invalid entry point extension (supported types: dll): {EntryPoint}"
    );

    public sealed record ApiVersionMismatch(int Expected, int Actual) : ModError(
        "MOD.API_VERSION_MISMATCH",
        $"API version mismatch: expected {Expected}, got {Actual}"
    );

    public sealed record RequiredFieldMissing(string FieldName) : ModError(
        "MOD.REQUIRED_FIELD_MISSING",
        $"Required field '{FieldName}' is missing or empty."
    );

    public sealed record DuplicateId(string ModId) : ModError(
        "MOD.DUPLICATE_ID",
        $"Mod with ID '{ModId}' is already loaded."
    );

    public sealed record MissingDependency(string ModId, string DependencyId) : ModError(
        "MOD.MISSING_DEPENDENCY",
        $"Mod '{ModId}' requires missing dependency '{DependencyId}'."
    );

    public sealed record CircularDependency(string ModId, string CyclePath) : ModError(
        "MOD.CIRCULAR_DEPENDENCY",
        $"Circular dependency detected starting from '{ModId}': {CyclePath}"
    );

    public sealed record LoadFailed(string ModId, string Reason) : ModError(
        "MOD.LOAD_FAILED",
        $"Failed to load mod '{ModId}': {Reason}"
    );
}
