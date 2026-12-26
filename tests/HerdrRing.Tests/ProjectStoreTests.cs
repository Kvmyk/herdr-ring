using HerdrRing.Core;

namespace HerdrRing.Tests;

public sealed class ProjectStoreTests : IDisposable
{
    private readonly TempFolder _temp = new();

    private string FilePath => Path.Combine(_temp.Root, "projects.json");

    public void Dispose() => _temp.Dispose();

    [Fact]
    public void Keeps_the_order_and_marks_everything_closed() // ids are only valid while Herdr runs
    {
        var (b, c) = (this.Folder("b"), this.Folder("c"));
        new ProjectStore(this.FilePath).Save([new("sp1", "b", b, true), new(null, "c", c)]);
        Assert.Equal([new Project(null, "b", b), new Project(null, "c", c)], new ProjectStore(this.FilePath).Load());
    }

    [Fact]
    public void Deleted_folders_and_repeated_ones_are_not_loaded()
    {
        var b = this.Folder("b");
        new ProjectStore(this.FilePath).Save([new("sp1", "b", b), new("sp2", "again", b), new(null, "gone", Path.Combine(_temp.Root, "gone"))]);
        Assert.Equal("b", Assert.Single(new ProjectStore(this.FilePath).Load()).Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("[null,{\"Name\":\"x\"}]")]
    public void Broken_file_means_no_projects_and_can_be_rewritten(string content)
    {
        var store = new ProjectStore(_temp.Write("projects.json", content));
        Assert.Empty(store.Load());
        store.Save([new(null, "c", this.Folder("c"))]);
        Assert.Single(new ProjectStore(this.FilePath).Load());
    }

    [Fact]
    public void Missing_folder_is_created()
    {
        var file = Path.Combine(_temp.Root, "new", "projects.json");
        new ProjectStore(file).Save([]);
        Assert.True(File.Exists(file));
    }

    [Fact]
    public void Unchanged_projects_are_not_written_again()
    {
        var store = new ProjectStore(this.FilePath);
        store.Save([new("sp1", "b", @"C:\b")]);
        File.Delete(this.FilePath);
        store.Save([new("sp2", "b", @"C:\b")]);
        Assert.False(File.Exists(this.FilePath));
    }

    private string Folder(string name) => Directory.CreateDirectory(Path.Combine(_temp.Root, name)).FullName;
}
