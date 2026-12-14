using Emby.Naming.Common;
using Emby.Naming.Video;
using Xunit;

namespace Jellyfin.Naming.Tests.Video
{
    public sealed class CleanStringTests
    {
        private readonly NamingOptions _namingOptions = new NamingOptions();

        [Theory]
        [InlineData("Super movie 480p.mp4", "Super movie")]
        [InlineData("Super movie Multi.mp4", "Super movie")]
        [InlineData("Super movie 480p 2001.mp4", "Super movie")]
        [InlineData("Super movie [480p].mp4", "Super movie")]
        [InlineData("480 Super movie [tmdbid=12345].mp4", "480 Super movie")]
        [InlineData("Crouching.Tiger.Hidden.Dragon.4k.mkv", "Crouching.Tiger.Hidden.Dragon")]
        [InlineData("Crouching.Tiger.Hidden.Dragon.UltraHD.mkv", "Crouching.Tiger.Hidden.Dragon")]
        [InlineData("Crouching.Tiger.Hidden.Dragon.UHD.mkv", "Crouching.Tiger.Hidden.Dragon")]
        [InlineData("Crouching.Tiger.Hidden.Dragon.HDR.mkv", "Crouching.Tiger.Hidden.Dragon")]
        [InlineData("Crouching.Tiger.Hidden.Dragon.HDC.mkv", "Crouching.Tiger.Hidden.Dragon")]
        [InlineData("Crouching.Tiger.Hidden.Dragon-HDC.mkv", "Crouching.Tiger.Hidden.Dragon")]
        [InlineData("Crouching.Tiger.Hidden.Dragon.BDrip.mkv", "Crouching.Tiger.Hidden.Dragon")]
        [InlineData("Crouching.Tiger.Hidden.Dragon.BDrip-HDC.mkv", "Crouching.Tiger.Hidden.Dragon")]
        [InlineData("Crouching.Tiger.Hidden.Dragon.4K.UltraHD.HDR.BDrip-HDC.mkv", "Crouching.Tiger.Hidden.Dragon")]
        [InlineData("Last.Call.for.Nowhere.WEB-DL.1080p", "Last.Call.for.Nowhere")]
        [InlineData("[HorribleSubs] Made in Abyss - 13 [720p].mkv", "Made in Abyss")]
        [InlineData("[Tsundere] Kore wa Zombie Desu ka of the Dead [BDRip h264 1920x1080 FLAC]", "Kore wa Zombie Desu ka of the Dead")]
        [InlineData("[Erai-raws] Jujutsu Kaisen - 03 [720p][Multiple Subtitle].mkv", "Jujutsu Kaisen")]
        [InlineData("[OCN] 애타는 로맨스 720p-NEXT", "애타는 로맨스")]
        [InlineData("[tvN] 혼술남녀.E01-E16.720p-NEXT", "혼술남녀")]
        [InlineData("[tvN] 연애말고 결혼 E01~E16 END HDTV.H264.720p-WITH", "연애말고 결혼")]
        [InlineData("2026年01月10日23時00分00秒-[新]TRIGUN　STARGAZE[字].mp4", "2026年01月10日23時00分00秒-[新]TRIGUN　STARGAZE")]
        // FIXME: [InlineData("After The Sunset - [0004].mkv", "After The Sunset")]
        public void CleanStringTest_NeedsCleaning_Success(string input, string expectedName)
        {
            Assert.True(VideoResolver.TryCleanString(input, _namingOptions, out var newName));
            Assert.Equal(expectedName, newName);
        }

        [Theory]
        [InlineData("www.5MovieRulz.group - Anumana Pakshi", "Anumana Pakshi")]
        [InlineData("www.5MovieRulz.pet - 90's Middle Class Biopic EP1", "90's Middle Class Biopic EP1")]
        [InlineData("www.5MovieRulz.dating - 3 BHK (2025) 1080p Telugu HQ WEB-DL", "3 BHK (2025) 1080p Telugu HQ WEB-DL")]
        [InlineData("Oppenheimer (2023) [1080p] [BluRay] [5.1] [YTS.MX]", "Oppenheimer (2023) [1080p] [BluRay] [5.1]")]
        [InlineData("Dirty.Angels.2024.1080p.WEBRip.x264.AAC5.1-[YTS.MX]", "Dirty.Angels.2024.1080p.WEBRip.x264.AAC5.1")]
        [InlineData("[ www.site.to ] Movie.Name.2021", "Movie.Name.2021")]
        [InlineData("Movie Name - www.SomeSite.com", "Movie Name")]
        [InlineData("Movie Name (www.site.com) 1080p", "Movie Name 1080p")]
        [InlineData("Movie - www.site.com - 1080p", "Movie - 1080p")]
        [InlineData("https://site.org/page Movie Name", "Movie Name")]
        [InlineData("www.Site.com.Movie.Name.2021", "Movie.Name.2021")]
        public void StripUrls_NameWithUrl_RemovesIt(string input, string expectedName)
        {
            Assert.Equal(expectedName, CleanStringParser.StripUrls(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("Back.to.the.Future")]
        [InlineData("Mr.Robot")]
        [InlineData("S.H.I.E.L.D.")]
        [InlineData("Super movie [5.1] [1080p] [tmdbid=12345]")]
        [InlineData("[HorribleSubs] Made in Abyss - 13 [720p]")]
        [InlineData("Movie Name - SomeSite.net")] // A bare site name outside brackets looks like a dotted title, so it is left alone.
        [InlineData("www.RachelOrmont.com")] // Nothing else would be left.
        public void StripUrls_NameWithoutUrl_Unchanged(string input)
        {
            Assert.Equal(input, CleanStringParser.StripUrls(input));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("Super movie(2009).mp4")]
        [InlineData("[rec].mkv")]
        [InlineData("American.Psycho.mkv")]
        [InlineData("American Psycho.mkv")]
        [InlineData("Run lola run (lola rennt) (2009).mp4")]
        [InlineData("2026年01月05日00時55分00秒-[新]違国日記【ＡＮｉＭｉＤＮｉＧＨＴ！！！】＃１.mp4")]
        public void CleanStringTest_DoesntNeedCleaning_False(string? input)
        {
            Assert.False(VideoResolver.TryCleanString(input, _namingOptions, out var newName));
            Assert.True(string.IsNullOrEmpty(newName));
        }
    }
}
