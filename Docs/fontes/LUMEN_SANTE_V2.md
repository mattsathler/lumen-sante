# Lumen Santé — Nova direção do projeto

**Status:** decisões de produto e brainstorming consolidado  
**Data:** 12/12/2026  
**Destinatário:** Codex / desenvolvimento do plugin

## 1. Orientação ao Codex

Lumen Santé será reconstruído a partir de uma nova visão de produto. Este documento prevalece sobre decisões conflitantes da documentação anterior. Os arquivos antigos são referências históricas, não requisitos automaticamente válidos.

Não presumir que código existente deva ser reaproveitado ou descartado sem inspeção. Não implementar propostas pendentes como requisitos aprovados. Este documento não autoriza, por si só, alterações no código.

## 2. Visão do produto

Lumen Santé é um RPG de carreira médica em mundo aberto para GTA V. O jogador é médico mesmo fora do expediente. O hospital é uma base de atuação, não uma prisão nem o único ambiente de gameplay.

Priorizar diversão, liberdade, identidade profissional, progressão e imersão sobre fidelidade clínica excessiva.

Referências:
- **LSPDFR:** freeroam, callouts e situações dinâmicas.
- **The Sims 3:** carreira persistente e convocações inesperadas fora do expediente.
- **The Sims 4 — Ao Trabalho:** investigação médica acessível, exames e eliminação de possibilidades diagnósticas.
- **Path of Exile:** grafo interconectado de passivas, em escala significativamente menor.

O jogador exerce medicina, não uma carreira de paramédico.

## 3. Decisões confirmadas

### 3.1. Médico híbrido e freeroam

- Combinar vínculo hospitalar com atividades externas e oportunidades particulares.
- Permitir que o jogador explore o mapa entre compromissos profissionais.
- Criar razões profissionais para dirigir e visitar diferentes pontos do mapa.
- Explorar convocações inesperadas, inclusive quando o jogador estiver em casa ou fora do expediente.
- Utilizar missões guiadas quando isso beneficiar a experiência.

### 3.2. Agenda profissional

A agenda organiza compromissos com propósito, horário e local, em vez de apenas gerar consultas e retornos repetitivos.

Exemplo aprovado como conceito: congresso médico em Sandy Shores às 18h. O jogador se desloca até o local, participa mediante uma interação, a câmera se afasta, o tempo avança e o controle retorna ao jogador ao final do evento.

Explorar a linguagem cinematográfica nativa do GTA V para atividades que não precisam ser integralmente jogáveis. A implementação técnica da transição ainda precisa ser validada.

### 3.3. Especializações

As cinco especializações definidas para o novo projeto são:

| Identificador sugerido | Especialização | Área de atuação |
|---|---|---|
| `cardiology` | Cardiologia | Cardiovascular |
| `oncology` | Oncologia | Oncológica |
| `neurology` | Neurologia | Neurológica |
| `pulmonology` | Pneumologia | Respiratória |
| `endocrinology` | Endocrinologia | Endócrina e metabólica |

Cada especialização possui progressão independente. O jogador pode possuir e desenvolver mais de uma especialização simultaneamente.

| Nível | Título de gameplay |
|---|---|
| 1 | Residente |
| 2 | Clínico |
| 3 | Especialista |
| 4 | Chefe do Setor |

Esses títulos são níveis de gameplay, não uma reprodução literal da formação médica real.

Os callouts devem ser direcionados conforme a especialização e seu nível. A especialização é um fator central da carreira, não apenas um título ou bônus numérico.

### 3.4. Callouts e missões

- Gerar atividades dentro e fora do hospital.
- Considerar especializações e níveis do jogador ao selecionar oportunidades.
- Conceder XP pela realização de missões.
- Evitar que todas as missões sejam variações da mesma consulta.
- Preservar a identidade de médico, sem transformar o jogador em paramédico.

Exemplos ilustrativos, ainda não constituindo um catálogo aprovado:

| Área | Residente | Clínico | Especialista | Chefe do Setor |
|---|---|---|---|---|
| Cardiologia | Avaliação de rotina | Visita domiciliar | Parecer especializado | Congresso regional |
| Oncologia | Investigação inicial | Acompanhamento particular | Segunda opinião | Reunião oncológica |
| Neurologia | Avaliação inicial | Atendimento externo | Caso raro | Conferência médica |
| Pneumologia | Tosse persistente | Avaliação domiciliar | Investigação pulmonar | Projeto institucional |
| Endocrinologia | Avaliação metabólica | Acompanhamento particular | Parecer especializado | Evento institucional |

### 3.5. Diagnóstico simplificado

Abandonar a exigência de interpretação clínica detalhada, protocolos complexos e raciocínio médico especializado por parte do jogador.

- Cada caso possui uma doença verdadeira definida pelo sistema.
- Manter sintomas como parte da investigação.
- Apresentar possibilidades diagnósticas ao jogador.
- A realização de exames permite descartar doenças ou destacar possibilidades.
- O jogador pode continuar investigando até restar uma possibilidade ou arriscar um diagnóstico antecipadamente.
- A build pode facilitar a investigação por meio de passivas.

Fluxo conceitual:

```mermaid
flowchart TD
    A[Receber paciente] --> B[Investigar sintomas]
    B --> C[Realizar exame]
    C --> D[Descartar ou destacar doenças]
    D --> E{Confirmar diagnóstico?}
    E -- Não --> C
    E -- Sim --> F[Registrar diagnóstico]
    F --> G[Concluir atendimento conforme regras do caso]
```

O catálogo clínico e o formato de doenças anteriores devem ser reavaliados para atender a essa nova mecânica. Não transportar automaticamente o modelo antigo de estágios, resultados numéricos e protocolos.

### 3.6. Exames

Todos os exames devem ser realizados pelo próprio jogador. Não delegar sua execução a enfermeiros NPCs como na versão anterior.

A forma exata de execução de cada exame ainda será definida. Interações físicas, animações e interfaces próprias são possibilidades. Não pressupor que cada exame precise de um minigame complexo.

### 3.7. Build e grafo de passivas

- Grafo inspirado em Path of Exile, em escala menor.
- Progressão associada ao XP obtido nas missões.
- Passivas devem facilitar o trabalho e personalizar a experiência.
- A build pode influenciar o diagnóstico e a chance de falha de procedimentos.
- Preparar o conceito para passivas próprias de cada especialização no futuro.
- Não confundir nível de especialização (elegibilidade para callouts) com vantagens da build.

Exemplos expressamente indicados pelo usuário:

- Aumento da chance de descartar ou destacar uma possível doença respiratória.
- Aumento da chance de descartar ou destacar uma possível doença oncológica.
- Redução da chance de falha na coleta sanguínea.

Percentuais, custos, quantidade de nós, conexões e fórmulas ainda não foram definidos.

### 3.8. IA

Explorar conversas naturais com pacientes por voz, especialmente Gemini Live. Manter sintomas como parte da interação. A integração é uma direção desejada, não uma implementação validada nem uma dependência técnica obrigatória já aprovada.

### 3.9. Identidade visual e integração GTA V

- Interface própria, reconhecível como Lumen Santé.
- Identidade minimalista, orientada pela nova logo apresentada pelo usuário, com traçado cardíaco e vermelho como destaque.
- Preservar como acertos conceituais o navegador ingame para o hospital e os HUDs nativos nas interações com móveis, como cadeiras e computadores.
- Evitar depender da interface nativa de missões do GTA para toda a experiência profissional.
- Paleta exata, tipografia, tecnologia de renderização e layouts ainda não foram aprovados.

### 3.10. Cirurgias

Procedimentos cirúrgicos ficam fora do escopo atual. O sistema cirúrgico será desenvolvido futuramente, com possibilidade de formação e progressão próprias. Não antecipar sua implementação.

## 4. Propostas de design ainda não aprovadas

As seguintes propostas surgiram no brainstorming e precisam de confirmação antes de se tornarem requisitos:

- XP profissional geral para pontos de passivas e XP separado por especialização.
- Ingresso em especializações por evento de formação agendado, em vez de desbloqueio livre ou por nível.
- Manter callouts de níveis anteriores disponíveis após promoções.
- Limitar a uma única chefia ativa por jogador ou permitir múltiplas chefias.
- Passivas gerais de remuneração, XP, velocidade de exames e frequência de oportunidades externas.
- Nós notáveis e keystones com efeitos mais amplos ou contrapartidas.
- Garantir que a doença verdadeira nunca seja descartada pelo sistema e que o diagnóstico possa ser alcançado sem passivas.
- Impedir repetição de exames apenas para sortear novamente pistas diagnósticas; permitir repetição quando houver justificativa.
- Separar atividades jogáveis de eventos cinematográficos e compromissos de deslocamento.
- Perfil profissional persistente, residência pessoal, veículo e histórico de carreira.
- Processamento laboratorial automatizado após coleta realizada pelo jogador.

## 5. Pontos em aberto

- Como o jogador inicia uma especialização e qual seu estado inicial.
- Regras de promoção, experiência, recompensas e eventuais requisitos de formação.
- Se a chefia é apenas um nível ou também um cargo institucional ativo.
- Frequência, seleção, concorrência, aceitação e recusa de callouts.
- Horários, duração, tolerância a atrasos e consequências de compromissos perdidos.
- Catálogo de doenças e exames por especialização.
- Regras de destaque, descarte, falha, repetição e resolução de diagnósticos incorretos.
- Tratamentos e critérios de conclusão de atendimento.
- Estrutura definitiva do grafo e integração das futuras passivas específicas.
- Persistência, arquitetura, interfaces próprias e integração de voz.
- Viabilidade técnica de câmera, avanço de tempo e sincronização com a agenda.

## 6. Direção de implementação

Recomendações para planejamento, não ordem de execução aprovada:

1. Inspecionar o repositório e identificar sistemas antigos conflitantes com esta visão.
2. Propor um núcleo modular para carreira, especializações, callouts, agenda, diagnóstico, exames e passivas.
3. Validar um ciclo completo de gameplay pequeno antes de expandir o catálogo: receber missão, deslocar-se, investigar, executar exames, diagnosticar e receber XP.
4. Validar no GTA V a experiência de freeroam, interfaces e eventos cinematográficos.
5. Expandir conteúdo das cinco especializações sem duplicar desnecessariamente os sistemas centrais.

Não tratar identificadores, exemplos, valores ou diagramas deste documento como contratos técnicos definitivos. A arquitetura anterior (GTA V Legacy, RAGE Plugin Hook, C# e integração nativa) é contexto histórico a verificar no repositório, não uma nova decisão técnica tomada neste brainstorming.

## 7. Critérios de produto

- O jogador tem motivos para sair do hospital e utilizar o mundo aberto.
- A carreira existe também fora do plantão.
- As cinco especializações e seus quatro níveis influenciam os callouts.
- Múltiplas especializações podem coexistir.
- O diagnóstico é acessível sem exigir conhecimento médico real.
- O jogador realiza os exames pessoalmente.
- As passivas produzem vantagens perceptíveis.
- A interface possui identidade própria e minimalista.
- Cirurgias permanecem reservadas para o futuro.

**Princípio central:** o Lumen Santé deve ser divertido como jogo antes de ser complexo como simulador médico.
