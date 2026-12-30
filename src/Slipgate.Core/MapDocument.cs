namespace Slipgate.Core;

/// <summary>
/// The root of the AST of a Quake-format <c>.map</c> file. Everything it holds is in map units.
/// </summary>
/// <param name="Entities">The entities of the map, in the order the source lists them.</param>
public sealed record MapDocument(IReadOnlyList<Entity> Entities);
