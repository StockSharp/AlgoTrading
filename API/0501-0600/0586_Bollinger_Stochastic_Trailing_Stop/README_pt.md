# Bollinger and Stochastic Trailing Stop Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A entrada combina bandas Bollinger incluindo a vela atual (`SMA(close) ± BollingerMultiplier × desvio padrão populacional`) e %K estocástico. O %K bruto é `100 × (close − menor low) / (maior high − menor low)` em `StochasticLength`; intervalo plano vale 50. Sua SMA de `StochasticSmoothing` forma o sinal. Sem posição, fechar abaixo da banda inferior e %K abaixo de `Oversold` compra; acima da superior e %K acima de `Overbought` vende a descoberto.

O stop inicial parte do preço médio realmente executado menos/mais `AtrMultiplier × WilderATR(AtrLength)` capturado na entrada. Cada vela posterior concluída verifica primeiro o fechamento contra o stop anterior. Depois, o melhor fechamento desde a entrada e o ATR atual só podem apertá-lo. A saída fecha toda a posição real a mercado após a vela. Não há execução intravela nem reversão direta de posição aberta.

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `StochasticLength` | `14` |
| `StochasticSmoothing` | `3` |
| `Oversold` | `20` |
| `Overbought` | `80` |
| `AtrLength` | `14` |
| `AtrMultiplier` | `1.5` |
| `CandleType` | `00:01:00` |
