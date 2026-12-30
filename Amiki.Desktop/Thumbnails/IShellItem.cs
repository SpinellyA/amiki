using System.Runtime.InteropServices;

namespace Amiki.Desktop.Thumbnails;

/// <summary>Windows' own idea of a file. Only passed along here, so its methods aren't listed.</summary>
[ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IShellItem;
