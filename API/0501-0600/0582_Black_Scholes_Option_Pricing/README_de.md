# Black–Scholes Option Pricing
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Europäisches Black–Scholes-Modell ohne Dividenden auf ACT/365. `Volatility` und `RiskFreeRate` sind Jahresbruchteile. Mit `T = remaining.TotalDays / 365` gelten `d1 = (ln(S/K) + (r + σ²/2)T) / (σ√T)`, `d2 = d1 − σ√T`, `Call = S N(d1) − K exp(−rT) N(d2)` und Put-Call-Parität. Bei Volatilität null gilt der diskontierte deterministische Auszahlungswert, bei Verfall der innere Wert.

Setzen Sie eine explizite UTC-`ExpiryTime` oder lassen Sie null, um `DaysToExpiry` einmalig an der Eröffnung der ersten abgeschlossenen historischen Kerze zu verankern. Die Restlaufzeit sinkt mit jedem Kerzenschluss und hängt nicht von der Prozessuhr ab. Laufende, wiederholte und ältere Kerzen werden ignoriert.

Dieses Modul berechnet nur Preise und erzeugt weder Orders noch Positionen. `Security` liefert Schlusskurse des Basiswerts. `CalculatePrice(spot, remaining)` berechnet direkt; `EvaluatePrice(candle)` verarbeitet abgeschlossene Beobachtungen und aktualisiert `LastOptionPrice`. Nach Verfall bleibt der innere Wert verfügbar. Strike und Basisintervall müssen positiv sein, Volatilität und alternative Resttage nicht negativ.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `StrikePrice` | `100` |
| `Volatility` | `0.2` |
| `RiskFreeRate` | `0.05` |
| `DaysToExpiry` | `30` |
| `ExpiryTime` | `null` |
| `OptionType` | `Call` |
| `CandleType` | `00:01:00` |
