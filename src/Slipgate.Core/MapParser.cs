namespace Slipgate.Core;

/// <summary>
/// Parses the text of a Quake-format <c>.map</c> file into a <see cref="MapDocument"/>.
/// </summary>
public static class MapParser
{
    /// <summary>
    /// Parses <paramref name="source"/> into a <see cref="MapDocument"/>.
    /// </summary>
    /// <param name="source">The text of a <c>.map</c> file.</param>
    /// <returns>The parsed document, in map units.</returns>
    /// <exception cref="NotImplementedException">
    /// <paramref name="source"/> is not empty. Only an empty source parses so far, and any other
    /// is refused so that no caller takes an empty document for a parsed map.
    /// </exception>
    public static MapDocument Parse(ReadOnlySpan<char> source)
    {
        if (!source.IsEmpty)
        {
            throw new NotImplementedException("Only an empty source parses so far.");
        }

        return new MapDocument([]);
    }
}
