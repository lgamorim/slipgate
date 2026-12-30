using NUnit.Framework;

namespace Slipgate.Core.UnitTests;

[TestFixture]
public class MapParserTests
{
    [Test]
    public void Should_ReturnDocumentWithNoEntities_When_SourceIsEmpty()
    {
        // Arrange
        var source = string.Empty;

        // Act
        var document = MapParser.Parse(source);

        // Assert
        Assert.That(document.Entities, Is.Empty);
    }

    [Test]
    public void Should_ThrowNotImplementedException_When_SourceIsNotEmpty()
    {
        // Arrange
        const string Source = "{\n\"classname\" \"worldspawn\"\n}\n";

        // Act
        Action parse = () => MapParser.Parse(Source);

        // Assert
        Assert.That(parse, Throws.TypeOf<NotImplementedException>());
    }
}
