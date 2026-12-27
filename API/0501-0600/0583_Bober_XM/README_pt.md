# Bober XM Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

O centro Keltner é `EMA(close, EmaPeriod)` e os limites são `center ± KeltnerMultiplier × WilderATR(AtrPeriod)`. Todas as janelas devem estar formadas, incluindo o ADX de Wilder de duas etapas. Com ADX estritamente acima de `AdxThreshold`, fechar acima do canal superior e de `WMA(WmaPeriod)` define `+Volume`; abaixo do canal inferior e da WMA define `−Volume`.

OBV soma volume quando o fechamento sobe, subtrai quando cai e mantém em igualdade. Sua SMA de `ObvMaPeriod` inclui o valor atual. Enquanto ADX supera o limiar, encerra toda a compra com OBV abaixo da média e toda a venda com OBV acima. Essas saídas têm prioridade sobre nova direção. A proteção nativa `StopLossPercent` usa execuções reais de entrada e saída a mercado; zero desativa o stop.

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `EmaPeriod` | `20` |
| `AtrPeriod` | `10` |
| `KeltnerMultiplier` | `1.5` |
| `WmaPeriod` | `15` |
| `ObvMaPeriod` | `22` |
| `AdxPeriod` | `60` |
| `AdxThreshold` | `35` |
| `StopLossPercent` | `2` |
| `CandleType` | `00:05:00` |
