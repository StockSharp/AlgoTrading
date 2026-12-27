# Estratégia Avançada de Multi-Sazonalidade

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Opera com base em períodos sazonais predefinidos. Até quatro períodos podem ser configurados com data de entrada individual, dias de manutenção e direção.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
Periods := [MM-dd|holdingDays|Buy/Sell], 1..4
active := UTC_date in [period.start, period.start+holdingDays)
period := first_configured_active_period
target := active ? period.side*Volume : 0
expired_period => target=0
overlap_priority := configuration_order
calendar := UTC; year_boundary=true; leap_day=true
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

Configure Periods antes de iniciar. São usados dias de calendário UTC, inclusive viradas de ano e dias bissextos; o primeiro período configurado tem prioridade.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| CandleType | 1 d |
| Periods | [] |

## Código-fonte

- [C#](CS/AdvancedMultiSeasonalityStrategy.cs)
- [Python](PY/advanced_multi_seasonality_strategy.py)
