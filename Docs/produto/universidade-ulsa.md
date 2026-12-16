# ULSA e formação acadêmica

**Origem:** decisões do usuário em 15/12/2026 e direção de carreira V2. **Status:** escopo de produto confirmado para a milestone Medical Specialization — ULSA.

## Objetivo

A University of San Andreas, Los Santos (ULSA) dá ao jogador uma base de formação que progride pela participação em aulas. A universidade é uma atividade acadêmica independente do progresso profissional.

Decisão registrada em [universidade ULSA](../decisoes/universidade-ulsa.md).

## Cursos

O catálogo contém as cinco especializações já definidas para o produto:

| ID estável sugerido | Curso |
|---|---|
| `cardiology` | Cardiologia |
| `oncology` | Oncologia |
| `neurology` | Neurologia |
| `pulmonology` | Pneumologia |
| `endocrinology` | Endocrinologia |

Hematologia está fora do catálogo. Os IDs são identificadores de implementação sugeridos, não contratos públicos.

## Matrícula e app

- O aplicativo ULSA é adicionado à Home do celular ao lado do Maze Bank.
- O jogador consulta os cursos e se matricula no aplicativo; não há processo de admissão, pré-requisitos ou XP acadêmico.
- Há no máximo um curso ativo por médico. O app mostra o curso atual, frequência e horários. Ao concluir, o app registra a formação e permite iniciar outro curso.
- O prédio da ULSA serve somente para participar das aulas. Matrícula e acompanhamento não exigem interação presencial.

### Gestão do curso

O app abre no **Início** da universidade. O banner apresenta o campus de Richman. Três comunicados fixos podem ser abertos pelo título ou por **Avisos** na barra inferior. A aba Campus traz o endereço em [Richman Street, Richman, Los Santos](https://thegta.wiki/wiki/university-of-san-andreas-los-santos/) e o acesso aos horários. A barra inferior acompanha as páginas de curso e o cabeçalho se estende por trás da Dynamic Island.

Com matrícula ativa, **Meu curso** abre o resumo sem passar pelo catálogo. **Agenda**, **Matrícula** e o cartão da próxima aula oferecem atalhos diretos. Sem curso ativo, **Cursos** abre o catálogo para matrícula ou retomada. O **Perfil** mostra apenas cursos ativos, trancados ou concluídos do médico. O cabeçalho azul tem logo centralizada, sem setas ou sino. O comando de voltar do celular preserva a navegação por origem.

- **Resumo** apresenta o foco do curso, a próxima aula, a data, o turno e a janela de entrada. Durante a tolerância, informa que a entrada está aberta.
- **Agenda** exibe os temas, resumos e datas previstas das aulas restantes, duas por página. Use Anterior, Próxima ou a roda do mouse. A sequência segue o [cronograma temático](universidade-ulsa-cronograma.md). A projeção usa uma aula por dia útil e considera a reprise das 13h se a janela da manhã já fechou.
- **Habilidades** apresenta apenas aquisições efetivas do médico, inclusive após desistência. Sem aquisições, o app mostra o estado vazio. Quando houver aquisições, o histórico também fica disponível no Perfil. O catálogo não tem atalho de habilidades.
- **Matrícula** oferece confirmação ou cancelamento para trancar, retomar ou desistir. Trancar preserva as presenças, interrompe a agenda e os avisos e libera outro curso. É possível manter várias matrículas trancadas, mas apenas uma ativa. Retomar exige vaga e recalcula as datas. Desistir permite recomeçar do zero e mantém as habilidades adquiridas.

## Frequência e horários

- Cada curso exige dez aulas frequentadas. Frequência é contagem de sessões concluídas, sem barra de XP nem nível acadêmico.
- A grade é de segunda a sexta: bloco matutino 08h–12h e bloco vespertino 13h–17h.
- A janela de entrada é 07h30–08h30 para a manhã e 12h30–13h30 para a tarde.
- A participação começa na porta do prédio em Richman, indicada pela mochila no mapa principal e no minimapa. Não há marcador 3D. Dentro da janela, a sequência do rabbit hole mostra o horizonte de Los Santos em timelapse até 12h ou 17h e volta ao médico.
- A aula da tarde repete a da manhã. Só é possível ganhar uma presença por dia útil. Fora da janela ou longe da porta, a aula não começa. O aviso de falta aparece uma vez se ambas as janelas passarem sem presença. Aula perdida não reprova nem reduz a frequência já obtida.
- As janelas e os blocos horários têm como referência horários universitários publicados; links estão na [decisão ULSA](../decisoes/universidade-ulsa.md).

## Desbloqueios futuros

O progresso de aulas deve permitir que habilidades futuras fiquem elegíveis conforme a frequência avança, sem exigir a conclusão integral do curso. Cada habilidade poderá indicar seu curso e o mínimo de aulas frequentadas. Esta milestone implementa o cálculo/contrato de elegibilidade com dados de teste, mas não define catálogo de habilidades, efeitos, árvore visual, pontos ou escolha/equipamento de habilidades.

## Limites

Esta milestone não altera XP, níveis ou oportunidades de carreira, não cria casos médicos ou missões, e não concede progresso profissional ao concluir um curso. A conclusão registra somente a formação acadêmica. Para progressão profissional, consulte [carreira e mundo aberto](carreira-e-mundo-aberto.md); habilidades permanecem sujeitas à direção futura em [atendimento e progressão](atendimento.md).
