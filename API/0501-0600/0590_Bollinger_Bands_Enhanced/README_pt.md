# Bollinger Bands Enhanced Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Só compra um recuo quando toda a vela de sinal fica acima de `EMA(EmaPeriod)`: low estritamente acima da EMA e na banda Bollinger inferior ou abaixo. Bandas: `SMA(close, BollingerPeriod) ± BollingerMultiplier × desvio padrão populacional`, incluindo a vela atual.

ATR de Wilder de `AtrPeriod` é fixado no sinal de entrada. Desde a entrada média realmente executada, stop fica `StopAtr × ATR` abaixo e ativação `TrailAtr × ATR` acima. Low de vela posterior concluída tocando stop fecha tudo. Após high atingir ativação, velas seguintes também saem se fecharem estritamente abaixo da SMA central atual. Ativação vale a partir da próxima vela, sem retroatividade; stop tem prioridade. Ambas as saídas são a mercado após a vela; ativação não é ordem de lucro nem stop móvel ATR.

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `BollingerPeriod` | `20` |
| `BollingerMultiplier` | `2` |
| `EmaPeriod` | `200` |
| `AtrPeriod` | `14` |
| `StopAtr` | `1.75` |
| `TrailAtr` | `2.25` |
| `CandleType` | `00:01:00` |

