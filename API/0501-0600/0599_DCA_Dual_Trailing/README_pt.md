# Estratégia DCA com Trailing Duplo

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta estratégia entra comprado quando uma EMA rápida cruza acima de uma EMA lenta. Até duas ordens de segurança são colocadas quando o preço cai por limiares baseados em ATR ou percentual. As posições são protegidas por um trailing stop padrão e um trailing stop secundário de bloqueio habilitado após um limiar de lucro.

## Regras de cálculo e execução

As janelas incluem a vela atual concluída. O desvio é populacional; ATR e RSI indicados usam suavização Wilder. Cruzamentos comparam valores anteriores e atuais das duas séries.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
fast = EMA(close, FastEmaPeriod); slow = EMA(close, SlowEmaPeriod)
flat && cross_up(fast, slow) && (!IsDateFilterEnabled || UTC_time >= StartTime) -> base_order
quantity = floor(USD_budget / signal_close / VolumeStep) * VolumeStep
quantity = min(quantity, floor(MaxVolume / VolumeStep) * VolumeStep) if MaxVolume is configured
quantity < (MinVolume if configured else VolumeStep) -> no_order
anchor = actual_average_base_entry
entry_Wilder_ATR = signal_Wilder_ATR(AtrLength)
initial_stop = actual_average_base_entry * (1 - TrailingStopPercent / 100)
safety_distance[k] = entry_Wilder_ATR * AtrSo[k]Multiplier
    if IsAtrSpacing else anchor * So[k]Percent / 100
held && (close <= previous_stop || cross_down(fast, slow)) -> close_and_return
best = max(best, close)
lock = lock || close >= actual_average_position_entry * (1 + LockInTriggerPercent / 100)
next_stop = max(previous_stop, best * (1 - TrailingStopPercent / 100),
    best * (1 - LockInTrailPercent / 100) if lock)
held && stage < 2 && bars_since_last_fill >= CooldownBars && close <= anchor - safety_distance[next] -> add_once
```

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

Orçamentos USD pressupõem cotação USD/USDT. A quantidade usa o fechamento do sinal e é arredondada para baixo ao passo de volume dentro dos limites; o valor real depende das execuções. O fechamento concluído verifica o stop móvel anterior antes de apertá-lo.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `FastEmaPeriod` | `12` |
| `SlowEmaPeriod` | `26` |
| `IsDateFilterEnabled` | `false` |
| `StartTime` | `2000-01-01T00:00:00Z` |
| `IsAtrSpacing` | `true` |
| `AtrLength` | `14` |
| `AtrSo1Multiplier` | `1` |
| `AtrSo2Multiplier` | `2` |
| `So1Percent` | `1` |
| `So2Percent` | `2` |
| `CooldownBars` | `1` |
| `BaseOrderUsd` | `1000` |
| `SafetyOrder1Usd` | `1000` |
| `SafetyOrder2Usd` | `2000` |
| `TrailingStopPercent` | `2` |
| `LockInTriggerPercent` | `1` |
| `LockInTrailPercent` | `0.5` |
| `CandleType` | `00:01:00` |
