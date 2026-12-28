# AstraOS

**Data:** 27/12/2026. **Origem:** pedido do usuário para criar/refinar a milestone `astra-os`.

## Decisões

- AstraOS usa renderizador 2D próprio, no padrão visual e de interação do Windows 98 apresentado na referência do usuário. A exceção cobre somente o shell desktop e as janelas dos apps AstraOS. O telefone mantém seu renderer próprio; menus externos continuam em LemonUI.
- O LSHP aparece em todas as estações registradas. X-ray aparece somente na estação da sala de Raio X; MRI aparece somente na estação da ressonância.
- Em 27/12/2026 o usuário adiou a preferência de pausa global. O mundo continua ativo durante toda a sessão, inclusive em exames.

## Alternativa substituída

A [decisão ui-rework](ui-rework.md) estabelecia LemonUI fora do celular. A nova exceção de AstraOS foi aprovada depois dessa decisão para sustentar o desktop de janelas quadradas da referência. Não altera a apresentação de outros menus.

## Impacto

- O desktop terá renderer, assets e hit testing próprios, inspirados na implementação C# do celular. Não usará WebView, CEF, navegador nem uma nova biblioteca de UI.
- A paridade de uniformes segue o app mobile atual: Nurses, Doctors, Surgeons e Reception, cada função em Male/Female. Isso inclui Reception, embora o documento histórico da milestone LSHP descreva três funções.
- A sessão de exame continua sendo propriedade do runtime clínico; as janelas de X-ray e MRI apenas apresentam e acionam o procedimento existente.
