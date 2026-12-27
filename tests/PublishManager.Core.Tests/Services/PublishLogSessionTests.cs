using PublishManager.Core.Services;

namespace PublishManager.Core.Tests.Services;

public sealed class PublishLogSessionTests
{
    [Theory, NSubstituteOmitAutoPropertiesTrueAutoData]
    public void Constructor_HasNullGuards(GuardClauseAssertion assertion)
    {
        assertion.Verify(typeof(PublishLogSession).GetConstructors());
    }

    [Theory, NSubstituteOmitAutoPropertiesTrueAutoData]
    public void Constructor_ReturnsInterfaceName(
        string logPath,
        string errorLogPath)
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var sut = new PublishLogSession(
                Path.Combine(root, Path.GetFileName(logPath) + ".log"),
                Path.Combine(root, Path.GetFileName(errorLogPath) + ".log"));

            sut.Should().BeAssignableTo<IPublishLogSession>();
            sut.Dispose();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Theory, NSubstituteOmitAutoPropertiesTrueAutoData]
    public void Methods_HaveNullGuards(GuardClauseAssertion assertion)
    {
        assertion.Verify(typeof(PublishLogSession).GetMethods()
                                                  .Where(method => !method.IsAbstract
                                                                   & !method.Name.StartsWith("Dispose")
                                                                   & !method.Name.StartsWith("get_")));
    }

    [Theory, NSubstituteOmitAutoPropertiesTrueAutoData]
    public void WriteScriptOutput_ReturnsAndLogsEachEntry(
        string projectName,
        string streamName)
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var logPath = Path.Combine(root, "publish.log");
        var errorLogPath = Path.Combine(root, "errors.log");

        try
        {
            IReadOnlyList<string> entries;
            using (var sut = new PublishLogSession(logPath, errorLogPath))
            {
                entries = sut.WriteScriptOutput(
                    projectName,
                    $"build warning: test{Environment.NewLine}Completed",
                    streamName);
            }

            entries.Should().HaveCount(2);
            entries[0].Should().Contain("[WARNING]");
            entries[1].Should().Contain("[INFO]");
            File.ReadAllText(errorLogPath).Should().Contain("build warning: test");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}