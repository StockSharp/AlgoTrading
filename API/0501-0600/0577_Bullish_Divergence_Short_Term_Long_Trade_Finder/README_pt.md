# Bullish Divergence Short-Term Long Trade Finder
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Estratégia de divergência preço/RSI apenas comprada. Calcula RSI de Wilder com fechamentos base concluídos e horas UTC completas. O intervalo base deve dividir uma hora. Uma hora com velas ausentes não atualiza o filtro; horas incompletas não fornecem RSI.

Um fundo estrito exige `PivotLeft` vizinhos anteriores e confirmação após `PivotRight` velas seguintes. A divergência de alta exige fundo de preço inferior, RSI do pivô superior, separação em `[MinPivotBars, MaxPivotBars]`, RSI do pivô abaixo de `RsiBullConditionMin`, RSI horário abaixo de `RsiHourEntryThreshold` e fechamento de confirmação abaixo do fundo anterior. Só compra `Volume` sem posição.

Toda a compra real encerra quando o RSI base supera `SellWhenRsi` ou surge topo confirmado de preço superior com RSI inferior no mesmo intervalo de separação. `StartProtection` também envia saída a mercado ao cair `StopLossPercent` desde a entrada executada; zero desativa o stop. Os pivôs usam apenas dados disponíveis na confirmação, sem antecipar a operação ao extremo.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `RsiLength` | `14` |
| `HourlyRsiLength` | `14` |
| `PivotLeft` | `2` |
| `PivotRight` | `2` |
| `MinPivotBars` | `5` |
| `MaxPivotBars` | `50` |
| `RsiBullConditionMin` | `40` |
| `RsiHourEntryThreshold` | `40` |
| `SellWhenRsi` | `70` |
| `StopLossPercent` | `2` |
| `CandleType` | `00:01:00` |
