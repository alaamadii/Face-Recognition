using FaceRecognition.Core.Models;

namespace FaceRecognition.Core.Tests.Models;

public sealed class DisplayLabelTests
{
    [Fact]
    public void Create_TrimsAndPreservesMetadataCharacters()
    {
        DisplayLabel label = DisplayLabel.Create("  ../Gönüllü A  ");

        Assert.Equal("../Gönüllü A", label.Value);
    }

    [Fact]
    public void Create_RejectsEmptyControlAndOversizedValues()
    {
        Assert.Throws<ArgumentException>(() => DisplayLabel.Create("  "));
        Assert.Throws<ArgumentException>(() => DisplayLabel.Create("A\nB"));
        Assert.Throws<ArgumentException>(() => DisplayLabel.Create(new string('x', DisplayLabel.MaximumLength + 1)));
    }
}
