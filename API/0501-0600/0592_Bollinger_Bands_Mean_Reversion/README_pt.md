# Bollinger Bands Mean Reversion Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Compra recuos para reversão à média e mantém apenas posições compradas. Bandas Bollinger: `SMA(close, BollingerLength) ± BollingerMultiplier × desvio padrão populacional(close, BollingerLength)`, incluindo a vela atual. Após formar a janela, fechamento estritamente abaixo da banda inferior abre `Volume` sem posição anterior.

Fechamento estritamente acima da banda superior fecha toda a compra realmente executada. Igualdade com qualquer banda não gera sinal. Não há cruzamento EMA, venda a descoberto, saída pela banda central ou stop protetor. Entradas e saídas são a mercado após concluir a vela.

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `CandleType` | `00:01:00` |
