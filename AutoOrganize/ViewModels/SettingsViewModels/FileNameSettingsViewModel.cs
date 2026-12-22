using System;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AutoOrganize.Library.Models;
using AutoOrganize.Library.Services.Config;
using AutoOrganize.Library.Services.Metadata.Models.Metadata;
using AutoOrganize.Library.Services.Metadata.Models.Metadata.Movie;
using AutoOrganize.Library.Services.Metadata.Models.Metadata.Tv;
using AutoOrganize.Library.Services.NameParsers;
using AutoOrganize.Library.Services.PathNameGenerators;
using AutoOrganize.Library.Services.PathNameGenerators.Configs;
using CommunityToolkit.Mvvm.ComponentModel;
using ViewModelRegistrationGenerator;

namespace AutoOrganize.ViewModels.SettingsViewModels;

[ViewModelRegistration(ViewModelLifetime.Singleton)]
public partial class FileNameSettingsViewModel : SettingsViewModelBase<FileNameGeneratorConfig>
{
    private readonly IFileNameGenerator _fileNameGenerator;
    private FileNameGeneratorConfig? _boundConfig;
    private TvFileNameGenerationConfig? _boundTv;
    private MovieFileNameGeneratorConfig? _boundMovie;

    private SourceFile PreviewEpisodeFile { get; set; }

    private SourceFile PreviewMovieFile { get; set; }

    private SeriesMetadata PreviewSeriesMetadata { get; set; }

    private SeasonMetadata PreviewSeasonMetadata { get; set; }

    private EpisodeMetadata PreviewEpisodeMetadata { get; set; }

    private MovieMetadata PreviewMovieMetadata { get; set; }

    [ObservableProperty]
    public partial FileNamePreview TvSeriesPreview { get; private set; }

    [ObservableProperty]
    public partial FileNamePreview TvSeasonPreview { get; private set; }

    [ObservableProperty]
    public partial FileNamePreview TvEpisodePreview { get; private set; }

    [ObservableProperty]
    public partial FileNamePreview MovieFolderPreview { get; private set; }

    [ObservableProperty]
    public partial FileNamePreview MoviePreview { get; private set; }

    public FileNameSettingsViewModel(IFileConfigManager configManager, IFileNameGenerator fileNameGenerator,
        INameParserService nameParser) : base(configManager)
    {
        _fileNameGenerator = fileNameGenerator;
        InitPreviewData(nameParser);
        PropertyChanged += OnConfigChanged;
        BindPreviews();
    }

    public override void ApplyConfig()
    {
        if (TvSeriesPreview.HasError || TvSeasonPreview.HasError || TvEpisodePreview.HasError ||
            MovieFolderPreview.HasError || MoviePreview.HasError)
            return;

        base.ApplyConfig();
    }

    private void BindPreviews()
    {
        if (_boundConfig is not null)
            _boundConfig.PropertyChanged -= OnConfigChanged;
        if (_boundTv is not null)
            _boundTv.PropertyChanged -= OnPatternChanged;
        if (_boundMovie is not null)
            _boundMovie.PropertyChanged -= OnPatternChanged;

        _boundConfig = NewConfig;
        _boundTv = NewConfig.TvFileNameGenerationConfig;
        _boundMovie = NewConfig.MovieFileNameGeneratorConfig;
        _boundConfig.PropertyChanged += OnConfigChanged;
        _boundTv.PropertyChanged += OnPatternChanged;
        _boundMovie.PropertyChanged += OnPatternChanged;
        UpdatePreviews();
    }

    private void OnConfigChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (sender != this || args.PropertyName == nameof(NewConfig))
            BindPreviews();
    }

    private void OnPatternChanged(object? sender, PropertyChangedEventArgs args) =>
        UpdatePreviews(args.PropertyName);

    private void UpdatePreviews(string? propertyName = null)
    {
        var tv = NewConfig.TvFileNameGenerationConfig;
        var movie = NewConfig.MovieFileNameGeneratorConfig;

        if (propertyName is null or nameof(tv.SeriesMetadataFolderPattern))
            TvSeriesPreview = CreatePreview(tv.SeriesMetadataFolderPattern,
                pattern => _fileNameGenerator.GetTvSeriesFileName(PreviewSeriesMetadata, pattern));
        if (propertyName is null or nameof(tv.SeasonMetadataFolderPattern))
            TvSeasonPreview = CreatePreview(tv.SeasonMetadataFolderPattern,
                pattern => _fileNameGenerator.GetTvSeasonFileName(PreviewSeasonMetadata, pattern));
        if (propertyName is null or nameof(tv.EpisodeNamePattern))
            TvEpisodePreview = CreatePreview(tv.EpisodeNamePattern,
                pattern => _fileNameGenerator.GetTvEpisodeFileName(PreviewEpisodeFile, PreviewEpisodeMetadata, pattern));
        if (propertyName is null or nameof(movie.MovieFolderPattern))
            MovieFolderPreview = CreatePreview(movie.MovieFolderPattern,
                pattern => _fileNameGenerator.GetMovieFolderName(PreviewMovieMetadata, pattern));
        if (propertyName is null or nameof(movie.MoviePattern))
            MoviePreview = CreatePreview(movie.MoviePattern,
                pattern => _fileNameGenerator.GetMovieFileName(PreviewMovieFile, PreviewMovieMetadata, pattern));
    }

    private static FileNamePreview CreatePreview(string pattern, Func<string, string> generate)
    {
        try
        {
            return new FileNamePreview { Text = generate(pattern) };
        }
        catch (FormatException e)
        {
            return new FileNamePreview { Text = e.Message, HasError = true };
        }
    }

    [MemberNotNull(nameof(PreviewEpisodeFile), nameof(PreviewMovieFile), nameof(PreviewSeriesMetadata),
        nameof(PreviewSeasonMetadata), nameof(PreviewEpisodeMetadata), nameof(PreviewMovieMetadata))]
    private void InitPreviewData(INameParserService nameParser)
    {
        PreviewEpisodeFile = nameParser.ParseTv("[字幕组] 假设这是文件原名 [01] [1080P] [HEVC].mkv").File;
        PreviewMovieFile = nameParser.ParseMovie("[发行组] 假设这是文件原名 [1080P] [HEVC].mkv").File;

        PreviewEpisodeMetadata = new EpisodeMetadata
        {
            Name = "废部！",
            Overview =
                "天然呆少女平泽唯刚刚步入高中生活，呆呆的她对于入部完全没有选择。而学院的轻音社因为曾经的社员都毕业的关系无人加入，而只有达到四个成员才不会被废部，可是，偏偏成员只有秋山澪和田井中律，这下该如何是好呢？而唯在阴差阳错的情况下把“轻音”当作“轻便、简单音乐”，又因小时候玩响板得到老师表扬，所以萌发申请入部的想法。另一方面，温柔可爱的千金大小姐琴吹䌷被田井中律强拉入社，于是，便有了贝司手秋山澪、鼓手田井中律以及键盘手琴吹䌷，就在大家满怀期待的等待唯到来时，又因为唯完全不会吉他，而决定告诉大家不想入部了。",
            AirDate = new DateTime(2009, 4, 3),
            EpisodeNumber = 1,
        };

        PreviewSeasonMetadata = new SeasonMetadata
        {
            Name = "轻音少女！",
            Overview =
                "新学年开始，高中一年级新生平泽唯在误将“轻音乐”当做了“轻便、简易的音乐”，而由于自己小时候玩响板得到老师表扬，于是萌发申请入部的想法。另一方面，樱丘高中“轻音部”因原来的部员全部毕业离校，此时轻音部新成员只有秋山澪和田井中律两人，无法满足部员至少四人的最低人数要求即将废部，这下该如何是好呢？此外，温柔可爱的千金小姐琴吹䌷被律强拉进入轻音部。于是，这四名高一女生机缘巧合聚在了一起，便有了吉他手平泽唯、贝司手秋山澪、鼓手田井中律以及键盘手琴吹䌷，轻音部的故事也由此展开。后来新成员中野梓加入轻音部，成为第二名吉他手。",
            AirDate = new DateTime(2009, 4, 3),
            SeasonNumber = 1,
        };
        PreviewSeasonMetadata.AddChild(PreviewEpisodeMetadata);

        PreviewSeriesMetadata = new SeriesMetadata
        {
            Name = "轻音少女",
            Overview =
                "春天，在新生决定社团的时候，田井中律硬拉着青梅竹马的秋山澪参观轻音部让其入部，在得知前辈们毕业后由于人数不足将面临闭部结局，秋山澪与琴吹䌷成为了轻音部成员，但离4人指标还差1位名额。这时，一名弄错了部名的少女平泽唯误打误撞之下填补了最后一位空位，但这位少女却是一个连乐谱也看不懂的新人，学习成绩又差。而就是这样的4名少女，却展开了奏响青春的音乐之旅。!",
            AirDate = new DateTime(2009, 4, 3),
            ProviderIds = new ProviderIds
            {
                ["tmdb"] = "42253",
            },
            OriginalName = "けいおん!",
            InProduction = false,
            Languages = [new CultureInfo("ja")],
            Countries = [new RegionInfo("jp")],
            Backdrops = null,
            Posters = null,
            Logos = null
        };
        PreviewSeriesMetadata.AddChild(PreviewSeasonMetadata);

        PreviewMovieMetadata = new MovieMetadata
        {
            Name = "悠哉日常大王剧场版：假期活动",
            Overview = "旭丘分校的学生只有5人。即使学年和性格都各不相同，也总是在四季变换中一同享受着乡村生活。某天，旭丘分校的众人在百货店的抽奖中抽到了特等奖冲绳旅行券。于是，大家利用暑假时间前往冲绳……",
            AirDate = new DateTime(2018, 8, 25),
            ProviderIds = new ProviderIds
            {
                ["tmdb"] = "494471",
            },
            OriginalName = "劇場版 のんのんびより ばけーしょん",
            Runtime = 77,
            //瞎编的
            Revenue = 123412341234,
            Languages = [new CultureInfo("ja")],
            Countries = [new RegionInfo("jp")]
        };
    }
}

public readonly struct FileNamePreview : IEquatable<FileNamePreview>
{
    public required string Text { get; init; }

    public bool HasError { get; init; }

    public bool Equals(FileNamePreview other)
    {
        return Text == other.Text && HasError == other.HasError;
    }

    public override bool Equals(object? obj)
    {
        return obj is FileNamePreview other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Text, HasError);
    }

    public static bool operator ==(FileNamePreview left, FileNamePreview right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(FileNamePreview left, FileNamePreview right)
    {
        return !(left == right);
    }
}
