# Buy Only EMA BB Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Só compra. O centro é `EMA(close, EmaLength)` e a distância `BandDeviation × desvio padrão populacional(close, EmaLength)`, incluindo a vela atual. Sem posição ou bloqueio, fechar estritamente acima da EMA com desvio não zero compra `Volume`. A banda inferior do sinal fixa o stop inicial. Alvo é entrada média real mais `RewardRiskRatio × max(0, entrada real − stop inicial)`.

Cada vela posterior concluída verifica primeiro low contra o stop anterior, depois high contra o alvo fixo; stop tem prioridade no toque simultâneo. Fechamento acima da banda superior ativa acompanhamento por EMA após essas verificações; o stop só sobe. Saída por lucro bloqueia entradas até fechamento posterior estritamente abaixo da EMA; saída por stop não bloqueia. As saídas fecham tudo a mercado após a vela, sem ordens protetoras intravela.

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `EmaLength` | `40` |
| `BandDeviation` | `0.7` |
| `RewardRiskRatio` | `3` |
| `CandleType` | `00:01:00` |
