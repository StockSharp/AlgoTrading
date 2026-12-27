# Bitcoin CME–Spot Spread
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Negocia a ponta futura do spread CME Bitcoin / Bitfinex BTCUSD. Defina `Security` como contrato futuro e `SpotSecurity` como outro instrumento à vista na mesma moeda de cotação. Os dois fluxos devem fornecer velas concluídas do mesmo intervalo. Apenas aberturas UTC idênticas formam pares; uma ponta ausente nunca é substituída por preço antigo.

O spread é `F − S`. As bandas de Bollinger usam a média e o desvio padrão populacional dos **`Length` pares anteriores**, sem o par atual. Sem posição, compra `Volume` abaixo da banda inferior ou vende `Volume` acima da superior. Não há entrada antes de completar a janela ou com desvio zero.

Os quatro níveis cumulativos ficam a `1, 2, 3, 4 × TakeProfitStepPercent` por cento do preço médio ponderado das execuções reais de entrada. Cada nível encerra um quarto da quantidade inicial executada. O saldo é arredondado para baixo ao passo de volume; posições pequenas podem combinar níveis. `MaxHoldBars` conta pares após a primeira execução e encerra todo o saldo sem depender de novo sinal. As saídas usam fechamentos concluídos; a ponta à vista apenas fornece dados.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `SpotSecurity` | `null` |
| `Length` | `20` |
| `BandMultiplier` | `2` |
| `MaxHoldBars` | `100` |
| `TakeProfitStepPercent` | `1` |
| `CandleType` | `00:01:00` |
