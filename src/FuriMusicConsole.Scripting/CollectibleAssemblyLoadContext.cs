using System.Reflection;
using System.Runtime.Loader;

namespace FuriMusicConsole.Scripting;

public class CollectibleAssemblyLoadContext : AssemblyLoadContext
{
    public CollectibleAssemblyLoadContext() : base(isCollectible: true) { }

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        // By returning null, we fall back to standard assembly loading or isolation boundaries.
        return null;
    }
}
