using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Unity.Networking.Transport.Editor.Tests")]
[assembly: InternalsVisibleTo("Unity.Networking.Transport.Runtime.Tests")]

[assembly: InternalsVisibleTo("Unity.Networking.Transport.NetcodeInterop")]

// N4E accesses a few of our internal APIs.
[assembly: InternalsVisibleTo("Unity.NetCode")]
