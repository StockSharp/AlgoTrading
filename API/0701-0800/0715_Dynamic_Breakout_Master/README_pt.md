# Dynamic Breakout Master — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Rompimento ou reteste Donchian com médias, RSI, volume, ATR e sessão; risco da conta dividido pela distância do stop define quantidade.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
breakout = C>max(previous highs) || C<min(previous lows)
retest = candle retests latest breakout boundary and closes beyond it
filters = MA direction && RsiOversold<RSI<RsiOverbought
    && ATR>AtrMultiplier && V>mean(previous volumes) && UTC session
quantity = floor(min(AccountSize*RiskPerTrade/100/(ATR*StopAtrMultiplier),MaxVolume)/VolumeStep)*VolumeStep
exit = ATR stop/trail || RewardRatio target || RSI extreme || adverse MA alignment
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 min` |
| `DonchianLength` | `20` |
| `Ma1Length` | `20` |
| `Ma2Length` | `50` |
| `Ma1IsEma` | `true` |
| `Ma2IsEma` | `true` |
| `RsiPeriod` | `14` |
| `RsiOversold` | `30` |
| `RsiOverbought` | `70` |
| `AtrPeriod` | `14` |
| `AtrMultiplier` | `0` |
| `VolumeLength` | `20` |
| `TradingStartHour` | `0` |
| `TradingEndHour` | `24` |
| `RiskPerTrade` | `1` |
| `RewardRatio` | `2` |
| `AccountSize` | `100000` |
| `StopAtrMultiplier` | `2` |
| `TrailingStopAtrMultiplier` | `2` |
