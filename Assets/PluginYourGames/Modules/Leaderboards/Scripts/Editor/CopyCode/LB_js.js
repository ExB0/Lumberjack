
function SetLeaderboard(name, score, extraData) {
    if (!ysdk) return;

    try {
        ysdk.leaderboards.setScore(name, score, extraData);
    } catch (e) {
        console.error('CRASH Set Leaderboard: ', e.message);
    }
}

let activeLeaderboardScoreRequest;

async function SyncLeaderboardScore(name, score, playerId, requestId) {
    activeLeaderboardScoreRequest = requestId;
    let success = false;
    let updated = false;
    const isCurrent = () => activeLeaderboardScoreRequest === requestId &&
        player?.isAuthorized() && player.getUniqueID() === playerId;

    try {
        if (!ysdk || !isCurrent() || !await ysdk.isAvailableMethod('leaderboards.getPlayerEntry')) return;

        let serverScore;
        try {
            serverScore = (await ysdk.leaderboards.getPlayerEntry(name)).score;
        } catch (error) {
            if (error?.code !== 'LEADERBOARD_PLAYER_NOT_PRESENT') throw error;
            serverScore = 0;
        }

        if (!isCurrent()) return;
        if (serverScore < score) {
            if (!await ysdk.isAvailableMethod('leaderboards.setScore') || !isCurrent()) return;
            await ysdk.leaderboards.setScore(name, score);
            updated = true;
        }
        success = true;
    } catch (error) {
        console.warn('Leaderboard score sync failed for ' + name, error);
    } finally {
        YG2Instance('LeaderboardScoreSynced', JSON.stringify({name, requestId, success, updated}));
    }
}

async function GetLeaderboard(nameLB, quantityTop, quantityAround, photoSize, auth) {
    const options = {quantityTop, includeUser: Boolean(auth), quantityAround};
    try {
        let response;
        try {
            response = await ysdk.leaderboards.getEntries(nameLB, options);
        } catch (error) {
            if (!options.includeUser || error?.code !== 'LEADERBOARD_PLAYER_NOT_PRESENT') throw error;
            response = await ysdk.leaderboards.getEntries(nameLB, {...options, includeUser: false});
        }

        const leaderboard = response.leaderboard;
        const description = leaderboard?.description;
        YG2Instance('LeaderboardEntries', JSON.stringify({
            technoName: nameLB,
            isDefault: Boolean(leaderboard?.default),
            isInvertSortOrder: Boolean(description?.invert_sort_order),
            decimalOffset: description?.score_format?.options?.decimal_offset ?? 0,
            type: description?.score_format?.type ?? description?.type ?? 'numeric',
            ...EntriesLB(response, photoSize)
        }));
    } catch (error) {
        console.warn('Leaderboard list failed for ' + nameLB, error);
        YG2Instance('LeaderboardEntries', JSON.stringify({
            technoName: nameLB,
            unavailable: true,
            ...EntriesLB({entries: []}, photoSize)
        }));
    }
}

function EntriesLB(res, photoSize) {
    let LbdEntriesText = '';
    let plCount = res.entries.length;

    let ranks = new Array(plCount);
    let photos = new Array(plCount);
    let names = new Array(plCount);
    let scores = new Array(plCount);
    let uniqueIDs = new Array(plCount);
    let extraDataArray = new Array(plCount);

    for (let i = 0; i < plCount; i++) {
        ranks[i] = res.entries[i].rank;
        scores[i] = res.entries[i].score;
        uniqueIDs[i] = res.entries[i].player.uniqueID;
        photos[i] = photoSize === "nonePhoto"
            ? "anonymous"
            : (res.entries[i].player.getAvatarSrc?.(photoSize) || "anonymous");

        if (res.entries[i].extraData == "" || res.entries[i].extraData == null)
            extraDataArray[i] = NO_DATA;
        else
            extraDataArray[i] = res.entries[i].extraData;

        const namePermission = res.entries[i].player.scopePermissions?.public_name;
        if ((namePermission != null && namePermission !== "allow") || !res.entries[i].player.publicName)
            names[i] = "anonymous";
        else
            names[i] = res.entries[i].player.publicName;

        LbdEntriesText += ranks[i] + '. ' + names[i] + ": " + scores[i] + '\n';
    }

    if (plCount === 0) {
        LbdEntriesText = 'no data';
    }

    let jsonPlayers = {
        "entries": LbdEntriesText,
        "ranks": ranks,
        "photos": photos,
        "names": names,
        "scores": scores,
        "uniqueIDs": uniqueIDs,
        "extraDataArray": extraDataArray
    };

    return jsonPlayers;
}