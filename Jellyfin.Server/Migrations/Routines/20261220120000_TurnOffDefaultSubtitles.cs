using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Database.Implementations;
using Jellyfin.Database.Implementations.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Server.Migrations.Routines;

/// <summary>
/// XpertPlay starts playback with subtitles off. Users still on the old "Default" subtitle mode, which turns
/// on subtitles flagged default or forced, move to "None". A mode a user picked deliberately is kept.
/// </summary>
[JellyfinMigration("2026-12-20T12:00:00", nameof(TurnOffDefaultSubtitles), Stage = Stages.JellyfinMigrationStageTypes.CoreInitialisation)]
public class TurnOffDefaultSubtitles : IAsyncMigrationRoutine
{
    private readonly IDbContextFactory<JellyfinDbContext> _contextFactory;
    private readonly ILogger<TurnOffDefaultSubtitles> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TurnOffDefaultSubtitles"/> class.
    /// </summary>
    /// <param name="contextFactory">Db Context factory.</param>
    /// <param name="logger">The logger.</param>
    public TurnOffDefaultSubtitles(IDbContextFactory<JellyfinDbContext> contextFactory, ILogger<TurnOffDefaultSubtitles> logger)
    {
        _contextFactory = contextFactory;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task PerformAsync(CancellationToken cancellationToken)
    {
        var dbContext = await _contextFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
        await using (dbContext.ConfigureAwait(false))
        {
            var changed = await dbContext.Users
                .Where(u => u.SubtitleMode == SubtitlePlaybackMode.Default)
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.SubtitleMode, SubtitlePlaybackMode.None), cancellationToken)
                .ConfigureAwait(false);
            _logger.LogInformation("Turned default subtitles off for {Count} users", changed);
        }
    }
}
