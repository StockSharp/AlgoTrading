# Estratégia de Correlação com Índice de Altcoins

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia compara as tendências de EMA do instrumento negociado e de um índice de referência. Abre comprado quando ambas as EMAs rápidas estão acima de suas EMAs lentas, e vendido quando ambas estão abaixo. A lógica inversa opcional permite operar contra a tendência do índice ou ignorá-lo completamente.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
main := sign(main_fast_EMA-main_slow_EMA)
index := sign(index_fast_EMA-index_slow_EMA)*(IsInverseSignal ? -1 : 1)
IsIndexReferenceSkipped => index=main
L/S := main=index && main!=0
required := formed_inputs && (skip || main.OpenTime=index.OpenTime)
opposite_synchronized_signal => reverse_full_position
missing_or_stale_reference => no_signal
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

Defina IndexSecurity ou habilite explicitamente IsIndexReferenceSkipped. As duas velas devem estar formadas e ter a mesma abertura.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| FastEmaLength | 47 |
| SlowEmaLength | 50 |
| IndexFastEmaLength | 47 |
| IndexSlowEmaLength | 50 |
| CandleType | 5 min |
| IsIndexReferenceSkipped | false |
| IsInverseSignal | false |
| IndexSecurity | null |

## Código-fonte

- [C#](CS/AltcoinIndexCorrelationStrategy.cs)
- [Python](PY/altcoin_index_correlation_strategy.py)
