namespace StockSharp.Tests;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

/// <summary>
/// The strategy examples as they lie on disk. They are not compiled into this assembly, so the
/// inventory is the file tree: every test row is a path, and the tests compile it at run time.
/// </summary>
static class StrategyInventory
{
	/// <summary>Number of shards the examples are split across; mirrored by the CI job matrix.</summary>
	public const int ShardCount = 8;

	private const string _root = "../../../../API/";
	private static readonly Lazy<Example[]> _snapshot = new(() => Directory
		.EnumerateFiles(_root, "*", SearchOption.AllDirectories)
		.Where(path => Path.GetExtension(path) is ".cs" or ".py")
		.Select(ToExample)
		.Where(example => example != null)
		.Select(example => example.Value)
		.OrderBy(example => example.Id)
		.ThenBy(example => example.Key, StringComparer.Ordinal)
		.ToArray());

	/// <summary>
	/// Folder keys whose tests are hand-written in the Overrides files, because they need a second
	/// security or reach the strategy's own parameters. A test that names the strategy's own type
	/// needs its source listed in Tests.csproj; one that runs the example by path needs no entry.
	/// </summary>
	public static readonly IReadOnlyCollection<string> Overrides = new HashSet<string>(StringComparer.Ordinal)
	{
		// Explicit seasonal dates, a required reference instrument, or analytical output need their own replay contract.
		"0501_Advanced_Multi_Seasonality",
		"0520_Altcoin_Index_Correlation",
		"0535_Auto_Fibo_Gann_Fan_Retracements",
		"0545_Backward_Number_of_Bars",
		"0564_Best_Dollar_Cost_Average",
		// Published inputs, portfolio universes or a complete annual calendar require explicit fixtures.
		"0363_Currency_Momentum_Factor",
		"0364_Currency_PPPValue",
		"0367_Earnings_Announcement_Premium",
		"0368_Earnings_Announcement_Reversal",
		"0369_Earnings_Announcements_With_Buybacks",
		"0375_January_Barometer",
		"0381_Momentum_Style_Rotation",
		"0382_Month12Cycle",
		"0383_Mutual_Fund_Momentum",
		"0385_Overnight_Sentiment_Anomaly",
		"0387_Pairs_Trading_Country_ETFs",
		"0388_Pairs_Trading_Stocks",
		"0390_RDExpenditures",
		"0394_Sector_Momentum_Rotation",
		"0395_Short_Interest_Effect",
		"0396_Short_Term_Reversal_Futures",
		"0397_Short_Term_Reversal_Stocks",
		"0398_Skewness_Commodity",
		"0399_Small_Cap_Premium",
		"0400_Smart_Factors_Momentum_Market",
		"0403_Term_Structure_Commodities",
		"0404_Time_Series_Momentum",
		"0411_Asset_Class_Momentum_Rotational",
		"0001_MA_CrossOver",
		"0103_Dark_Pool_Prints",
		"0121_Santa_Claus_Rally",
		"0122_January_Effect",
		"0303_Seasonality_Adjusted_Momentum",
		// Published factors, monthly allocation or a complete hourly execution fixture are required.
		"0339_MACD_Sentiment_Filter",
		"0340_Ichimoku_Implied_Volatility",
		"0342_Donchian_Sentiment_Spike",
		"0346_Parabolic_SAR_Sentiment_Divergence",
		"0347_RSI_Option_Open_Interest",
		"0348_Stochastic_Implied_Volatility_Skew",
		"0349_ADX_Sentiment_Momentum",
		"0350_CCI_Put_Call_Ratio_Divergence",
		"0323_Donchian_Seasonal_Filter",
		"0356_Bitcoin_Intraday_Seasonality",
		"0360_Country_Value_Factor",
		"0361_Crude_Oil_Predicts_Equity",
		// The daily cloud needs 252 bars; the packaged archive is one month. Dedicated tests check defaults and an explicit shorter warmup.
		"0757_Enhanced_Ichimoku_Cloud",
		// This module produces volume-weighted SVG geometry; dedicated tests require zero orders.
		"0764_Equivolume_Overlay_Volume_Bars",
		// The unchanged 5% ROC10 threshold is reachable on packaged TON, not packaged BTC.
		"0020_Momentum_Percentage",
		// Published 5% SMA20 deviation is reachable on packaged TON, not packaged BTC.
		"0029_MA_Deviation",
		// An explicit second stream is required; packaged TON tests mechanics, not actual VIX history.
		"0037_VIX_Trigger",
		// An explicit IV stream is required; packaged TON tests the mechanics at a reachable spike threshold, not actual IV history.
		"0042_IV_Spike",
		"0201_VWAP_Williams_R",
		"0217_Pairs_Trading",
		"0219_Statistical_Arbitrage",
		"0222_Cointegration_Pairs",
		"0230_Delta_Neutral_Arbitrage",
		"0299_Beta_Adjusted_Pairs_Trading",
		"0320_MACD_Hidden_Markov_Model",
		"0333_Keltner_Seasonal_Filter",
		// Option observations, financial reports, portfolio universes or explicit warmup profiles are required.
		"0341_Supertrend_Put_Call_Ratio",
		"0344_Hull_MA_Implied_Volatility_Breakout",
		"0351_Accrual_Anomaly",
		"0352_Asset_Class_Trend_Following",
		"0353_Asset_Growth_Effect",
		"0354_Betting_Against_Beta_Stocks",
		"0355_Betting_Against_Beta",
		"0357_Book_To_Market_Value",
		"0358_Commodity_Momentum",
		"0359_Consistent_Momentum",
		"0366_Dollar_Carry_Trade",
		"0370_Earnings_Quality_Factor",
		"0371_ESGFactor_Momentum",
		"0372_Fed_Model",
		"0373_FScore_Reversal",
		"0374_FXCarry_Trade",
		"0376_Lexical_Density_Filings",
		"0377_Low_Volatility_Stocks",
		"0378_Momentum_Asset_Growth",
		"0379_Momentum_Factor_Stocks",
		"0380_Momentum_Rev_Vol",
		"0391_Residual_Momentum_Factor",
		"0392_Return_Asymmetry_Commodity",
		"0393_ROAEffect_Stocks",
		"0468_Two_X_Spy_Tips",
		"0485_Ema50_Crossover_Monthly_Dca",
		"0502_Fib_Hurst_Breakout",
		"0343_Keltner_Reinforcement_Learning_Signal",
		"0362_Crypto_Rebalancing_Premium",
		"0365_Dispersion_Trading",
		"0401_Soccer_Clubs_Arbitrage",
		// Rate series and venue legs are explicit inputs; packaged BTC and TON stand in for them as a mechanics fixture.
		"0402_Synthetic_Lending_Rates",
		// An option contract is required; packaged TON prices stand in for its premiums to test mechanics, not option market history.
		"0408_Volatility_Risk_Premium",
		// Mechanics fixture: packaged TON stands in for the Brent leg against BTC, not crude oil history.
		"0410_WTIBrent_Spread",
		"0498_Advanced_Adaptive_Grid",
		"0503_Advanced_Position_Management",
		"0526_Spot_Futures_Arbitrage",
		// Daily warmup and published mining observations require explicit archive fixtures.
		"0565_Btc_Dca_Ahr999",
		"0566_Btc_Difficulty_Adjustments",
		"0568_Btc_Outperform",
		// This module computes prices and its dedicated tests require zero orders.
		"0570_Binomial_Option_Pricing_Model",
		// Paired prices, published sentiment, a long warmup or a genuinely nontrading calculator require dedicated fixtures.
		"0573_Bitcoin_CME_Spot_Spread",
		"0575_Bitcoin_Futures_Spot_TriFrame",
		"0576_Bitcoin_Leverage_Sentiment",
		"0578_Bitcoin_Momentum",
		"0582_Black_Scholes_Option_Pricing",
		// Neither packaged BTC nor TON reaches the published entry filters; dedicated tests assert defaults and execute explicit reachable profiles.
		"0583_Bober_XM",
		"0587_Bollinger_Band_Touch_SMI_MACD_Angle",
		// Explicit paired inputs, reporting-only modules and the daily 252-bar warmup require dedicated checks.
		"0619_Classic_Nacked_Z-Score_Arbitrage",
		"0620_Cleaner_Screeners_Library",
		"0621_CME_Equity_Futures_Price_Limits",
		"0629_Commitment_of_Trader_R",
		"0635_Correlation_Matrix_Heatmap",
		// These four modules report calculations or diagnostics and their tests require zero orders.
		"0636_Correlation_Arrays",
		"0657_Daily_Play_Ace_Spectrum",
		"0659_DataChart",
		"0668_DebugConsole",
		// Published external series are required; the MVRV default also requires 252 daily samples.
		"0638_Covid_Statistics_Tracker",
		"0642_Crypto_MVRV_ZScore",
		"0644_Crypto_Volatility_Bitcoin_Correlation",
		// The bundled BTC month has no confirmed daily three-band-slope breakout at unchanged defaults.
		// Dedicated tests check daily signal availability and an explicitly declared reachable trading profile.
		"0654_Daily_Bollinger_Band",
		// Explicit dominance/news inputs do not generate orders; their dedicated checks validate their outputs.
		"0684_Dominance_Tagcloud",
		"0722_Earnings_Splits_Dividends",
		// External inputs, an explicit earnings schedule and unchanged calendar/long-frame defaults need custom archive fixtures.
		"0687_Donchian_WMA_Crossover",
		"0708_Dual_Momentum",
		"0711_Dual_SuperTrend_VIX_Filter",
		"0719_Dynamic_Volatility_Differential_Model",
		"0721_Earnings_Trading",
		"0723_Economic_Policy_Uncertainty",
		"0732_EMA_10_55_200_Long_Only_MTF",
		"1005_MA_With_Logistic",
		"1153_Pairs",
		// The unchanged 5% candle-gain/15000-volume defaults are reachable on packaged TON, not BTC.
		"1181_Premarket_Gap_MomoTrader",
		// The 200-day SMA cannot form from the one-month archive at the published daily default; custom archive test verifies trading mechanics.
		"1186_Price_and_Volume_Breakout_Buy",
		"1507_Ultimate_Template",
		"1908_Random_Trailing_Stop",
		"2000_HFT_Spreader_for_FORTS",
		"2096_Breakout_Bars_Trend",
		"2101_Linear_Regression_Slope_V1",
		"2403_ReOpen_Positions",
		"2502_21Hour_Session_Breakout",
		"2606_Statistics_Repeating_Behavior",
		"2679_Multicurrency_Overlay_Hedge",
		"2703_Self_Optimizing_RSI_or_MFI_Trader_v3",
		"2705_Spreader_2",
		"2776_CH2010_Structure",
		"2798_Improve_MA_RSI_Hedge",
		// The replay holds no account basket; a fixture opens one with orders of its own.
		"2808_Multi_Pair_Closer",
		"2907_CCFp_Currency_Strength",
		// Manual UI examples require explicit arming or a supplied calendar, not permissive defaults.
		"3008_OCO_Pending_Orders",
		"3064_Two_PerBar",
		"3507_Sample_Detect_Economic_Calendar",
		"3623_Matrix_Machine_Learning",
		"3710_RRSRandomness",
		"4006_TenPips_Opposite_Last_N_Hour_Trend",
		"4048_Burg_Extrapolator_Forecast",
		"4207_Rich_Kohonen_Map",
	};

	/// <summary>One example implementation: the folder it belongs to and the file to run.</summary>
	public readonly record struct Example(string Key, int Id, string TestName, int Shard, string RelativePath);

	/// <summary>
	/// Every implementation of the given extension found under API, ordered by id so a shard is a
	/// stable set from run to run. All sixteen C#/Python shard providers share one file-tree snapshot
	/// per test process; discovery must not repeat the full recursive traversal for every shard.
	/// </summary>
	public static IEnumerable<Example> Enumerate(string extension)
		=> _snapshot.Value.Where(example => Path.GetExtension(example.RelativePath) == extension);

	/// <summary>Rows for one shard, excluding the examples that carry a hand-written test.</summary>
	public static IEnumerable<object[]> Shard(string extension, int shard)
		=> Enumerate(extension)
			.Where(e => e.Shard == shard && !Overrides.Contains(e.Key))
			.Select(e => new object[] { e.RelativePath, e.TestName });

	/// <summary>
	/// The source file of one example in one language, by its folder key such as 0068_CCI_Divergence.
	/// </summary>
	/// <param name="key">Folder key of the example.</param>
	/// <param name="extension">Extension of the language: ".cs" or ".py".</param>
	/// <returns>Path of the source file under API.</returns>
	public static string GetFile(string key, string extension)
		=> Enumerate(extension).FirstOrDefault(e => e.Key == key).RelativePath
			?? throw new ArgumentException($"No {extension} implementation of {key} under API.", nameof(key));

	/// <summary>
	/// Names a row after the strategy, so a failure reads as S0002_NdayBreakout and
	/// --filter "Name~S0002_NdayBreakout" selects exactly it.
	/// </summary>
	public static string RowName(MethodInfo method, object[] data)
		=> (string)data[1];

	private static Example? ToExample(string path)
	{
		var normalized = path.Replace('\\', '/');
		var idx = normalized.IndexOf("/API/", StringComparison.Ordinal);

		var afterApi = idx < 0
			? normalized.Substring(normalized.IndexOf("API/", StringComparison.Ordinal) + "API/".Length)
			: normalized.Substring(idx + "/API/".Length);

		foreach (var segment in afterApi.Split('/'))
		{
			var underscore = segment.IndexOf('_');

			if (underscore <= 0 || !int.TryParse(segment.Substring(0, underscore), out var id))
				continue;

			return new(segment, id, $"S{id:D4}_{ToPascal(segment.Substring(underscore + 1))}", id % ShardCount, afterApi);
		}

		return null;
	}

	private static string ToPascal(string snake)
	{
		var sb = new StringBuilder();
		var upper = true;

		foreach (var c in snake)
		{
			if (c is '_' or '-')
			{
				upper = true;
				continue;
			}

			sb.Append(upper ? char.ToUpperInvariant(c) : char.ToLowerInvariant(c));
			upper = false;
		}

		return sb.ToString();
	}
}
