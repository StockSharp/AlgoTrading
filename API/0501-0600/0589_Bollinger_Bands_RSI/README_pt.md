# Bollinger Bands + RSI Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Só compra, combinando bandas Bollinger que incluem a vela atual (`SMA(close, BollingerLength) ± BollingerMultiplier × desvio padrão populacional`) e RSI de Wilder de `RsiLength`. Sem posição, fechar estritamente abaixo da banda inferior e RSI abaixo de `Oversold` compra `Volume`.

Fecha toda a posição quando RSI cruza para cima `RsiExitLevel` (anterior igual ou abaixo, atual estritamente acima), ou fechamento supera banda superior e RSI supera `Overbought`. Não abre vendas a descoberto e não tem stop protetor. Limiares RSI antes indefinidos são explicitamente 30/70, saída 50; todos configuráveis. Sinais enviam ordens a mercado após concluir a vela.

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `RsiLength` | `14` |
| `Oversold` | `30` |
| `Overbought` | `70` |
| `RsiExitLevel` | `50` |
| `CandleType` | `00:01:00` |
