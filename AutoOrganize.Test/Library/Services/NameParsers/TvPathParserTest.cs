using System.Text.RegularExpressions;
using AutoOrganize.Library.Models;
using AutoOrganize.Library.Services.NameParsers;
using AutoOrganize.Library.Services.NameParsers.Parsers;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace AutoOrganize.Test.Library.Services.NameParsers;

public class TvPathParserTest
{
    private readonly INameParserService _fileOnlyParser = new NameParserService(
        [new TvPathParser(new ParserOptions { MaxNestingLevel = 0 }),
            new MoviePathParser(new ParserOptions { MaxNestingLevel = 0 })],
        NullLogger<NameParserService>.Instance);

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
        var result = _fileOnlyParser.ParseTv(fileName);

        Assert.Equal(basic, result.IsComplete());
        Assert.Equal(all, result.IsComplete(requireAll: true));
    }

    [Theory]
    [InlineData("[2024].mkv", false, false)]
    [InlineData("电影.mkv", true, false)]
    [InlineData("电影.2024.mkv", true, true)]
    public void IsComplete_WithMovie_ChecksTitleBeforeYear(string fileName, bool basic, bool all)
    {
        var result = _fileOnlyParser.ParseMovie(fileName);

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
        Assert.NotNull(result.File.AdditionalInfo);
        Assert.Equal("字幕组", Assert.Single(result.File.AdditionalInfo.Tags).Tag);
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
    public void Parse_WithBracketedEpisode_KeepsOnlyFileTags()
    {
        var result = _parser.ParseTv("[XXX] [1] XXXX.mp4");

        Assert.Equal("XXXX", result.Title);
        Assert.Equal(1, result.Episode);
        Assert.NotNull(result.File.AdditionalInfo);
        Assert.Equal("XXX", Assert.Single(result.File.AdditionalInfo.Tags).Tag);
    }

    [Fact]
    public void Parse_WithMixedTags_TrimsAndDeduplicatesAcrossBracketStyles()
    {
        var result = _parser.ParseTv(Path.Combine("[目录]",
            "[ 字幕组 ] (简中) 剧名 [S02E03] [2024] （双语） [1080P] [HEVC] [10bit] [字幕组] [1080p] (1080p).mkv"));

        Assert.Equal("剧名", result.Title);
        Assert.Equal(2, result.Season);
        Assert.Equal(3, result.Episode);
        Assert.Equal(2024, result.Year);
        Assert.NotNull(result.File.AdditionalInfo);
        Assert.Equal(["字幕组", "简中", "双语", "1080P", "HEVC", "10bit", "1080p"],
            result.File.AdditionalInfo.Tags.Select(tag => tag.Tag));
    }

    [Theory]
    [InlineData("剧名.S01E01.mp4")]
    [InlineData("[S01] [01] 剧名 [] ( ) （）.mp4")]
    public void Parse_WithoutRemainingTags_ReturnsNoAdditionalInfo(string fileName)
    {
        Assert.Null(_parser.ParseTv(fileName).File.AdditionalInfo);
    }

    [Fact]
    public void ParseTv_WithNumericTag_KeepsNumberNotUsedAsEpisode()
    {
        var result = _parser.ParseTv("[888] 剧名 [02].mkv");

        Assert.Equal(2, result.Episode);
        Assert.NotNull(result.File.AdditionalInfo);
        Assert.Equal("888", Assert.Single(result.File.AdditionalInfo.Tags).Tag);
    }

    [Fact]
    public void ParseMovie_WithMixedTags_KeepsOnlyNonEmptyFileTagsAfterRemovingYear()
    {
        var result = _parser.ParseMovie(Path.Combine("[目录]", "[ 发行组 ] 电影 (2024) [01] ( HEVC ) （hevc） [ ].mkv"));

        Assert.Equal("电影", result.Title);
        Assert.Equal(2024, result.Year);
        Assert.NotNull(result.File.AdditionalInfo);
        Assert.Equal(["发行组", "01", "HEVC", "hevc"], result.File.AdditionalInfo.Tags.Select(tag => tag.Tag));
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
        Assert.NotNull(file.AdditionalInfo);
        Assert.Equal(["A", "HEVC"], file.AdditionalInfo.Tags.Select(tag => tag.Tag));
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
    public void Parse_WithTwoStrategies_MergesTagsAndKeepsFirstYear()
    {
        var options = new ParserOptions();
        options.YearRegexes[0] = new Regex(@"(?<year>2024)");
        var parser = new NameParserService(
            [new TvPathParser(new ParserOptions()), new TvPathParser(options)],
            NullLogger<NameParserService>.Instance);

        var result = parser.ParseTv("[A] 剧名 [S02E01] [2024] [2025].mp4");

        Assert.Equal(2025, result.Year);
        Assert.NotNull(result.File.AdditionalInfo);
        Assert.Equal(["A", "2024", "2025"], result.File.AdditionalInfo.Tags.Select(tag => tag.Tag));
    }

    [Fact]
    public void Parse_WithExistingFile_ReusesFileAcrossMediaTypesAndRetries()
    {
        var movie = _parser.ParseMovie("[A] 剧名 [HEVC].mp4");
        var info = movie.File.AdditionalInfo;
        Assert.NotNull(info);

        var first = _parser.ParseTv(movie.File);
        var second = _parser.ParseTv(first.File);
        var retry = _parser.ParseMovie(second.File);

        Assert.NotSame(first, second);
        Assert.Same(movie.File, first.File);
        Assert.Same(first.File, second.File);
        Assert.Same(second.File, retry.File);
        Assert.Same(info, retry.File.AdditionalInfo);
        Assert.Equal(["A", "HEVC"], info.Tags.Select(tag => tag.Tag));
    }

    [Fact]
    public void Parse_ConcurrentlyOnDifferentFiles_KeepsTagsSeparate()
    {
        Parallel.For(0, 64, i =>
        {
            var file = new SourceFile($"[组{i}] 剧名 [01] [HEVC] [hevc] [1080P].mp4");
            _parser.ParseTv(file);

            Assert.NotNull(file.AdditionalInfo);
            Assert.Equal([$"组{i}", "HEVC", "hevc", "1080P"], file.AdditionalInfo.Tags.Select(tag => tag.Tag));
        });
    }

    [Fact]
    public void Append_WithNewAndRepeatedTags_ReusesTagList()
    {
        var options = new ParserOptions();
        options.YearRegexes[0] = new Regex(@"(?<year>2024)");
        var parser = new NameParserService([new TvPathParser(options)], NullLogger<NameParserService>.Instance);
        var result = _parser.ParseTv("[A] 剧名 [01] [2024] [2025].mp4");
        Assert.NotNull(result.File.AdditionalInfo);
        var tags = result.File.AdditionalInfo.Tags;

        parser.Append(result);

        Assert.Same(tags, result.File.AdditionalInfo.Tags);
        Assert.Equal(["A", "2024", "2025"], tags.Select(tag => tag.Tag));
    }

    [Fact]
    public void FileNameTag_EqualityIsCaseSensitive()
    {
        var tag = new FileNameTag("HEVC");
        var other = new FileNameTag("hevc");

        Assert.NotEqual(tag, other);
        Assert.NotEqual(tag, new FileNameTag("AVC"));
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