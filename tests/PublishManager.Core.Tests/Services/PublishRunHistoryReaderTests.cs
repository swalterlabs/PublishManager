using AutoFixture.Idioms;
using AwesomeAssertions;

using PublishManager.Core.Models;
using PublishManager.Core.Services;

using Xunit;

namespace PublishManager.Core.Tests.Services;

public sealed class PublishRunHistoryReaderTests
{
    [Theory, NSubstituteOmitAutoPropertiesTrueAutoData]
    public void Constructor_HasNullGuards(GuardClauseAssertion assertion)
    {
        assertion.Verify(typeof(PublishRunHistoryReader).GetConstructors());
    }

    [Theory, NSubstituteOmitAutoPropertiesTrueAutoData]
    public void Constructor_ReturnsInterfaceName(PublishRunHistoryReader sut)
    {
        sut.Should().BeAssignableTo<IPublishRunHistoryReader>();
    }

    [Theory, NSubstituteOmitAutoPropertiesTrueAutoData]
    public void Methods_HaveNullGuards(GuardClauseAssertion assertion)
    {
        assertion.Verify(typeof(PublishRunHistoryReader).GetMethods()
            .Where(method => !method.IsAbstract));
    }

    [Fact]
    public void LoadFor_WithExistingLogs_RestoresLatestResultAndRunTime()
    {
        var root = Path.Combine(
            Path.GetTempPath(),
            $"{nameof(PublishRunHistoryReaderTests)}-{Guid.NewGuid():N}");
        var logDirectory = Path.Combine(root, "_publish");
        var firstProjectPath = Path.Combine(root, "FirstProject", "scripts");
        var secondProjectPath = Path.Combine(root, "SecondProject", "scripts");
        Directory.CreateDirectory(logDirectory);
        var firstProject = CreateProject("FirstProject", firstProjectPath);
        var secondProject = CreateProject("SecondProject", secondProjectPath);
        var neverRunProject = CreateProject(
            "NeverRun",
            Path.Combine(root, "NeverRun", "scripts"));

        try
        {
            File.WriteAllLines(
                Path.Combine(logDirectory, "publish_20261226_120000.log"),
                [
                    $"2026-12-26 12:00:00 [INFO] Starte FirstProject (Pfad: {firstProjectPath})",
                    "2026-12-26 12:03:00 [INFO] ERFOLG: FirstProject erfolgreich veröffentlicht.",
                    $"2026-12-26 12:10:00 [INFO] Starting SecondProject (path: {secondProjectPath})",
                    "2026-12-26 12:12:00 [INFO] SUCCESS: SecondProject published successfully."
                ]);
            File.WriteAllLines(
                Path.Combine(logDirectory, "publish_20261227_110000.log"),
                [
                    $"2026-12-27 11:00:00 [INFO] Starting FirstProject (path: {firstProjectPath})",
                    "2026-12-27 11:04:00 [ERROR] ERROR: FirstProject exited with code 3."
                ]);
            File.WriteAllText(
                Path.Combine(logDirectory, "publish_errors_20261227_110000.log"),
                "2026-12-27 11:04:00 [ERROR] an error-log line without a project start");

            var sut = new PublishRunHistoryReader();

            sut.LoadFor([firstProject, secondProject, neverRunProject], root);

            firstProject.LastRunStatus.Should().Be("Failed (3)");
            firstProject.LastRunAt!.Value.DateTime.Should().Be(
                new DateTime(2026, 12, 27, 11, 0, 0));
            secondProject.LastRunStatus.Should().Be("Succeeded");
            secondProject.LastRunAt!.Value.DateTime.Should().Be(
                new DateTime(2026, 12, 26, 12, 10, 0));
            neverRunProject.LastRunStatus.Should().Be("Never run");
            neverRunProject.LastRunAt.Should().BeNull();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static PublishProject CreateProject(string name, string path) =>
        new(name, path, Path.Combine(path, "publish.ps1"));
}
