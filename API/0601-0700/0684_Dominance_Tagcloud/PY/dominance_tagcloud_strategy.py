import clr

clr.AddReference("StockSharp.Algo")
clr.AddReference("StockSharp.Algo.Strategies")
clr.AddReference("StockSharp.Algo.Indicators")
clr.AddReference("StockSharp.BusinessEntities")
clr.AddReference("StockSharp.Messages")

from System import DateTime, DateTimeKind, TimeSpan, DayOfWeek, Decimal, Math, Convert, InvalidOperationException, Nullable, Array, UInt32, ValueTuple
from System.Globalization import CultureInfo
from StockSharp.Messages import DataType, CandleStates, OrderStates, Unit, UnitTypes, Sides
from StockSharp.Algo.Strategies import Strategy
from StockSharp.BusinessEntities import Security

class dominance_tagcloud_strategy(Strategy):
    """Dominance percentages rendered as a reproducible, nonoverlapping tag-cloud layout."""

    def __init__(self):
        super(dominance_tagcloud_strategy, self).__init__()
        self._settings = {}
        self._settings["CandleType"] = self.Param("CandleType", DataType.TimeFrame(TimeSpan.FromMinutes(1))).SetDisplay("CandleType", "Finished source candle interval.", "Parameters")
        self._settings["Securities"] = self.Param[Array[Security]]("Securities", Array[Security]([])).SetDisplay("Securities", "Explicit securities publishing dominance percentages.", "Parameters")
        self._settings["Seed"] = self.Param("Seed", 17).SetDisplay("Seed", "Seed calculation length.", "Parameters")
        self._settings["CanvasWidth"] = self.Param("CanvasWidth", Decimal.Parse("1000", CultureInfo.InvariantCulture)).SetDisplay("CanvasWidth", "CanvasWidth threshold.", "Parameters")
        self._settings["CanvasHeight"] = self.Param("CanvasHeight", Decimal.Parse("600", CultureInfo.InvariantCulture)).SetDisplay("CanvasHeight", "CanvasHeight threshold.", "Parameters")
        self._settings["FillRatio"] = self.Param("FillRatio", Decimal.Parse("0.65", CultureInfo.InvariantCulture)).SetDisplay("FillRatio", "FillRatio threshold.", "Parameters")
        self._latest = {}; self._boxes = {}; self.SnapshotTime = DateTime.MinValue

    @property
    def CandleType(self):
        return self._settings["CandleType"].Value

    @CandleType.setter
    def CandleType(self, value):
        self._settings["CandleType"].Value = value

    @property
    def Securities(self):
        return self._settings["Securities"].Value

    @Securities.setter
    def Securities(self, value):
        self._settings["Securities"].Value = value

    @property
    def Seed(self):
        return self._settings["Seed"].Value

    @Seed.setter
    def Seed(self, value):
        self._settings["Seed"].Value = value

    @property
    def CanvasWidth(self):
        return self._settings["CanvasWidth"].Value

    @CanvasWidth.setter
    def CanvasWidth(self, value):
        self._settings["CanvasWidth"].Value = value

    @property
    def CanvasHeight(self):
        return self._settings["CanvasHeight"].Value

    @CanvasHeight.setter
    def CanvasHeight(self, value):
        self._settings["CanvasHeight"].Value = value

    @property
    def FillRatio(self):
        return self._settings["FillRatio"].Value

    @FillRatio.setter
    def FillRatio(self, value):
        self._settings["FillRatio"].Value = value

    def GetWorkingSecurities(self):
        self._validate()
        return [ValueTuple[Security, DataType](s, self.CandleType) for s in self.Securities]

    def _validate(self):
        if self.Securities is None or not 1 <= len(self.Securities) <= 20 or any(s is None or not s.Id for s in self.Securities) or len(set(s.Id.upper() for s in self.Securities)) != len(self.Securities) or not isinstance(self.CandleType.Arg, TimeSpan) or self.CandleType.Arg <= TimeSpan.Zero or min(self.CanvasWidth, self.CanvasHeight) <= 0 or not 0 < self.FillRatio <= 1: raise InvalidOperationException("Explicit dominance securities, positive canvas dimensions and a fill ratio in (0,1] are required.")

    def OnReseted(self):
        super(dominance_tagcloud_strategy, self).OnReseted()
        self._latest = {}; self._boxes = {}; self.SnapshotTime = DateTime.MinValue

    def OnStarted2(self, time):
        self._validate(); super(dominance_tagcloud_strategy, self).OnStarted2(time)
        for security in self.Securities: self._subscribe(security)

    def _subscribe(self, security):
        self.SubscribeCandles(self.CandleType, True, security).Bind(lambda c: self.Evaluate(security, c)).Start()

    def Evaluate(self, security, candle):
        self._validate(); key = security.Id.upper(); old = self._latest.get(key)
        if candle.State != CandleStates.Finished or not any(s.Id.upper() == key for s in self.Securities) or old is not None and candle.OpenTime <= old.OpenTime: return False
        if not 0 <= candle.ClosePrice <= 100: raise InvalidOperationException("Dominance must be a percentage in [0,100].")
        self._latest[key] = candle
        if any(s.Id.upper() not in self._latest or self._latest[s.Id.upper()].OpenTime != candle.OpenTime for s in self.Securities) or candle.OpenTime <= self.SnapshotTime: return False
        if sum((self._latest[s.Id.upper()].ClosePrice for s in self.Securities), Decimal(0)) > 100: raise InvalidOperationException("Dominance shares cannot sum above 100 percent.")
        ordered = sorted(self.Securities, key=lambda s: (-self._latest[s.Id.upper()].ClosePrice, s.Id)); scale = Decimal(1)
        while scale > Decimal.Parse("0.001", CultureInfo.InvariantCulture):
            random = __import__("System").Random(self.Seed); self._boxes = {}; complete = True
            for item in ordered:
                fraction = Convert.ToDecimal(Math.Sqrt(float(self.FillRatio * self._latest[item.Id.upper()].ClosePrice / Decimal(100)))) * scale; width = self.CanvasWidth * fraction; height = self.CanvasHeight * fraction; placed = False
                for attempt in range(512):
                    x = Convert.ToDecimal(random.NextDouble()) * (self.CanvasWidth - width); y = Convert.ToDecimal(random.NextDouble()) * (self.CanvasHeight - height)
                    if any(x < b[0] + b[2] and x + width > b[0] and y < b[1] + b[3] and y + height > b[1] for b in self._boxes.values()): continue
                    self._boxes[item.Id.upper()] = [x, y, width, height]; placed = True; break
                if not placed: complete = False; break
            if complete: self.SnapshotTime = candle.OpenTime; return True
            scale *= Decimal.Parse("0.8", CultureInfo.InvariantCulture)
        raise InvalidOperationException("The tag cloud could not be packed.")

    def GetBox(self, security):
        return Array[Decimal](self._boxes.get(security.Id.upper(), []))

    def RenderSvg(self):
        from System.Security import SecurityElement
        def number(value): return value.ToString(CultureInfo.InvariantCulture)
        svg = '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ' + number(self.CanvasWidth) + ' ' + number(self.CanvasHeight) + '">'
        for security in sorted(self.Securities, key=lambda s: s.Id):
            box = self._boxes.get(security.Id.upper())
            if box is None: continue
            label = SecurityElement.Escape(security.Code or security.Id)
            svg += '<g><rect x="' + number(box[0]) + '" y="' + number(box[1]) + '" width="' + number(box[2]) + '" height="' + number(box[3]) + '" fill="#245a81" stroke="white"/><text x="' + number(box[0] + box[2] / Decimal(2)) + '" y="' + number(box[1] + box[3] / Decimal(2)) + '" fill="white" text-anchor="middle" font-size="' + number(min(Decimal(24), box[3] / Decimal(3))) + '">' + label + ' ' + number(self._latest[security.Id.upper()].ClosePrice) + '%</text></g>'
        return svg + '</svg>'

    def CreateClone(self):
        return dominance_tagcloud_strategy()
