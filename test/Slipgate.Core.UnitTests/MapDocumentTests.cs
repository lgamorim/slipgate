using NUnit.Framework;

namespace Slipgate.Core.UnitTests;

[TestFixture]
public class MapDocumentTests
{
    [Test]
    public void Should_KeepItsEntities_When_SourceListChangesAfterConstruction()
    {
        // Arrange
        var source = new List<Entity> { new() };
        var document = new MapDocument(source);

        // Act
        source.Clear();

        // Assert
        Assert.That(document.Entities, Has.Count.EqualTo(1));
    }

    [Test]
    public void Should_RefuseChange_When_EntitiesIsCastToMutableList()
    {
        // Arrange
        var document = new MapDocument(new List<Entity> { new() });
        var entities = (IList<Entity>)document.Entities;

        // Act
        Action replaceFirst = () => entities[0] = new Entity();

        // Assert
        Assert.That(replaceFirst, Throws.TypeOf<NotSupportedException>());
    }
}
