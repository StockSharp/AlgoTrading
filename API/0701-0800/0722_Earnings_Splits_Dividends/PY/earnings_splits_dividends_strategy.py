import clr

clr.AddReference("Ecng.Logging")
import Ecng.Logging
clr.ImportExtensions(Ecng.Logging)

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, DateTimeKind, TimeSpan, DayOfWeek, Decimal, Math, Convert, InvalidOperationException, Nullable, Array, UInt32
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes, Sides
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security, Subscription

class earnings_splits_dividends_strategy(Strategy):
    """Subscribes to corporate news, filters action headlines and records matching announcements without trading."""

    def __init__(self):
        super(earnings_splits_dividends_strategy, self).__init__()
        self._settings = {}
        self._settings["IsEarningsEnabled"] = self.Param("IsEarningsEnabled", True).SetDisplay("IsEarningsEnabled", "IsEarningsEnabled switch.", "Parameters")
        self._settings["IsSplitsEnabled"] = self.Param("IsSplitsEnabled", True).SetDisplay("IsSplitsEnabled", "IsSplitsEnabled switch.", "Parameters")
        self._settings["IsDividendsEnabled"] = self.Param("IsDividendsEnabled", True).SetDisplay("IsDividendsEnabled", "IsDividendsEnabled switch.", "Parameters")
        self._seen = set(); self.AnnouncementCount = 0; self.LastHeadline = ""
        self.NewsReceived += self._receive_news

    @property
    def IsEarningsEnabled(self):
        return self._settings["IsEarningsEnabled"].Value

    @IsEarningsEnabled.setter
    def IsEarningsEnabled(self, value):
        self._settings["IsEarningsEnabled"].Value = value

    @property
    def IsSplitsEnabled(self):
        return self._settings["IsSplitsEnabled"].Value

    @IsSplitsEnabled.setter
    def IsSplitsEnabled(self, value):
        self._settings["IsSplitsEnabled"].Value = value

    @property
    def IsDividendsEnabled(self):
        return self._settings["IsDividendsEnabled"].Value

    @IsDividendsEnabled.setter
    def IsDividendsEnabled(self, value):
        self._settings["IsDividendsEnabled"].Value = value

    def GetWorkingSecurities(self):
        return []

    def OnReseted(self):
        super(earnings_splits_dividends_strategy, self).OnReseted()
        self._seen = set(); self.AnnouncementCount = 0; self.LastHeadline = ""

    def OnStarted2(self, time):
        super(earnings_splits_dividends_strategy, self).OnStarted2(time)
        self.Subscribe(Subscription(DataType.News))

    def _receive_news(self, subscription, news):
        self.EvaluateNews(news)

    def EvaluateNews(self, news):
        if news is None or not news.Headline or not news.Headline.strip() or news.Security is not None and self.Security is not None and news.Security.Id.upper() != self.Security.Id.upper(): return False
        import re
        words = set(re.findall("[a-z]+", news.Headline.lower())); match = self.IsEarningsEnabled and bool(words.intersection(("earning", "earnings"))) or self.IsSplitsEnabled and bool(words.intersection(("split", "splits"))) or self.IsDividendsEnabled and bool(words.intersection(("dividend", "dividends")))
        identity = news.Id if news.Id is not None else str(news.ServerTime.Ticks) + ":" + (news.Security.Id if news.Security is not None else "") + ":" + news.Headline
        if not match or identity in self._seen: return False
        self._seen.add(identity); self.AnnouncementCount += 1; self.LastHeadline = news.Headline; self.AddInfoLog("{0}: {1}", news.ServerTime, news.Headline); return True

    def CreateClone(self):
        return earnings_splits_dividends_strategy()
