# Buy Sell Renko Based
[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Builds Renko bricks from finished source closes. Brick size for the current source interval is the **preceding formed Wilder ATR**, avoiding use of the current candle's future range. The first eligible close establishes the anchor; no trade is made until price travels a full brick.

Continuation requires one full brick from the last Renko close. Reversing an established direction requires two bricks; subsequent full bricks continue from that reversal. A large source move can complete several bricks, computed in constant time. The size is updated between source intervals, and incomplete distances do not change direction.

Completed upward bricks target `+Volume`, downward bricks `−Volume`. Opposite direction trades the full difference from the actual filled position. Source candle colour alone cannot enter or reverse. There are no take-profit or protective stop orders; an opposite completed Renko signal closes and reverses exposure.

## Parameters and defaults

| Parameter | Default |
|---|---|
| `AtrLength` | `10` |
| `CandleType` | `00:01:00` |
