# Carreira e mundo aberto

**Origem:** [LUMEN_SANTE_V2.md](../fontes/LUMEN_SANTE_V2.md), seções 3.1–3.4, e [decisão posterior sobre múltiplos médicos](../decisoes/multiplos-medicos.md). **Status:** conceitos confirmados; regras de execução em aberto.

## Médicos jogáveis

O jogador pode criar, selecionar, editar e excluir vários médicos por meio das interfaces do plugin. Cada perfil deve manter seus próprios dados de carreira quando esses sistemas forem implementados. A aparência usa o [criador próprio](../decisoes/criador-proprio.md), na sala mugshot e com recursos freemode do GTA.

As roupas personalizadas pertencem ao médico correspondente. O jogador poderá gerenciá-las em um menu próprio, conforme a [decisão de personalização](../decisoes/personalizacao-de-roupas.md).

Cada médico também terá residência e carro particular vinculados ao seu perfil. O protótipo de residência do projeto anterior será avaliado para reaproveitamento; o carro exige implementação e persistência próprias. Consulte a [decisão sobre residência e carro](../decisoes/residencia-e-carro-por-medico.md).

A primeira entrega de veículo está na [milestone player-vehicle](../milestones/concluidas/player-vehicle.md): cada médico recebe um Blista gratuito, com marcador persistente e recuperação pelo F6 em ponto seguro. Entrega aceita pelo usuário em 13/12/2026. Compras e outros veículos permanecem para o futuro.

## Médico híbrido

O jogador combina vínculo hospitalar, atividades externas e oportunidades particulares. Pode explorar Los Santos entre compromissos. Convocações inesperadas podem chegar em casa ou fora do expediente. As atividades devem oferecer razões profissionais para visitar diferentes pontos do mapa.

## Agenda

Cada compromisso possui propósito, horário e local. O conceito aprovado de exemplo é um congresso em Sandy Shores às 18h: deslocamento até o local, interação, transição cinematográfica com avanço de tempo e retorno do controle. A viabilidade técnica da câmera e da passagem de tempo ainda precisa de validação no jogo. Não transformar o exemplo em evento obrigatório do catálogo.

## Especializações

| ID sugerido | Especialização | Área |
|---|---|---|
| `cardiology` | Cardiologia | Cardiovascular |
| `oncology` | Oncologia | Oncológica |
| `neurology` | Neurologia | Neurológica |
| `pulmonology` | Pneumologia | Respiratória |
| `endocrinology` | Endocrinologia | Endócrina e metabólica |

Cada especialização progride de forma independente e várias podem coexistir. Os IDs são sugestões, não contrato técnico.

| Nível | Título de gameplay |
|---|---|
| 1 | Residente |
| 2 | Clínico |
| 3 | Especialista |
| 4 | Chefe do Setor |

Esses títulos são níveis de jogo, não uma reprodução literal da formação médica. Especialização e nível direcionam callouts; não são apenas bônus numéricos.

A formação acadêmica da ULSA é um sistema separado. Frequência nos cursos não concede XP de carreira nem altera níveis profissionais; ela pode liberar elegibilidade para passivas futuras conforme as aulas avançam. Consulte [ULSA e formação acadêmica](universidade-ulsa.md).

## Callouts e missões

O sistema gera atividades no hospital e fora dele, considera especialização e nível, e concede XP por missões realizadas. As missões precisam variar além de consultas repetidas. A tabela de exemplos por área e nível da [fonte](../fontes/LUMEN_SANTE_V2.md) é ilustrativa e não constitui catálogo aprovado.
