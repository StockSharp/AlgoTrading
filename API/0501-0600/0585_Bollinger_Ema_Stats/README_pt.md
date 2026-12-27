# Bollinger EMA Stats Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Dois conjuntos Bollinger compartilham SMA e desvio populacional de `BollingerLength` fechamentos, incluindo o atual. Sem posição, compra abaixo de `mean − EntryMultiplier × sd` ou vende acima de `mean + EntryMultiplier × sd`. `StopMultiplier` deve superar o multiplicador de entrada. Ignora entradas cujo fechamento já passou a banda externa de stop.

O stop externo é fixado no sinal de entrada. Nas velas seguintes concluídas, encerra toda a compra se a mínima atingir o stop ou o fechamento alcançar a EMA atual de `EmaPeriod`; a venda usa máximas e desigualdade oposta da EMA. O stop não se alarga com bandas futuras. Os extremos são verificados após concluir a vela, seguidos de saída a mercado; o alvo EMA acompanha fechamentos concluídos.

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `BollingerLength` | `20` |
| `EntryMultiplier` | `2` |
| `StopMultiplier` | `3` |
| `EmaPeriod` | `20` |
| `CandleType` | `00:01:00` |
