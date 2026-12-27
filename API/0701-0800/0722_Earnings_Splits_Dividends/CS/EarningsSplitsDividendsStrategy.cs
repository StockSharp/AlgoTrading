namespace StockSharp.Samples.Strategies;

using System;
using System.Collections.Generic;
using System.Linq;

using Ecng.Common;

using StockSharp.Algo;
using Ecng.Logging;
using StockSharp.Algo.Strategies;
using StockSharp.BusinessEntities;
using StockSharp.Messages;

/// <summary>Subscribes to corporate news, filters action headlines and records matching announcements without trading.</summary>
public class EarningsSplitsDividendsStrategy : Strategy
{
	private readonly StrategyParam<bool> _isEarningsEnabled;
	private readonly StrategyParam<bool> _isSplitsEnabled;
	private readonly StrategyParam<bool> _isDividendsEnabled;
	private readonly HashSet<string> _seen = new(StringComparer.Ordinal);
	/// <summary>Number of distinct matching corporate announcements.</summary>
	public int AnnouncementCount { get; private set; }
	/// <summary>Latest matching headline.</summary>
	public string LastHeadline { get; private set; } = string.Empty;

	/// <summary>Initializes the strategy parameters.</summary>
	public EarningsSplitsDividendsStrategy()
	{
		_isEarningsEnabled = Param<bool>(nameof(IsEarningsEnabled), true).SetDisplay(nameof(IsEarningsEnabled), "IsEarningsEnabled switch.", "Parameters");
		_isSplitsEnabled = Param<bool>(nameof(IsSplitsEnabled), true).SetDisplay(nameof(IsSplitsEnabled), "IsSplitsEnabled switch.", "Parameters");
		_isDividendsEnabled = Param<bool>(nameof(IsDividendsEnabled), true).SetDisplay(nameof(IsDividendsEnabled), "IsDividendsEnabled switch.", "Parameters");
		NewsReceived += (_, news) => EvaluateNews(news);
	}

	/// <summary>IsEarningsEnabled switch.</summary>
	public bool IsEarningsEnabled
	{
		get => _isEarningsEnabled.Value;
		set => _isEarningsEnabled.Value = value;
	}

	/// <summary>IsSplitsEnabled switch.</summary>
	public bool IsSplitsEnabled
	{
		get => _isSplitsEnabled.Value;
		set => _isSplitsEnabled.Value = value;
	}

	/// <summary>IsDividendsEnabled switch.</summary>
	public bool IsDividendsEnabled
	{
		get => _isDividendsEnabled.Value;
		set => _isDividendsEnabled.Value = value;
	}

	/// <inheritdoc />
	public override IEnumerable<(Security sec, DataType dt)> GetWorkingSecurities() => [];

	/// <inheritdoc />
	protected override void OnReseted() { base.OnReseted(); _seen.Clear(); AnnouncementCount = 0; LastHeadline = string.Empty; }

	/// <inheritdoc />
	protected override void OnStarted2(DateTime time)
	{
		base.OnStarted2(time); Subscribe(new Subscription(DataType.News));
	}

	/// <summary>Accepts a distinct earnings, split or dividend headline for this security or for the market.</summary>
	public bool EvaluateNews(News news)
	{
		if (news is null || string.IsNullOrWhiteSpace(news.Headline) || news.Security is not null && Security is not null && !string.Equals(news.Security.Id, Security.Id, StringComparison.OrdinalIgnoreCase)) return false;
		var words = string.Concat(news.Headline.ToLowerInvariant().Select(c => c is >= 'a' and <= 'z' ? c : ' ')).Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
		var match = IsEarningsEnabled && words.Overlaps(["earning", "earnings"]) || IsSplitsEnabled && words.Overlaps(["split", "splits"]) || IsDividendsEnabled && words.Overlaps(["dividend", "dividends"]);
		var identity = news.Id ?? $"{news.ServerTime.Ticks}:{news.Security?.Id}:{news.Headline}";
		if (!match || !_seen.Add(identity)) return false;
		AnnouncementCount++; LastHeadline = news.Headline; this.AddInfoLog("{0}: {1}", news.ServerTime, news.Headline); return true;
	}
}
