# AstraOS

**Data:** 27/12/2026. **Origem:** pedido do usuário para criar/refinar a milestone `astra-os`.

## Decisões

- AstraOS usa renderizador 2D próprio, no padrão visual e de interação do Windows 98 apresentado na referência do usuário. A exceção cobre somente o shell desktop e as janelas dos apps AstraOS. O telefone mantém seu renderer próprio; menus externos continuam em LemonUI.
- O LSHP aparece em todas as estações registradas. X-ray aparece somente na estação da sala de Raio X; MRI aparece somente na estação da ressonância.
- **World simulation while using a computer** é uma preferência global do jogador, disponível no LSHP mobile e desktop, compartilhada entre médicos e inicialmente **Active**. Ela só tem efeito enquanto o AstraOS está aberto.
- Em **Paused**, o requisito de produto é congelar o mundo inteiro e manter a interface AstraOS respondendo. O usuário autorizou pesquisar uma técnica compatível; uma aproximação por slow motion ou pausa parcial não satisfaz a decisão.

## Alternativa substituída

A [decisão ui-rework](ui-rework.md) estabelecia LemonUI fora do celular. A nova exceção de AstraOS foi aprovada depois dessa decisão para sustentar o desktop de janelas quadradas da referência. Não altera a apresentação de outros menus.

## Impacto

- O desktop terá renderer, assets e hit testing próprios, inspirados na implementação C# do celular. Não usará WebView, CEF, navegador nem uma nova biblioteca de UI.
- A paridade de uniformes segue o app mobile atual: Nurses, Doctors, Surgeons e Reception, cada função em Male/Female. Isso inclui Reception, embora o documento histórico da milestone LSHP descreva três funções.
- O estado global de simulação fica em armazenamento próprio do AstraOS, separado dos dados LSHP por médico. Falha de leitura usa **Active** sem sobrescrever o arquivo inválido.
- A pausa não pode alterar a taxa natural do relógio definida em [Time Adjustments](../milestones/concluidas/time-adjustments.md); relógio e duração de exames devem retomar sem salto.
- A sessão de exame continua sendo propriedade do runtime clínico; as janelas de X-ray e MRI apenas apresentam e acionam o procedimento existente.

## Limite técnico atual

`SET_TIME_SCALE(0)` mantém o jogo em uma escala mínima segundo a [referência do native](https://appi-rp.com/natives/0x1d408577d440e81e), portanto não equivale a congelar o mundo. A [discussão de SHVDN sobre o pause](https://github.com/scripthookvdotnet/scripthookvdotnet/discussions/1315) relata que o menu de pausa suspende chamadas a `Tick`, que o renderer e o input do AstraOS precisam. Nenhuma alternativa foi demonstrada no GTA V Enhanced. A milestone permanece bloqueada para prontidão até comprovar pausa/resume completo com a janela interativa ou até o usuário revisar o requisito.
