mergeInto(LibraryManager.library,
{
	SetLB_js: function (nameLB, score, extraData)
	{
        SetLeaderboard(UTF8ToString(nameLB), score, UTF8ToString(extraData));
	},
	
	SyncLeaderboardScore_js: function (name, score, playerId, requestId)
	{
		SyncLeaderboardScore(UTF8ToString(name), score, UTF8ToString(playerId), requestId);
	},

	GetLB_js: function (nameLB, quantityTop, quantityAround, photoSizeLB, auth)
	{
		GetLeaderboard(UTF8ToString(nameLB), quantityTop, quantityAround, UTF8ToString(photoSizeLB), auth);
	}
});