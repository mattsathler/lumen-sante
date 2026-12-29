# Lumen Santé

Com a entrega da [ui-rework](Docs/milestones/concluidas/ui-rework.md), os menus usam LemonUI e o acompanhamento do plantão fica em **LSHP → Current shift**.

Recomeço do Lumen Santé para GTA V Enhanced, sem RAGE Plugin Hook. A etapa atual integra a universidade ULSA ao celular e ao mundo aberto.

A organização do planejamento está em [Docs/README.md](Docs/README.md). [Plugin Start](Docs/milestones/concluidas/plugin-start.md) e [Character Selection](Docs/milestones/concluidas/character-selection.md) foram encerradas por aceite do usuário em 13/12/2026.

[player-vehicle](Docs/milestones/concluidas/player-vehicle.md), [Legacy Version](Docs/milestones/concluidas/legacy-version.md) e [player-cellphone](Docs/milestones/concluidas/player-cellphone.md) foram concluídas por aceite do usuário. O celular substitui o telefone durante a sessão do médico e inclui o Maze Bank; o [estudo de compatibilidade](Docs/arquitetura/legacy-version-viabilidade.md) registra a matriz Legacy/Enhanced validada.

## Eclipse Hospital no Legacy

O [hospital Eclipse](tools/Eclipse/README.md) está validado no GTA V Legacy, com as 563 rotas da matriz concluindo entre o lote e os retestes. O pacote de navegação 1.5 contorna as estantes da farmácia e a passagem estreita junto ao café. A integração do elevador com a navegação da cobertura está planejada separadamente.

## Universidade ULSA

A [milestone ULSA](Docs/milestones/concluidas/medical-specialization.md) aguarda validação no Enhanced. Com o jogo fechado, copie `artifacts/Enhanced/LumenSante.dll` e `artifacts/Enhanced/LumenSante/assets` para `scripts/` e `scripts/LumenSante/assets/`, respectivamente. Preserve os dados existentes, inclusive a pasta `lsu/`. O pacote inclui o ícone, o cabeçalho e o banner do campus da ULSA.

Abra o app ULSA, toque em **Cursos**, selecione um curso e confirme a matrícula. Localize a mochila azul da ULSA no mapa ou minimapa em Richman, aproxime-se a pé da porta e use **E** (ação de contexto). De segunda a sexta, a entrada abre das 07h30 às 08h30 e das 12h30 às 13h30. A aula das 13h é uma reprise da aula das 08h. Cada dia útil vale uma presença. A falta só é avisada depois das 13h30 se perder as duas oportunidades. Com dez, é possível escolher outro curso. Consulte o [guia técnico e de diagnóstico](Docs/arquitetura/universidade-ulsa.md).

A barra de navegação também fica disponível dentro de cada curso. O app abre no **Início** da ULSA, com comunicados, atalhos e informações do campus. Com matrícula ativa, **Meu curso** leva diretamente ao resumo. Toque no cartão da próxima aula ou em **Agenda** para consultar as datas previstas. A aba **Habilidades** mostra as aquisições de todos os cursos. Em **Matrícula**, você pode trancar, retomar ou desistir após confirmar. Trancar preserva as presenças e libera outra matrícula. Desistir zera o progresso apenas daquele curso e mantém as habilidades. Use **Perfil** para consultar matrículas trancadas e cursos concluídos. Voltar navega dentro do app. A barra inferior do aparelho retorna ao celular.

**F7** — Com os menus fechados, fique a pé na posição desejada para a porta da ULSA e pressione F7. A notificação mostra X, Y, Z e a orientação H em graus. A última linha com `ULSA F7` em `scripts/LumenSante/startup.log` contém os mesmos valores para copiar. O marcador permanece onde está.

**Atalho de teste da ULSA** — Com matrícula ativa e menus fechados, pressione **Ctrl+Shift+F8** para avançar o relógio do jogo até o próximo horário disponível em um dia sem presença (08h ou 13h). O atalho pula fins de semana e pode mudar a data. Use **E** na entrada para assistir à aula normalmente.

## Estrutura e build

O código fica dividido em arquivos de `src/LumenSante/`. O build produz uma DLL única; o código-fonte não precisa ser monolítico.

```text
src/LumenSante/
  Academics/             ULSA e calendário acadêmico
  Apps/                  Apps do celular e feed de eventos
  Characters/Contracts/  Contrato público de personagens
  Interface/             Character Selection, HUD e Phone por app
  Persistence/           Estado de sessão em disco
  Runtime/               Integração com GTA e natives
  Startup/               Fluxo e coordenação da abertura
tests/LumenSante.StartupChecks/
  Academics/ Apps/ Characters/ Hud/ Persistence/ Runtime/ Startup/
scripts/                 Build, exportação de arte e validação
Docs/                    Produto, decisões, milestones e auditorias
Skills/                  Instruções de trabalho do projeto
Assets/                  Branding, LSHP, Phone e Material Icons
Dependencies/            API externa de compilação
tools/Eclipse/           Fonte e automação da navegação do hospital
```

`artifacts/` contém pacotes e prévias locais; `.dotnet-cli/` é o cache usado pelos scripts. Ambos são ignorados pelo Git. A pasta `eclipse_hosptial/` preserva a grafia do nome DLC já registrado no jogo; o guia de `tools/Eclipse/` documenta como instalar e atualizar esse conteúdo.

**Ctrl+Shift+F9** grava um relatório somente de leitura em `scripts/LumenSante/diagnostics/`, incluindo o estado do veículo próprio. Consulte o [estudo de viabilidade](Docs/arquitetura/character-selection-viabilidade.md) para os limites do diagnóstico de personagens e a [milestone player-vehicle](Docs/milestones/concluidas/player-vehicle.md) para os testes controlados do Blista (`Ctrl+Shift+F10` com UI fechada e médico ativo).

Na segunda linha da Home, [**Agenda**](Docs/milestones/concluidas/phone-agenda.md) reúne aulas, provas, eventos da ULSA, previsões da oficina Ride4U e [plantões do Eclipse](Docs/milestones/concluidas/medical-duty.md) por médico. Use o menu para mudar a vista e a lupa para pesquisar. A ULSA salva o histórico de aulas, faltas, trancamentos e retomadas no arquivo acadêmico v5. A primeira gravação após a atualização conserva o arquivo anterior em `.bak`. Instale a DLL junto com a pasta de assets para incluir o ícone.

O [ciclo de pacientes do Eclipse](Docs/milestones/concluidas/patients-pilot.md) funciona sem intervenção do jogador. Os pacientes passam pela recepção, aguardam sentados na Clínica, são atendidos pelos médicos de plantão e saem pela porta principal. No [piloto de doenças](Docs/milestones/concluidas/patients-diseases.md), cada paciente recebe uma das dez doenças, uma queixa e um histórico. O médico NPC realiza o exame, confirma o diagnóstico e conclui o tratamento. O `startup.log` registra as etapas por visita. As visitas persistem em reloads do plugin na mesma sessão do GTA.

Na Home do celular, **LSHP → Current shift** mostra o cargo, os pontos, o tempo restante ou a hora extra e as tarefas de coleta, Raio X e MRI. Em **Settings**, ajuste o limite de pacientes do Eclipse, escolha a frequência de callouts e edite uniformes da equipe. As opções são salvas por médico. Consulte o [guia da LSHP](Docs/milestones/concluidas/lshp.md) para instalação, padrões e testes no jogo.

Nos computadores das clínicas e das salas de imagem do Eclipse, sente-se e pressione **E** novamente para usar o AstraOS. Abra LSHP, X-ray ou MRI conforme a estação. **Esc** retorna à cadeira; **Backspace** ou o botão direito levanta. Consulte a [milestone AstraOS](Docs/milestones/concluidas/astra-os.md).

[player-diagnostic](Docs/milestones/concluidas/player-diagnostic.md) foi entregue por aceite do usuário em 29/12/2026, com fila de pacientes no Clinic, exames diagnósticos, prescrição, internação e alta pelo jogador.

Cada médico salva a data e a hora do GTA junto com sua sessão. Ao entrar ou trocar de médico, um timelapse de três segundos na câmera aérea leva ao horário salvo. Perfis antigos adotam a data e a hora do jogo na primeira chegada. Consulte [dados e recuperação](Docs/arquitetura/plugin-start.md).

**F6** abre **Dev Settings**. Escolha **Manage doctors** para gerenciar os médicos. Sem perfis, o criador abre automaticamente depois da subida e do fade. No criador, **Character** reúne nome, modelo e aparência. **Wardrobe** reúne roupas e acessórios. Use as setas para navegar, Enter para confirmar e voltar para retornar ao item anterior. É possível criar, selecionar, editar e excluir médicos; exclusão e descarte exigem confirmação. A prévia usa a sala mugshot, com câmera aproximada nas opções faciais. O antigo teste Ctrl+F8 foi retirado.

1. Instale o SDK do .NET com suporte a projetos `net48` e o .NET Framework 4.8 Developer Pack.
2. Coloque `ScriptHookVDotNet3.dll` da versão SHVDNE escolhida em `Dependencies/`.
3. Execute `./scripts/Build-Plugin.ps1 -Edition Enhanced` ou `./scripts/Build-Plugin.ps1 -Edition Legacy`. Os pacotes ficam em `artifacts/<Edition>` e incluem a DLL, assets, instruções e manifest/hash.
4. Copie `LumenSante.dll` e a pasta `LumenSante/assets` do pacote para a pasta `scripts` da instalação correspondente, preservando os dados/logs existentes. O pacote não inclui a API externa. Instale ASI e DLLs SHVDNE somente a partir do mesmo arquivo oficial e faça backup do runtime atual antes de qualquer troca.

No jogo, instale versões compatíveis do Script Hook V e ScriptHookVDotNet Enhanced. Use a DLL de API e o runtime da mesma distribuição.

O comportamento de inicialização, posição persistida e testes no jogo está descrito na milestone em andamento. A validação da transição exige GTA V Enhanced; a compilação local pode ser feita sem iniciar o jogo.

Build e verificações do coordenador:

```powershell
./scripts/Build-Plugin.ps1
./scripts/Validate-Startup.ps1
```

Se `dotnet` no PATH apontar para outro SDK, os scripts aceitam `-DotNet 'C:\Program Files\dotnet\dotnet.exe'`.

Os menus LemonUI usam setas, Enter e voltar. Selecione um campo de ID para abrir o teclado do GTA. No console de Raio X ou MRI, escolha **Start scan** para iniciar e **Cancel scan** para interromper. Backspace cancela o encaminhamento. O celular mantém os próprios controles.

Os perfis ficam em `scripts/LumenSante/characters.json`; seleção e posições ficam em `character-session.json`; carteiras por médico ficam em `doctor-wallets.json`; os veículos ficam em `doctor-vehicles.json`. Faça backup da pasta `LumenSante` com o plugin descarregado. As gravações preservam a versão anterior em `.bak`; uma recuperação mantém o original inválido como `.invalid-<id>`. Se nenhuma cópia for válida, a escrita é bloqueada para preservar os arquivos. Logs: `characters.log` e `startup.log` na mesma pasta.

O build contém o criador e o provider de aparência integrado ao Plugin Start. Cada médico recebe $1.000 numa carteira própria e consulta o saldo no Maze Bank pelo celular. Consulte a [decisão de carteira e interfaces](Docs/decisoes/carteira-e-interfaces-proprias.md), a [validação do criador](Docs/arquitetura/criador-proprio.md) e a [investigação do pause](Docs/arquitetura/identidade-pause-e-dinheiro.md).
