using HerdrRing.Core;

namespace HerdrRing.Tests;

public class ProjectTests
{
    private const string Ls = """
        {"spaces":[
          {"id":"sp1","name":"a","folder":"C:\\a","machine":null,"active":false},
          {"id":"sp2","name":"b","folder":"C:\\b","machine":null,"active":true},
          {"id":"sp3","name":"r","folder":"/srv/r","machine":"server","active":false}],
         "recent":[{"name":"b","folder":"c:\\B\\"},{"name":"c","folder":"C:\\c"},{"name":"gone","folder":"C:\\gone"}]}
        """;

    [Fact]
    public void Lists_the_active_project_first_then_open_then_recent()
    {
        var projects = Project.ParseList(Ls, _ => true);
        Assert.Equal(["b", "a", "c", "gone"], projects.Select(p => p.Name));
        Assert.Equal([true, true, false, false], projects.Select(p => p.IsOpen));
        Assert.Equal([true, false, false, false], projects.Select(p => p.Active));
    }

    [Fact]
    public void Leaves_out_recent_projects_whose_folder_is_gone() =>
        Assert.DoesNotContain(Project.ParseList(Ls, f => !f.Contains("gone")), p => p.Name == "gone");

    [Fact]
    public void Open_projects_without_a_folder_are_all_listed_in_the_home_folder() // Herdr leaves the folder empty for home
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var projects = Project.ParseList("""{"spaces":[{"id":"sp1","name":"x","folder":""},{"id":"sp2","name":"y"}],"recent":[]}""");
        Assert.Equal([new Project("sp1", "x", home), new Project("sp2", "y", home)], projects);
    }

    [Fact]
    public void Path_as_a_name_is_shortened_to_its_last_part() =>
        Assert.Equal("kubak", new Project(null, @"C:\Users\kubak\", @"C:\Users\kubak").ShortName);

    [Theory]
    [InlineData("herdr-mx", "HM")]
    [InlineData("blog", "BL")]
    [InlineData("x", "X")]
    [InlineData("--", "--")]
    [InlineData("", "?")]
    public void Initials_come_from_the_first_two_words(string name, string expected) => Assert.Equal(expected, Initials.Of(name));
}
