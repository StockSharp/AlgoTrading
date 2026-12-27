# Bitcoin Leverage Sentiment
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Negocia cruzamentos do Z-score da razão publicada entre posições compradas e vendidas de Bitcoin. Configure `RatioHistoryFile` com um CSV UTF-8 real e cabeçalho `Time,LongShortRatio`. As publicações devem ter horários UTC estritamente crescentes e razões positivas com ponto decimal. O caminho vazio precisa ser configurado antes do início. Velas de preço não substituem dados de sentimento.

Cada vela concluída consome apenas observações publicadas até seu fechamento. Linhas futuras ficam indisponíveis e linhas consumidas não repetem sinais. A média e o desvio padrão populacional de `ZLength` observações incluem a publicação atual. Sem janela completa ou com desvio zero não há sinal.

Cruzar `LongEntry` para cima define `+Volume`; cruzar `ShortEntry` para baixo define `−Volume`. Compras encerram ao cruzar `LongExit` para baixo, vendas ao cruzar `ShortExit` para cima. `TradeDirection = null` permite ambos, `Buy` apenas compras e `Sell` apenas vendas. Uma entrada oposta proibida pode encerrar a posição existente, mas não abrir exposição proibida. As ordens usam toda a diferença para a posição realmente executada. Não há stops de proteção.

Se várias razões ficarem disponíveis numa vela, todas entram na janela e o Z-score final é comparado ao da vela de preço anterior. Publicações intermediárias não apagam um cruzamento ainda válido no fechamento.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `RatioHistoryFile` | `""` |
| `ZLength` | `252` |
| `LongEntry` | `1` |
| `LongExit` | `-1.618` |
| `ShortEntry` | `-1.618` |
| `ShortExit` | `1` |
| `TradeDirection` | `null` |
| `CandleType` | `1.00:00:00` |
