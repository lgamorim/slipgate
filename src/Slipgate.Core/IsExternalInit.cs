#if !NET5_0_OR_GREATER
namespace System.Runtime.CompilerServices;

// The compiler requires this type for records and init accessors; netstandard2.1 does not include it.
internal static class IsExternalInit
{
}
#endif
