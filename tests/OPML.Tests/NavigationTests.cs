using Rocket.OPML;

namespace OPML.Tests;

public class NavigationTests
{
    private OpmlDocument CreateTestDocument()
    {
        return new OpmlDocument(
            Head.Empty,
            new Body([
                new Outline
                {
                    Text = "Tech",
                    Children = [
                        new Outline { Text = "Programming", Type = "rss", XmlUrl = "https://example.com/prog.xml" },
                        new Outline
                        {
                            Text = "Languages",
                            Children = [
                                new Outline { Text = "C#", Type = "rss", XmlUrl = "https://example.com/csharp.xml" },
                                new Outline { Text = "Python", Type = "rss", XmlUrl = "https://example.com/python.xml" }
                            ]
                        }
                    ]
                },
                new Outline
                {
                    Text = "News",
                    Type = "link",
                    Url = "https://news.example.com"
                }
            ]));
    }

    [Test]
    public async Task Descendants_ReturnsAllChildren()
    {
        var doc = CreateTestDocument();
        var tech = doc.Body.Outlines[0];

        var descendants = tech.Descendants().ToList();

        await Assert.That(descendants).HasCount().EqualTo(4); // Programming, Languages, C#, Python
        await Assert.That(descendants.Any(o => o.Text == "C#")).IsTrue();
    }

    [Test]
    public async Task DescendantsAndSelf_IncludesSelf()
    {
        var doc = CreateTestDocument();
        var tech = doc.Body.Outlines[0];

        var all = tech.DescendantsAndSelf().ToList();

        await Assert.That(all).HasCount().EqualTo(5); // Tech + 4 descendants
        await Assert.That(all.First().Text).IsEqualTo("Tech");
    }

    [Test]
    public async Task AllOutlines_ReturnsAllInDocument()
    {
        var doc = CreateTestDocument();

        var all = doc.AllOutlines().ToList();

        await Assert.That(all).HasCount().EqualTo(6); // Tech, Programming, Languages, C#, Python, News
    }

    [Test]
    public async Task FindByType_ReturnsMatchingOutlines()
    {
        var doc = CreateTestDocument();

        var rssFeeds = doc.FindByType("rss").ToList();

        await Assert.That(rssFeeds).HasCount().EqualTo(3);
        await Assert.That(rssFeeds.All(o => o.Type == "rss")).IsTrue();
    }

    [Test]
    public async Task RssFeeds_ReturnsRssOutlines()
    {
        var doc = CreateTestDocument();

        var feeds = doc.RssFeeds().ToList();

        await Assert.That(feeds).HasCount().EqualTo(3);
    }

    [Test]
    public async Task FindOutlines_WithPredicate_ReturnsMatches()
    {
        var doc = CreateTestDocument();

        var matches = doc.FindOutlines(o => o.Text.Contains("a", StringComparison.OrdinalIgnoreCase)).ToList();

        await Assert.That(matches.Any(o => o.Text == "Languages")).IsTrue();
        await Assert.That(matches.Any(o => o.Text == "Programming")).IsTrue();
    }

    [Test]
    public async Task WithDepth_ReturnsCorrectDepths()
    {
        var doc = CreateTestDocument();

        var withDepth = doc.WithDepth().ToList();

        await Assert.That(withDepth.First(x => x.Outline.Text == "Tech").Depth).IsEqualTo(0);
        await Assert.That(withDepth.First(x => x.Outline.Text == "Programming").Depth).IsEqualTo(1);
        await Assert.That(withDepth.First(x => x.Outline.Text == "C#").Depth).IsEqualTo(2);
    }

    [Test]
    public async Task FindByCategory_ReturnsMatchingOutlines()
    {
        var doc = new OpmlDocument(
            Head.Empty,
            new Body([
                new Outline { Text = "Feed 1", Categories = [Category.Parse("/tech/programming")] },
                new Outline { Text = "Feed 2", Categories = [Category.Parse("/news")] },
                new Outline { Text = "Feed 3", Categories = [Category.Parse("/tech/hardware")] }
            ]));

        var techFeeds = doc.FindByCategory("/tech").ToList();

        await Assert.That(techFeeds).HasCount().EqualTo(2);
        await Assert.That(techFeeds.Any(o => o.Text == "Feed 1")).IsTrue();
        await Assert.That(techFeeds.Any(o => o.Text == "Feed 3")).IsTrue();
    }
}
