namespace Slipgate.Core;

/// <summary>
/// The root of the AST of a Quake-format <c>.map</c> file. Everything it holds is in map units.
/// </summary>
public sealed record MapDocument
{
    /// <summary>
    /// Creates a document that holds its own read-only copy of <paramref name="entities"/>, so no
    /// later change to that list reaches the document.
    /// </summary>
    /// <param name="entities">The entities of the map, in the order the source lists them.</param>
    /// <exception cref="ArgumentNullException"><paramref name="entities"/> is <see langword="null"/>.</exception>
    public MapDocument(IReadOnlyList<Entity> entities)
    {
        if (entities is null)
        {
            throw new ArgumentNullException(nameof(entities));
        }

        Entities = Array.AsReadOnly(entities.ToArray());
    }

    /// <summary>
    /// The entities of the map, in the order the source lists them.
    /// </summary>
    public IReadOnlyList<Entity> Entities { get; }
}
