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

**F7** abre o menu de desenvolvimento. Selecione **Show coordinates** para exibir posição e orientação e gravá-las em `scripts/LumenSante/startup.log`.

**Atalho de teste da ULSA** — Com matrícula ativa e menus fechados, pressione **Ctrl+Shift+F8** para avançar o relógio do jogo até o próximo horário disponível em um dia sem presença (08h ou 13h). O atalho pula fins de semana e pode mudar a data. Use **E** na entrada para assistir à aula normalmente.

## LS Real Estate

Instale a DLL e a pasta `LumenSante/assets` da mesma edição. Abra **LS Real Estate** no telefone. Na barra inferior, selecione **For sale** e use as setas da imagem ou a roda do mouse para escolher um imóvel. Toque em **Buy property**, confira o endereço e o valor e confirme em **Buy**. Em **Portfolio**, marque a casa principal ou use **Sell property** fora dela para receber 80% do valor pago. A principal não muda o ponto inicial. Os lançamentos em `doctor-wallets.json` preservam a propriedade por médico.

O mapa principal mostra os imóveis à venda com o marcador **For sale**. Após a compra, o ícone muda para residência e também aparece no minimapa. A revenda restaura o marcador de venda. Cada médico tem seu próprio portfólio.

Vá a pé ao blip da casa e pressione **E** junto à porta. Use a mesma ação perto da saída ou ao lado da cama. Fora do plantão, escolha hora e minuto em **Choose wake time** e confirme em **Sleep until**. A tela escurece e o médico acorda no mesmo lugar. Um horário igual ou anterior passa para amanhã. Use **Esc** para interromper. A posição da cama em cada interior aguarda confirmação no jogo.

A privacidade residencial atua na entrada e a cada segundo durante a visita, inclusive na prévia do F7. O plugin remove pedestres ambientes e de cenário no mesmo interior. Preserva jogadores, personagens persistentes ou sob controle de scripts, grupos e ocupantes de veículos. Se aparecer alguém, procure `Residence privacy` em `scripts/LumenSante/startup.log` para conferir modelo, população e resultado da verificação.

Se você salvar dentro de casa ou abrir o editor de personagem durante uma visita, o retorno ocorre na porta externa. Saves antigos que contêm apenas coordenadas internas usam a residência principal do mesmo interior ou, na ausência dela, a compra mais recente desse interior.

No banheiro, aproxime-se da porta do box e pressione **E** para tomar banho. Durante o banho, pressione **E** de novo para sair ou aguarde 12 segundos. **Esc** cancela e restaura a roupa. Em 4 Integrity Way, entre no box para ativar a opção. Nos demais imóveis ela depende da porta carregada. Consulte os [detalhes do banho](Docs/arquitetura/banho-residencial.md).

Para calibrar o banho, ligue **Num Lock** e pressione **0 no teclado numérico** durante a animação. A saída automática fica suspensa. Use **4/6** para esquerda/direita, **8/2** para afastar da câmera ou aproximar, **7/9** para descer/subir. Cada toque move 1 cm. Segure para repetir. **0** restaura a posição inicial e **5** registra a posição sem sair. **E** encerra. Cada registro fica em `scripts/LumenSante/real-estate/exports/shower-positions.txt` e em `startup.log`. O ajuste é temporário e não é aplicado automaticamente no próximo banho.

Para testar no Legacy, use **F6 → Manage money** para adicionar saldo. A compra dos nove imóveis custa GTA$ 2.000.000. Reinicie o plugin e confira o portfólio e o extrato. Visite Sandy Shores, Grapeseed, as duas casas de Rancho e o apartamento de Hawick para verificar que cada saída retorna à porta correta. Repita em Paleto Bay, na marina, em Pillbox Hill e em Vinewood Hills. Consulte as linhas `Residence` de `startup.log` se uma transição falhar.

Em **F7**, informe **Name**, grave **Record door and heading** na porta, selecione **Interior** e use **Photograph facade**. Posicione a câmera com o jogo em primeiro plano, pressione **E** e confirme **Export**. Se a captura falhar, tente o modo janela sem bordas. O pacote fica em `scripts/LumenSante/real-estate/exports/<id>/`.

Para publicar após revisão, adicione o `Id` e o objeto `Home` de `home.json` a uma oferta em `Assets/real-estate/catalog.json`. Complete `Region`, `Description`, `Type`, `Price` e `Published`. Copie a pasta `facades` para o diretório do catálogo, preservando o caminho relativo. O próximo build inclui o material. Preserve os IDs publicados nas atualizações.

**4 Integrity Way, Apt 30** está à venda em Pillbox Hill por GTA$ 350.000. A fachada é uma ilustração provisória. A compra usa os pontos do catálogo, inclusive cama e chuveiro no andar inferior.

### Prévia de alto padrão

Com um médico ativo, vá a pé para a rua e use **F7 → Preview high apartment**. A prévia gratuita de **4 Integrity Way, Apt 30** seleciona o interior `high` no editor. Não exige compra. A rua de partida é o destino da volta. Durante o carregamento, **Esc** cancela.

Ao iniciar, o Lumen Santé solicita automaticamente os mapas do Online no modo história se o mapa da Wild Oats estiver inativo. A mudança atinge a cidade inteira e permanece durante a sessão, inclusive ao sair da casa. O carregamento pode pausar o jogo por alguns segundos. Consulte as linhas `MP map` de `scripts/LumenSante/startup.log` em caso de falha.

**3655 Wild Oats Drive** está à venda por GTA$ 800.000 em Vinewood Hills. A ilustração da fachada é provisória. A compra usa os pontos do catálogo, incluindo cama e box no andar inferior. A prévia gratuita continua disponível em **F7 → Preview Wild Oats**. A gravação de ajustes da prévia fica em `scripts/LumenSante/real-estate/wild-oats.json`. Na rua, **Reset Wild Oats points** apaga apenas os pontos dessa casa.

Dentro de qualquer prévia, pressione **F7** para abrir as ações.

| Ação | Uso |
| --- | --- |
| **Return to street** | Voltar ao ponto de partida de qualquer cômodo. |
| **Show coordinates** | Consultar a posição e a orientação atuais. |
| **Record arrival** | Ficar em um ponto livre próximo à porta, olhar para dentro e gravar a chegada da próxima visita. |
| **Record exit** | Gravar onde **E** deve oferecer a saída. Até a gravação vale a chegada. |
| **Record bedside** | Ficar ao lado da cama e gravar o ponto de sono se o jogo não detectar o móvel ou o aviso estiver deslocado. Testar com **E** fora do plantão. |
| **Record shower and facing** | Ficar no box voltado para o chuveiro e gravar o ponto de banho se a detecção automática falhar ou precisar de ajuste. Testar com **E**. |

As medições de 4 Integrity Way ficam em `scripts/LumenSante/real-estate/high-apartment.json` e são independentes dos nove imóveis à venda. Se precisar recuperar a posição original, use **F7 → Reset high apartment points** na rua. As medidas locais não acompanham a fachada exportada. O pacote F7 usa apenas o ID lógico do interior.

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
