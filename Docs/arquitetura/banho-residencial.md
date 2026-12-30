# Banho residencial

## Referências e limites

A [documentação do LSPDFR](https://www.lcpdfr.com/wiki/lspdfr/04/features/apartment/) confirma chuveiros funcionais em apartamentos. Ela não detalha a implementação. A integração do Lumen Santé usa ScriptHookVDotNet no modo história e dispensa RAGE Plugin Hook.

A referência de [interiores do GTA Online](https://github.com/SourceModzZ/latest-decompiled-scripts-from-gta-v-enhanced_1.73/blob/main/am_mp_property_int.c) associa o banho à porta do box. A [rotina de banho](https://github.com/SourceModzZ/latest-decompiled-scripts-from-gta-v-enhanced_1.73/blob/main/ob_mp_shower_med.c) usa a transformação desse objeto, animações por modelo, efeitos separados de água e vapor e áudio local. A porta participa da cena sincronizada na abertura e na saída. Os recursos vêm do jogo instalado.

## Implementação no Lumen Santé

- Durante uma visita aos interiores `low` e `mid`, `ShowerDoor` procura a porta pelo modelo. A interação exige distância horizontal de até 1,65 m, desnível de até 1,5 m e o mesmo cômodo quando o jogo identifica ambos. Se a porta não carregar, a busca se repete sem criar objetos. A ausência da porta fica registrada em `startup.log`.
- `ResidenceRuntime` reserva a interação. `ResidenceShower` carrega o dicionário correspondente ao personagem e solicita as partículas de `scr_mp_house`. O [catálogo de partículas](https://github.com/nitanmarcel/GTA-V-Particle-Effects/blob/master/PTFX/PTFX/particles.ini) lista os dois efeitos nesse dicionário. O traje de banho é temporário. A restauração usa componentes, texturas, paletas e acessórios capturados no início. Não há escrita no perfil, no relógio ou no catálogo.
- O personagem começa diretamente sob o jato com `shower_idle_a` ou `male_shower_idle_a` em repetição. A porta serve apenas de referência espacial. A posição e a orientação são calculadas uma vez, preservando o centro do banho e a altura calibrada. A troca de roupa é imediata e não há deslocamento animado de entrada ou saída.
- A câmera fica na horizontal e enquadra cabeça e ombros dos dois modelos de personagem. A referência é a captura de Marina Bay das 19h56. No interior médio, a câmera fica a 1,35 m da posição calibrada, com alvo 60 cm acima da origem do personagem. O campo de visão corresponde a cerca de 68 cm na vertical. O interior pequeno mantém o ponto horizontal de câmera anterior.
- O banho usa o componente superior 15 nos dois modelos e mantém o traje inferior fora do quadro. Ao ativar a calibração, o modelo feminino volta ao top de banho porque o ajuste vertical permite sair do enquadramento. A perda da câmera encerra o banho. A roupa original é restaurada antes de liberar a câmera.
- Água, vapor e som começam junto com a animação. O jato fica 1,25 m acima do centro, com recuo de 8 cm no interior médio e 35 cm no pequeno. O vapor nasce perto do piso.
- **E** encerra o banho, **Esc** cancela e o encerramento automático ocorre após 12 segundos. O limite de carregamento é de 6,5 segundos. Ao concluir ou cancelar normalmente, o médico retorna ao ponto de interação com a roupa e os acessórios originais. A limpeza libera a câmera, os efeitos e o som.

## Calibração

Cada interior usa o mesmo centro para os dois modelos. O deslocamento é calculado a partir da origem de cada animação. As referências são os valores de `center` exportados em 29/12/2026.

| Interior | Calibração | Centro X, Y, Z |
| --- | --- | --- |
| Marina Bay e Paleto | Masculina de Marina Bay | `346.81280, -995.57480, -99.08958` |
| Grapeseed e Sandy Shores | Feminina de Grapeseed | `254.54950, -1000.74000, -99.01000` |

Na [prévia de alto padrão](../milestones/em-andamento/ls-real-estate-high-end.md), o box tem calibração independente. Sem ponto gravado, a porta do box e a altura atual do jogador orientam a cena. **F7 → Record shower and facing** grava o centro e a direção do personagem para as duas animações. A origem da cena compensa a posição e a rotação iniciais do clipe. A câmera recua 1,15 m e a água começa sobre o centro. A posição precisa de validação no jogo.

Novos ajustes do teclado numérico partem desse padrão e o **0** volta a ele.

Com Num Lock ligado, qualquer comando de calibração durante o banho suspende os limites de 12 e 45 segundos. O carregamento e a verificação da animação continuam protegidos. Os eixos horizontais seguem a câmera. Cada passo mede 1 cm, com limite de 1 m em cada sentido. Apenas a origem da cena do personagem muda. Câmera, vapor e jato permanecem no lugar.

O **5** numérico acrescenta uma linha em `real-estate/exports/shower-positions.txt` e registra os mesmos dados em `startup.log`. As coordenadas usam ponto decimal e ordem X, Y, Z. `offset` indica a correção no mundo, `center` o alvo corrigido, `anchor` a origem da cena e `ped` a posição observada. O **0** zera o deslocamento da sessão sem apagar registros anteriores.

## Validação

As regressões cobrem alcance, altura, orientação, enquadramento e duração. No jogo, conferir a posição sob o jato durante todo o ciclo, a câmera próxima, a roupa, os efeitos e o retorno após encerrar ou cancelar. Testar ambos os modelos nos dois interiores.
