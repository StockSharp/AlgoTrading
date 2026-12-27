# Dual Momentum — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Alterna ativo de risco/defensivo por retorno absoluto/relativo; encerra a perna anterior antes de comprar a nova. Apenas long.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
riskyMomentum = riskyClose/riskyClose[Period]-1
safeMomentum = safeClose/safeClose[Period]-1
chooseRisky = riskyMomentum>0 && riskyMomentum>safeMomentum
rotation = sell entire old actual long; wait for completion; buy selected asset on next joined observation
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

Séries externas são fornecidas explicitamente como instrumentos distintos com significado e unidades indicados. Ausências não avançam o sinal conjunto. BTC/TON não fornecem histórico real de VIX, EPU, dominância ou resultados.

Padrões publicados são preservados. O mês incluído de 2024 não cobre 2025 nem aquecimento de 12×30 dias ou 200 semanas. Testes verificam esses limites e declaram perfis mecânicos menores ou com datas deslocadas.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `30 d` |
| `Period` | `12` |
| `SafeSecurity` | `null` |
