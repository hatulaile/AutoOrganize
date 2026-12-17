using AutoOrganize.Library.Models;
using AutoOrganize.Library.Services.NameParsers;
using AutoOrganize.Library.Services.NameParsers.Parsers;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace AutoOrganize.Test.Library.Services.NameParsers;

public class TvPathParserTest
{
    private readonly INameParserService _parser = new NameParserService(
        [new TvPathParser(new ParserOptions()), new MoviePathParser(new ParserOptions())],
        NullLogger<NameParserService>.Instance);

    [Theory]
    [InlineData("[1].mp4", false, false)]
    [InlineData("剧名.S02.2024.mkv", false, false)]
    [InlineData("剧名.E01.mkv", true, false)]
    [InlineData("剧名.E01.2024.mkv", true, false)]
    [InlineData("剧名.S02E01.mkv", true, false)]
    [InlineData("剧名.S02E01.2024.mkv", true, true)]
    public void IsComplete_WithTv_ChecksTitleAndEpisodeBeforeSeasonAndYear(string fileName, bool basic, bool all)
    {
        var result = _parser.ParseTv(fileName);

        Assert.Equal(basic, result.IsComplete());
        Assert.Equal(all, result.IsComplete(requireAll: true));
    }

    [Theory]
    [InlineData("[2024].mkv", false, false)]
    [InlineData("电影.mkv", true, false)]
    [InlineData("电影.2024.mkv", true, true)]
    public void IsComplete_WithMovie_ChecksTitleBeforeYear(string fileName, bool basic, bool all)
    {
        var result = _parser.ParseMovie(fileName);

        Assert.Equal(basic, result.IsComplete());
        Assert.Equal(all, result.IsComplete(requireAll: true));
    }

    [Fact]
    public void Parse_WithEpisodeOnly_FillsMissingFieldsFromParentDirectories()
    {
        var path = Path.Combine("剧名 (2023)", "Season 02", "[字幕组] [01].mkv");

        var result = _parser.ParseTv(path);

        Assert.True(result.IsComplete(requireAll: true));
        Assert.Equal("剧名", result.Title);
        Assert.Equal(2023, result.Year);
        Assert.Equal(2, result.Season);
        Assert.Equal(1, result.Episode);
    }

    [Fact]
    public void Parse_WithMovieTitleOnly_FillsYearFromParentAndKeepsTitle()
    {
        var result = _parser.ParseMovie(Path.Combine("别名 (2024)", "电影.mkv"));

        Assert.True(result.IsComplete(requireAll: true));
        Assert.Equal("电影", result.Title);
        Assert.Equal(2024, result.Year);
    }

    [Fact]
    public void Append_WithExistingTvResult_FillsMissingFieldsAndKeepsOverrides()
    {
        var file = new SourceFile("[A] 剧名 [S02E03] [2024] [HEVC].mkv");
        var target = _parser.ParseTv(file);
        target.Title = "指定剧名";
        target.Season = null;
        target.Episode = 1;
        target.Year = null;

        _parser.Append(target);

        Assert.Same(file, target.File);
        Assert.Equal("指定剧名", target.Title);
        Assert.Equal(2, target.Season);
        Assert.Equal(1, target.Episode);
        Assert.Equal(2024, target.Year);
    }

    [Fact]
    public void Append_WithEpisodeOnly_UsesParentDirectoriesOfTargetFile()
    {
        var parser = new NameParserService([new TvPathParser(new ParserOptions { MaxNestingLevel = 0 })],
            NullLogger<NameParserService>.Instance);
        var target = parser.ParseTv(Path.Combine("剧名.S02E03", "[1].mp4"));
        Assert.False(target.IsComplete());

        _parser.Append(target);

        Assert.Equal("剧名", target.Title);
        Assert.Equal(2, target.Season);
        Assert.Equal(1, target.Episode);
    }

    [Fact]
    public void Append_WithMovie_FillsMissingYearAndKeepsOriginalFileAndTitle()
    {
        var parser = new NameParserService([new MoviePathParser(new ParserOptions { MaxNestingLevel = 0 })],
            NullLogger<NameParserService>.Instance);
        var file = new SourceFile(Path.Combine("别名.2024", "电影.mp4"));
        var target = parser.ParseMovie(file);
        Assert.Null(target.Year);

        _parser.Append(target);

        Assert.Same(file, target.File);
        Assert.Equal("电影", target.Title);
        Assert.Equal(2024, target.Year);
    }

    [Fact]
    public void Parse_WithMultipleStrategies_AppendsToSameResult()
    {
        const string fileName = "剧名.mp4";
        var first = new Mock<INameParserStrategy<TvParseResult>>();
        var second = new Mock<INameParserStrategy<TvParseResult>>();
        var parser = new NameParserService([first.Object, second.Object], NullLogger<NameParserService>.Instance);

        var result = parser.Parse<TvParseResult>(fileName);

        Assert.Equal(Path.GetFullPath(fileName), result.File.FileInfo.FullName);
        first.Verify(strategy => strategy.Append(result), Times.Once);
        second.Verify(strategy => strategy.Append(result), Times.Once);
    }

    [Fact]
    public void ParseAndAppend_WithoutMatchingStrategy_ThrowInvalidOperationException()
    {
        var parser = new NameParserService([new MoviePathParser(new ParserOptions())],
            NullLogger<NameParserService>.Instance);
        var target = _parser.ParseTv("剧名.mp4");

        Assert.Throws<InvalidOperationException>(() => parser.ParseTv("剧名.mp4"));
        Assert.Throws<InvalidOperationException>(() => parser.Append(target));
    }

    [Fact]
    public void Parse_WithExistingFile_ReusesFileAcrossMediaTypesAndRetries()
    {
        var movie = _parser.ParseMovie("[A] 剧名 [HEVC].mp4");

        var first = _parser.ParseTv(movie.File);
        var second = _parser.ParseTv(first.File);
        var retry = _parser.ParseMovie(second.File);

        Assert.NotSame(first, second);
        Assert.Same(movie.File, first.File);
        Assert.Same(first.File, second.File);
        Assert.Same(second.File, retry.File);
    }

    [Fact]
    public void Parse_WithTrailingSeparatedNumber_ParsesEpisode()
    {
        TvParseResult result = _parser.ParseTv("Sono Bisque Doll wa Koi wo Suru Season 2 - 21.mkv");

        Assert.Equal("Sono Bisque Doll wa Koi wo Suru", result.Title);
        Assert.Equal(2, result.Season);
        Assert.Equal(21, result.Episode);
    }

    [Fact]
    public void Parse_WithTrailingYear_DoesNotParseYearAsEpisode()
    {
        TvParseResult result = _parser.ParseTv("Sono Bisque Doll wa Koi wo Suru Season 2 - 2024.mkv");

        Assert.Null(result.Episode);
        Assert.Equal(2024, result.Year);
    }
}