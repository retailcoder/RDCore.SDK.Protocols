namespace RDCore.SDK.Workspace;

/// <summary>
/// The instancing mode of a class module (<strong>MS-VBAL §5.2.4.1.1</strong>): whether projects that reference the class's project see it, and whether
/// they create its objects with <c>New</c>. A module file states it as two attributes, <c>VB_Exposed</c> and <c>VB_Creatable</c>.
/// </summary>
public enum ClassInstancing
{
    /// <summary>
    /// Seen by its own project only: <c>VB_Exposed = False</c>, <c>VB_Creatable = False</c>. A class module's mode when it states none.
    /// </summary>
    Private,

    /// <summary>
    /// Seen by the projects that reference its project, which hold its objects and do not create them: <c>VB_Exposed = True</c>,
    /// <c>VB_Creatable = False</c>.
    /// </summary>
    PublicNotCreatable,

    /// <summary>
    /// Seen and created with <c>New</c> by the projects that reference its project: <c>VB_Exposed = True</c>, <c>VB_Creatable = True</c>. Visual Basic 6.0
    /// only: a VBA class module is never creatable from another project.
    /// </summary>
    PublicCreatable,
}
