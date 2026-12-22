using AutoOrganize.Library.Models;
using AutoOrganize.Library.Services.NameParsers;
using AutoOrganize.Library.Services.NameParsers.Parsers;
using AutoOrganize.Library.Services.PathNameGenerators;
using AutoOrganize.Test.Utils;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace AutoOrganize.Test.Library.Services.FileNameGenerators;

public class FileNameGeneratorTest
{
    private readonly ParserOptions _options = new();
    private readonly FileNameGenerator _generator;

    public FileNameGeneratorTest()
    {
        Mock<ILogger<FileNameGenerator>> mock = new Mock<ILogger<FileNameGenerator>>();
        _generator = new FileNameGenerator(mock.Object, _options);
    }

    [Fact]
    public void GetTvSeriesFileName_WithCustomPatternContainingSnSonAndYear_ReturnsFormattedString()
    {
        var metadata = MetadataUtils.CreateSeriesMetadataExample();

        string name = _generator.GetTvSeriesFileName(metadata, "{sn}.{son}.{year}");

        Assert.Equal("轻音少女.けいおん!.2009", name);
    }

    [Fact]
    public void GetTvSeriesFileName_WithDefaultOptions_ReturnsSeriesNameAndYearOnly()
    {
        var metadata = MetadataUtils.CreateSeriesMetadataExample();

        string name = _generator.GetTvSeriesFileName(metadata);

        Assert.Equal("轻音少女.2009", name);
    }

    [Fact]
    public void GetTvSeasonFileName_WithCustomPatternContainingMultipleFields_ReturnsFormattedString()
    {
        var metadata = MetadataUtils.CreateSeasonMetadataExample();

        string name = _generator.GetTvSeasonFileName(metadata, "{sn}.{son}.{snn}.{year}.{s0}");

        Assert.Equal("轻音少女.けいおん!.轻音少女！.2009.1", name);
    }

    [Fact]
    public void GetTvSeasonFileName_WithDefaultOptions_ReturnsSeasonWithTwoDigitPadding()
    {
        var metadata = MetadataUtils.CreateSeasonMetadataExample();

        string name = _generator.GetTvSeasonFileName(metadata);

        Assert.Equal("Season 01", name);
    }

    [Theory]
    [InlineData("{s0}", "1")]
    [InlineData("{s00}", "01")]
    [InlineData("{s000}", "001")]
    [InlineData("{s0000}", "0001")]
    public void GetTvSeasonFileName_WithSeasonNumberPaddingPattern_ReturnsCorrectlyPaddedNumber(string input,
        string expected)
    {
        var metadata = MetadataUtils.CreateSeasonMetadataExample();
        string name = _generator.GetTvSeasonFileName(metadata, input);
        Assert.Equal(expected, name);
    }

    [Fact]
    public void GetTvEpisodeFileName_WithCustomPatternContainingAllFields_ReturnsFormattedString()
    {
        var metadata = MetadataUtils.CreateEpisodeMetadataExample();

        string name =
            _generator.GetTvEpisodeFileName(new SourceFile("1.mkv"), metadata,
                "{sn}.{son}.{snn}.{en}.{s0}.{e0}.{year}.{fn}.{ext}");

        Assert.Equal("轻音少女.けいおん!.轻音少女！.废部！.1.1.2009.1.mkv", name);
    }

    [Fact]
    public void GetTvEpisodeFileName_WithDefaultOptions_ReturnsStandardNamingWithSeasonAndEpisode()
    {
        var metadata = MetadataUtils.CreateEpisodeMetadataExample();

        string name = _generator.GetTvEpisodeFileName(new SourceFile("1.mkv"), metadata);

        Assert.Equal("轻音少女.S01E01 - 废部！.mkv", name);
    }

    [Theory]
    [InlineData("{s0}{e0}", "11")]
    [InlineData("{s00}{e00}", "0101")]
    [InlineData("{s000}{e000}", "001001")]
    [InlineData("{s0000}{e0000}", "00010001")]
    public void GetTvEpisodeFileName_WithSeasonAndEpisodeNumberPaddingPattern_ReturnsConcatenatedNumbers(string input,
        string expected)
    {
        var metadata = MetadataUtils.CreateEpisodeMetadataExample();
        string name = _generator.GetTvEpisodeFileName(new SourceFile("1.mkv"), metadata, input);
        Assert.Equal(expected, name);
    }

    [Fact]
    public void GetMovieFolderName_WithCustomPatternContainingNameOnameAndYear_ReturnsFormattedString()
    {
        var metadata = MetadataUtils.CreateMovieMetadataExample();

        string name = _generator.GetMovieFolderName(metadata, "{name}.{oname}.{year}");

        Assert.Equal("悠哉日常大王剧场版：假期活动.劇場版 のんのんびより ばけーしょん.2018", name);
    }

    [Fact]
    public void GetMovieFolderName_WithDefaultOptions_ReturnsMovieNameAndYearOnly()
    {
        var metadata = MetadataUtils.CreateMovieMetadataExample();

        string name = _generator.GetMovieFolderName(metadata);

        Assert.Equal("悠哉日常大王剧场版：假期活动.2018", name);
    }

    [Fact]
    public void GetMovieFileName_WithCustomPatternContainingAllFields_ReturnsFormattedString()
    {
        var metadata = MetadataUtils.CreateMovieMetadataExample();

        string name = _generator.GetMovieFileName(
            new SourceFile("1.mkv"), metadata, "{name}.{oname}.{year}.{fn}.{ext}");

        Assert.Equal("悠哉日常大王剧场版：假期活动.劇場版 のんのんびより ばけーしょん.2018.1.mkv", name);
    }

    [Fact]
    public void GetMovieFileName_WithNestedBraces_UsesOuterBracesAsTokenBoundary()
    {
        var metadata = MetadataUtils.CreateMovieMetadataExample();

        string name = _generator.GetMovieFileName(new SourceFile("1.mkv"), metadata, "A{fn{ext}}B");

        Assert.Equal("A{fn{ext}}B", name);
    }

    [Fact]
    public void GetMovieFileName_WithDefaultOptions_ReturnsMovieNameAndYearWithExtension()
    {
        var metadata = MetadataUtils.CreateMovieMetadataExample();
        string name = _generator.GetMovieFileName(new SourceFile("悠哉日常大王剧场版：假期活动.mkv"), metadata);
        Assert.Equal("悠哉日常大王剧场版：假期活动.2018.mkv", name);
    }

    [Theory]
    [InlineData("}{fn}{}", "}1{}")]
    [InlineData("{{fn}", "{fn}")]
    [InlineData("{12{fn}4}{ext}", "{12{fn}4}mkv")]
    [InlineData("{something}{extra}", "{something}{extra}")]
    [InlineData("{tags::w=[]}", "")]
    public void GetMovieFileName_WithLiteralOrUnknownTokens_PreservesText(string pattern, string expected)
    {
        var metadata = MetadataUtils.CreateMovieMetadataExample();
        Assert.Equal(expected, _generator.GetMovieFileName(new SourceFile("1.mkv"), metadata, pattern));
    }

    [Theory]
    [InlineData("{tag} {tag} {tags}", "ANi VIP 1080P 720P HEVC AAC")]
    [InlineData("{tag:VIP}{tag:VIP}{tag:VIP:a}", "VIPVIP")]
    [InlineData("{tags::c=2}-{tags}", "ANi VIP-1080P 720P HEVC AAC")]
    [InlineData("{tags:#size:x=720P:w=[]}{tag:720P:w=()}", "[1080P](720P)")]
    [InlineData("{tags:HEVC;VIP:s=,}", "VIP,HEVC")]
    [InlineData("{tags:$\"^\\d{3,4}P$\":w=[]:s=,}", "[1080P],[720P]")]
    [InlineData("{tags:#size:wrap=[]:sep=@\" - \"}", "[1080P] - [720P]")]
    [InlineData("{tag:vip:w=[]}{tag:vip:i:w=[]}", "[VIP]")]
    [InlineData("{tag:VIP:w=,}{tags:HEVC;AAC:w=,}", "VIP,HEVC,AAC")]
    [InlineData("{tags::exclude=#size;vip:ignorecase:count=2}", "ANi HEVC")]
    [InlineData("{tag:missing:w=[]}{tag:missing:w=,}{tags:missing:w=[]}", "")]
    [InlineData("{tag::w=[]} {sn}.S{s00}E{e00} {tags::x=VIP:w=[]}.{ext}",
        "[ANi] 轻音少女.S01E01 [1080P][720P][HEVC][AAC].mkv")]
    public void GetTvEpisodeFileName_WithTags_ConsumesOnlyEmittedTagsPerGeneration(string pattern, string expected)
    {
        var metadata = MetadataUtils.CreateEpisodeMetadataExample();
        var file = new SourceFile("1.mkv");
        file.AddTags(new FileNameTag("ANi"), new FileNameTag("VIP"), new FileNameTag("1080P"),
            new FileNameTag("720P"), new FileNameTag("HEVC"), new FileNameTag("AAC"));

        Assert.Equal(expected, _generator.GetTvEpisodeFileName(file, metadata, pattern));
        Assert.Equal(expected, _generator.GetTvEpisodeFileName(file, metadata, pattern));
    }

    [Fact]
    public void GetMovieFileName_WithEscapesAndQuotes_MatchesOriginalValues()
    {
        var file = new SourceFile("1.mkv");
        file.AddTags(new FileNameTag("A;B"), new FileNameTag("x}y"), new FileNameTag("{fn}"), new FileNameTag("#size"));
        var metadata = MetadataUtils.CreateMovieMetadataExample();
        const string pattern = """{tags:A\;B;@"x}y";{fn};\#size:w=[]}.{ext}""";

        Assert.Equal("[A;B][x}y][{fn}][#size].mkv", _generator.GetMovieFileName(file, metadata, pattern));
    }

    [Theory]
    [InlineData("vip;HEVC", "[VIP][HEVC]-vip")]
    [InlineData("HEVC", "[HEVC]-VIP vip")]
    public void GetMovieFileName_WithNamedRule_ConsumesOnlySelectedTags(string rule, string expected)
    {
        var file = new SourceFile("1.mkv");
        file.AddTags(new FileNameTag("VIP"), new FileNameTag("vip"), new FileNameTag("HEVC"));
        var metadata = MetadataUtils.CreateMovieMetadataExample();
        const string pattern = "{tags:#selected:i:w=[]}-{tags}";
        _options.TagRules["selected"] = rule;

        Assert.Equal(expected, _generator.GetMovieFileName(file, metadata, pattern));
    }

    [Theory]
    [InlineData("{tags::c=0}")]
    [InlineData("{tags::count=1:c=2}")]
    [InlineData("{tags::w=abc}")]
    [InlineData("{tags::s=/}")]
    [InlineData("{tag::c=2}")]
    [InlineData("{tag::s=,}")]
    [InlineData("{tags::z=3}")]
    [InlineData("{tags::x=}")]
    [InlineData("{tags:#unknown}")]
    [InlineData("{tags:$\"[\"}")]
    [InlineData("{tags:@\"x}")]
    public void GetMovieFileName_WithInvalidToken_ReportsPosition(string pattern)
    {
        var file = new SourceFile("1.mkv");
        var metadata = MetadataUtils.CreateMovieMetadataExample();
        var error = Assert.Throws<FormatException>(() => _generator.GetMovieFileName(file, metadata, "A" + pattern));
        Assert.Contains("第 2 个字符", error.Message);
    }

    [Theory]
    [InlineData("A{fn")]
    [InlineData("A{unknown")]
    [InlineData("A{tags")]
    [InlineData("A{tags::c=0}")]
    public void GetMovieFileName_WithMalformedPattern_ReportsPosition(string pattern)
    {
        var file = new SourceFile("1.mkv");
        var metadata = MetadataUtils.CreateMovieMetadataExample();
        var error = Assert.Throws<FormatException>(() => _generator.GetMovieFileName(file, metadata, pattern));

        Assert.Contains("第 2 个字符", error.Message);
    }

    [Fact]
    public void GetMovieFileName_WithInvalidRegex_ThrowsBeforeNextToken()
    {
        var file = new SourceFile("1.mkv");
        file.AddTags(new FileNameTag("VIP"));
        var metadata = MetadataUtils.CreateMovieMetadataExample();
        const string pattern = """{tags:$"["}{tags}""";

        var error = Assert.Throws<FormatException>(() => _generator.GetMovieFileName(file, metadata, pattern));
        Assert.Contains("正则表达式无效", error.Message);
    }

    [Fact]
    public void GetTvEpisodeFileName_WithParsedSource_ExcludesEpisodeTagAndReusesTemplateConcurrently()
    {
        var parser = new NameParserService([new TvPathParser(_options)], NullLogger<NameParserService>.Instance);
        var file = parser.ParseTv("[XXX] [01] 轻音少女 [1080P].mkv").File;
        var metadata = MetadataUtils.CreateEpisodeMetadataExample();
        const string pattern = "{tag::w=[]} {sn}.S{s00}E{e00}{tags:#size:w=[]}.{ext}";

        Parallel.For(0, 32, _ =>
        {
            string name = _generator.GetTvEpisodeFileName(file, metadata, pattern);
            Assert.Equal("[XXX] 轻音少女.S01E01[1080P].mkv", name);
        });
    }
}