using Lab6.Commands;
using Lab6.Logging;
using NUnit.Framework;

namespace Lab6.Tests.Logging;

public class SensitiveDataMaskingHelperTests
{
    [Test]
    public void ToSanitizedDictionaryShouldMaskSensitiveFields()
    {
        var command = new CommentCreateCommand
        {
            TaskId = 42,
            Text = "comment",
            AuthorEmail = "john.doe@example.com",
            ApiKey = "ABCDEFGH12345678"
        };

        var result = SensitiveDataMaskingHelper.ToSanitizedDictionary(command);

        Assert.That(result["AuthorEmail"], Is.EqualTo("j***e@e***m"));
        Assert.That(result["ApiKey"], Is.EqualTo("***REDACTED***"));
    }

    [Test]
    public void MaskApiKeyShouldKeepFirstAndLastFourChars()
    {
        var masked = SensitiveDataMaskingHelper.MaskApiKey("ABCDEFGH12345678");

        Assert.That(masked, Is.EqualTo("ABCD***5678"));
    }
}


