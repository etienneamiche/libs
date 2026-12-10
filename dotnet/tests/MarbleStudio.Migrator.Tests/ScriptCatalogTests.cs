using Shouldly;

namespace MarbleStudio.Migrator.Tests;

public sealed class ScriptCatalogTests
{
    // With four-digit numbers, name order and number order agree: this checks the loaded list, not a reordering.
    [Fact]
    public void Load_WhenNamesFollowTheConvention_ReturnsScriptsInNumberOrder()
    {
        using var folder = new ScriptFolder()
            .With("0002.12.add-status.sql", "ALTER TABLE invoice ADD COLUMN status text;")
            .With("0001.10.create-invoice.sql", "CREATE TABLE invoice (id int);")
            .With("README.md", "not a script");

        var scripts = ScriptCatalog.Load(folder.Path, out var errors);

        errors.ShouldBeEmpty();
        scripts.Select(s => s.Name).ShouldBe(["0001.10.create-invoice.sql", "0002.12.add-status.sql"]);
        scripts[0].Contents.ShouldBe("CREATE TABLE invoice (id int);");
    }

    [Theory]
    [InlineData("1.10.create.sql")]
    [InlineData("0001.create.sql")]
    [InlineData("0002.10.Create-Order.sql")]
    [InlineData("0001.10.create_invoice.sql")]
    [InlineData("0001.10.create-.sql")]
    [InlineData("0001.10.create.SQL")]
    [InlineData("00001.10.create.sql")]
    public void Load_WhenANameBreaksTheConvention_ReturnsNoScriptAndTheReason(string name)
    {
        using var folder = new ScriptFolder()
            .With("0001.10.create-invoice.sql", "CREATE TABLE invoice (id int);")
            .With(name, "SELECT 1;");

        var scripts = ScriptCatalog.Load(folder.Path, out var errors);

        scripts.ShouldBeEmpty();
        errors.ShouldHaveSingleItem().ShouldStartWith($"{name}: expected NNNN.<issue>.<slug>.sql");
    }

    [Fact]
    public void Load_WhenTwoScriptsShareANumber_ReturnsNoScriptAndTheReason()
    {
        using var folder = new ScriptFolder()
            .With("0001.10.create-invoice.sql", "CREATE TABLE invoice (id int);")
            .With("0001.11.create-customer.sql", "CREATE TABLE customer (id int);");

        var scripts = ScriptCatalog.Load(folder.Path, out var errors);

        scripts.ShouldBeEmpty();
        errors.ShouldHaveSingleItem().ShouldBe("Number 0001 used by several scripts: 0001.10.create-invoice.sql, 0001.11.create-customer.sql.");
    }

    [Fact]
    public void Load_WhenAScriptIsEmptyOrNotUtf8_ReturnsTheReasons()
    {
        using var folder = new ScriptFolder()
            .With("0001.10.empty.sql", "  \n")
            .WithBytes("0002.10.latin1.sql", [0x53, 0x45, 0x4C, 0xE9, 0x3B]);

        var scripts = ScriptCatalog.Load(folder.Path, out var errors);

        scripts.ShouldBeEmpty();
        errors.ShouldBe(["0001.10.empty.sql: empty script.", "0002.10.latin1.sql: not valid UTF-8."]);
    }

    [Fact]
    public void Load_WhenTheFolderDoesNotExist_ReturnsTheReason()
    {
        var missing = Path.Combine(Path.GetTempPath(), $"migrator-missing-{Guid.NewGuid():N}");

        var scripts = ScriptCatalog.Load(missing, out var errors);

        scripts.ShouldBeEmpty();
        errors.ShouldHaveSingleItem().ShouldBe($"Scripts folder not found: {missing}");
    }
}
