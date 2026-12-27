# Buy The Dips Trend

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Com as EMA formadas, cruzamento estrito da rápida acima da lenta define `+Volume`; abaixo define `−Volume`. Igualdade anterior permite cruzamento, mas igualdade atual não dispara sinal. Os padrões são EMA 50/200 nos fechamentos de um minuto. Um sinal reverte toda a posição oposta realmente executada.

Proteções nativas `TakeProfitPercent` e `StopLossPercent` usam execuções reais de entrada e saída a mercado; zero desativa a proteção correspondente. Podem executar entre velas de sinal. Após saída protetora, fica sem posição até novo cruzamento; manter a EMA rápida do mesmo lado não causa reentrada.

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `FastEmaPeriod` | `50` |
| `SlowEmaPeriod` | `200` |
| `TakeProfitPercent` | `0.7` |
| `StopLossPercent` | `2` |
| `CandleType` | `00:01:00` |
