# Black–Scholes Delta Hedge
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Europäisches Black–Scholes-Modell ohne Dividenden auf ACT/365. `Volatility` und `RiskFreeRate` sind Jahresbruchteile. Mit `T = remaining.TotalDays / 365` gelten `d1 = (ln(S/K) + (r + σ²/2)T) / (σ√T)`, `d2 = d1 − σ√T`, `Call = S N(d1) − K exp(−rT) N(d2)` und Put-Call-Parität. Bei Volatilität null gilt der diskontierte deterministische Auszahlungswert, bei Verfall der innere Wert.

Setzen Sie eine explizite UTC-`ExpiryTime` oder lassen Sie null, um `DaysToExpiry` einmalig an der Eröffnung der ersten abgeschlossenen historischen Kerze zu verankern. Die Restlaufzeit sinkt mit jedem Kerzenschluss und hängt nicht von der Prozessuhr ab. Laufende, wiederholte und ältere Kerzen werden ignoriert.

`Security` ist der Basiswert; die extern gehaltene Optionsposition wird durch `PositionSide` und `PositionSize` angegeben. Die Größe ist in basiswertäquivalenten Optionseinheiten einschließlich Kontraktmultiplikator auszudrücken. Call-Delta ist `N(d1)`, Put-Delta `N(d1) − 1`; an der Grenze bei Volatilität oder Laufzeit null gilt für einen Call am Geld 0.5, für Put −0.5.

Bei fertigen Schlusskursen mit mindestens `HedgeInterval` Abstand ist das Ziel `−delta × PositionSize × side`, mit +1 für gekaufte (`Buy`) und −1 für verkaufte Optionen (`Sell`). Das Ziel wird zum Nullpunkt auf den Mengenschritt des Basiswerts gekürzt; gehandelt wird die gesamte Differenz zur ausgeführten Position. Bei Verfall wird der ganze Hedge unabhängig vom nächsten Intervall geschlossen. Die Option selbst wird nicht gehandelt; es gibt keinen Schutzstopp.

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
| `PositionSide` | `Buy` |
| `PositionSize` | `1` |
| `HedgeInterval` | `01:00:00` |
