using Emby.Naming.Common;
using Emby.Naming.TV;
using Xunit;

namespace Jellyfin.Naming.Tests.TV;

/// <summary>
/// In a mixed library a folder is a series when a video directly inside it parses as an episode
/// without optimistic matching. These are real folder layouts that must land on the right side.
/// </summary>
public class SeriesFolderDetectionTests
{
    private readonly EpisodeResolver _resolver = new EpisodeResolver(new NamingOptions());

    [Theory]
    [InlineData("/media/Delhi Crime (2025) S03/Delhi Crime S03E01.mkv")]
    [InlineData("/media/Family Man (2025) S03/The Family Man S03E07.mkv")]
    [InlineData("/media/Mandala Murders (2025) 1080p S01 EP (01-08) - HQ HDRip - [Tel + Tam + Hin]/Mandala Murders S01E02.mkv")]
    [InlineData("/media/Trinity.2026.S01.1080p.WEBRip.10Bit.DDP5.1.x265-NeoNoir/Trinity.2026.S01E01.The.Boat.Comes.First.1080p.WEBRip.10Bit.DDP5.1.x265-NeoNoir.mkv")]
    [InlineData("/media/90's Middle Class Biopic (2024) 1080p S01 EP(01-06) Telugu TRUE WEB-DL - AVC - AAC - 4.5GB/www.5MovieRulz.pet - 90's Middle Class Biopic EP1.mkv")]
    public void EpisodeFile_HasEpisodeNumber(string path)
    {
        Assert.NotNull(_resolver.Resolve(path, false, true, false, fillExtendedInfo: false)?.EpisodeNumber);
    }

    [Theory]
    [InlineData("/media/Marriage/PrasannaVentatesh_1080_25fps.mp4")]
    [InlineData("/media/American Sniper (2014)/American Sniper (2014).mp4")]
    [InlineData("/media/Oppenheimer (2023) [1080p] [BluRay] [5.1] [YTS.MX]/Oppenheimer.2023.1080p.BluRay.x264.AAC5.1-[YTS.MX].mp4")]
    [InlineData("/media/Tomb Raider (2018) [BluRay] [1080p] [YTS.AM]/Tomb.Raider.mp4")]
    [InlineData("/media/3 BHK (2025) 1080p Telugu HQ WEB-DL - AVC - (DD+ 5.1 - 640kbps & AAC) - 2.9GB - ESub.mkv")]
    public void MovieFile_HasNoEpisodeNumber(string path)
    {
        Assert.Null(_resolver.Resolve(path, false, true, false, fillExtendedInfo: false)?.EpisodeNumber);
    }
}
