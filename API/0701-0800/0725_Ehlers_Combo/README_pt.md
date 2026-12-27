# Ehlers Combo — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Elegant combina derivada/RMS, Fisher inversa e SuperSmoother com decycler, tendência instantânea e sinal/ruído; trigger contrário após período mínimo.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
d = C-C[2]; rms = sqrt(mean(d^2,RmsLength)); fish = rms==0 ? 0 : tanh(d/rms)
angle = pi*sqrt(2)/Length; a=exp(-angle); c2=2*a*cos(angle); c3=-a^2
EO = (1-c2-c3)*(fish+priorFish)/2+c2*priorEO+c3*EO[2]
decycler = C-twoPoleHighPass(C,Length)
alpha = 2/(Length+1); trigger = 2*instantaneousTrend-trend[2]
SNR = variance(decycler,RmsLength)/mean(highPass^2,RmsLength)
long = EO>0 && C>decycler && trigger>trend && SNR>=SnrThreshold; short = mirrored
exit = barsHeld>=ExitLength && adverse trigger
B=(cos(.707*2*pi/Length)+sin(.707*2*pi/Length)-1)/cos(.707*2*pi/Length)
HP=(1-B/2)^2*(C-2*C[1]+C[2])+2*(1-B)*HP[1]-(1-B)^2*HP[2]
trend=(alpha-alpha^2/4)*C+alpha^2*C[1]/2-(alpha-3*alpha^2/4)*C[2]+2*(1-alpha)*trend[1]-(1-alpha)^2*trend[2]
initial trend[0..1]=C[0..1]; initial HP/EO/fish=0; zero RMS -> fish=0
zero noise: SNR=0 if signal variance is zero, otherwise unbounded
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 min` |
| `Length` | `20` |
| `RmsLength` | `10` |
| `SnrThreshold` | `1` |
| `ExitLength` | `5` |

Fontes das fórmulas: [Elegant Oscillator](https://traders.com/Documentation/FEEDbk_docs/2022/02/TradersTips.html), [Decyclers](https://traders.com/Documentation/FEEDbk_docs/2015/09/TradersTips.html).
